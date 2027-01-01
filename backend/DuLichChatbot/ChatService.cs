using System.Collections.Concurrent;

namespace DuLichChatbot;

/// <summary>
/// Điều phối một lượt chat: kiểm tra đầu vào → truy xuất dữ liệu du lịch (SQL + RAG) → gọi LLM
/// → kiểm tra giá, giờ, điện thoại trong câu trả lời (AnswerGuard, FactCheck) → tính token, chi phí → ghi nhật ký.
/// </summary>
public sealed class ChatService
{
    /// <summary>LLM thêm chuỗi này khi thiếu dữ liệu; hệ thống ẩn nó và đánh dấu chưa trả lời được (UC10).</summary>
    public const string NoInfoMarker = "[[CHUA_CO_THONG_TIN]]";

    private const string FallbackReply =
        "Xin lỗi, mình đang gặp sự cố kết nối nên chưa trả lời được. Bạn thử lại sau ít phút nhé.";
    private const string QuotaReply =
        "Xin lỗi, chatbot đã dùng hết lượt gọi miễn phí của mô hình AI lúc này. Bạn thử lại sau ít phút, hoặc ngày mai nếu vẫn chưa được nhé.";
    private const string TruncatedNote = "(Câu trả lời dài nên tạm dừng ở đây. Nhắn \"tiếp tục\" để xem phần còn lại.)";
    private const string NoInfoReply =
        "Mình chưa có thông tin về nội dung này trong dữ liệu. Bạn có thể hỏi về các điểm đến mình đang có, hoặc tham khảo trang du lịch chính thức nhé.";
    private const string GuardReply =
        "Mình chưa có số liệu chắc chắn về giá, giờ mở cửa hoặc điện thoại nên không đưa ra con số cụ thể. Các thông tin này thay đổi thường xuyên, " +
        "bạn nên kiểm tra trên trang chính thức của điểm tham quan hoặc ứng dụng đặt phòng, đặt vé.";

    private const string StrippedNote = "(Mình đã lược bỏ một vài con số không khớp với dữ liệu.)";
    private const string PlainPrompt = "Bạn là trợ lý tư vấn du lịch. Trả lời bằng tiếng Việt, ngắn gọn, đúng trọng tâm.";

    /// <summary>Cách trả lời. Full: hệ thống đầy đủ. Hai cách còn lại chỉ dùng để so sánh trong báo cáo (--run-tests ... --mode):
    /// Plain: mô hình gốc, không dữ liệu, không kiểm tra; Rag: chỉ 4 đoạn tài liệu tìm bằng BM25, không kiểm tra.</summary>
    public enum AnswerMode { Full, Rag, Plain }
    public AnswerMode Mode { get; set; } = AnswerMode.Full;

    private readonly ITravelRepository _repo;
    private readonly ILlmClient _llm;
    private readonly AppSettings _settings;
    private readonly Func<DateTime> _now;
    private readonly ILogger<ChatService> _log;
    private readonly ChatHistory? _history;
    private readonly ConcurrentDictionary<string, SessionState> _sessions = new();

    private sealed class SessionState
    {
        public long DbId;
        public string DbStartedAt = "";
        public string? ClientId;       // null: không lưu lịch sử (chạy bộ test)
        public bool Deleted;
        public readonly List<LlmMessage> History = new();
        public DateTime LastUsedUtc = DateTime.UtcNow;
        public readonly SemaphoreSlim Gate = new(1, 1);
        public int Tokens;
        public decimal CostUsd;
    }

    public ChatService(ITravelRepository repo, ILlmClient llm, AppSettings settings, Func<DateTime> now,
        ILogger<ChatService> log, ChatHistory? history = null)
    {
        _history = history;
        _repo = repo;
        _llm = llm;
        _settings = settings;
        _now = now;
        _log = log;
    }

    public async Task<ChatResponse> HandleAsync(string? message, string? sessionToken, CancellationToken ct, string? clientId = null)
    {
        var text = Sanitize(message);

        string token;
        SessionState state;
        if (sessionToken is not null && _sessions.TryGetValue(sessionToken, out var existing) && existing.ClientId == clientId)
        {
            token = sessionToken;
            state = existing;
        }
        else if (sessionToken is not null && clientId is not null && SafeLoad(sessionToken, clientId) is { } saved)
        {
            // Mở lại cuộc trò chuyện cũ (sau khi khởi động lại máy chủ): nạp các tin nhắn gần nhất để hiểu câu nối tiếp
            token = sessionToken;
            var restored = NewState(clientId);
            restored.Tokens = saved.Tokens;
            restored.CostUsd = saved.CostUsd;
            restored.History.AddRange(BoLuotXuatFile(saved.Messages).TakeLast(_settings.MaxHistoryMessages / 2 * 2).Select(m => new LlmMessage(m.Role, m.Content)));
            state = _sessions.GetOrAdd(token, restored);
        }
        else
        {
            token = Guid.NewGuid().ToString("N");
            state = NewState(clientId);
            _sessions[token] = state;
            CleanupExpiredSessions();
        }

        await state.Gate.WaitAsync(ct);
        try
        {
            state.LastUsedUtc = DateTime.UtcNow;
            var now = _now();

            // Xin file PDF, Word của nội dung đã có: trả lời ngay, không gọi mô hình. Không đưa lượt này vào ngữ cảnh gửi mô hình.
            var xinFile = Mode == AnswerMode.Full ? YeuCauXuat.Doc(text) : null;
            if (xinFile is not null && YeuCauXuat.XuLy(text, xinFile, LuotTruoc(token, clientId, state), _repo.GetSnapshot(), now) is { } xuat)
            {
                if (!state.Deleted)
                {
                    SafeLog(state.DbId, "user", text, true, now);
                    SafeLog(state.DbId, "assistant", xuat.TraLoi, true, now);
                    if (clientId is not null) SafeSaveTurn(token, clientId, state, text, xuat.TraLoi, [], now);
                }
                return new ChatResponse(xuat.TraLoi, token, true, null, null, xuat.Nut ?? new("", [], 0, false, true));
            }
            var cauDay = text;
            if (xinFile is not null) text = YeuCauXuat.BoPhanXinFile(text);

            // Câu hỏi trước của khách (mới nhất trước) giúp hiểu câu nối tiếp như "Còn xe máy thì sao?"
            var previousUser = state.History.Where(m => m.Role == "user").Select(m => m.Content).Reverse().Take(6).ToList();
            var daTraLoi = state.History.Where(m => m.Role == "assistant").Select(m => m.Content).ToList();
            var snapshot = _repo.GetSnapshot();
            var suCo = Mode == AnswerMode.Full ? KhanCap.Doc(snapshot, text, previousUser, now) : null;
            var cauTruoc = TimQuan.CauTruoc(state.History, 6);
            var quan = Mode == AnswerMode.Full && suCo is null ? TimQuan.Doc(snapshot, text, cauTruoc) : null;

            // "Loanh quanh Hà Đông có quán ăn nào": danh sách tên, địa chỉ lấy thẳng từ dữ liệu, không gọi mô hình
            var veQuan = Mode == AnswerMode.Full && suCo is null ? TimQuan.VeQuan(snapshot, text, daTraLoi) : null;
            if (veQuan is not null || quan is { KemMoHinh: false })
            {
                var (danhSach, nut) = veQuan ?? TimQuan.TraLoi(snapshot, quan!, daTraLoi);
                GhiNho(state, text, danhSach);
                if (!state.Deleted)
                {
                    SafeLog(state.DbId, "user", cauDay, true, now);
                    SafeLog(state.DbId, "assistant", danhSach, true, now);
                    if (clientId is not null) SafeSaveTurn(token, clientId, state, cauDay, danhSach, nut, now);
                }
                return new ChatResponse(danhSach, token, true, null, nut, xinFile is not null ? YeuCauXuat.KemTraLoi(xinFile, danhSach) : null);
            }

            (var tra, suCo, quan, var context, var usedIds) = Mode == AnswerMode.Full ? NguCanh(snapshot, text, previousUser, cauTruoc, now) : (new(text, previousUser, null), null, null, TravelRetriever.Build(snapshot, text, previousUser, now, out var ids), ids);
            var messages = new List<LlmMessage>(state.History.Count + 2)
            {
                new("system", Mode == AnswerMode.Plain ? PlainPrompt : LoadPrompt() + "\n\n# DỮ LIỆU DU LỊCH\n" + (Mode == AnswerMode.Rag ? TravelRetriever.Bm25Only(snapshot, text) : context))
            };
            messages.AddRange(state.History);
            messages.Add(new("user", text));

            string reply;
            bool answered;
            IReadOnlyList<SourceLink> sources = [];
            var llmOk = true;
            var guardRetry = false;
            int promptTokens = 0, completionTokens = 0;
            try
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                var first = await _llm.CompleteAsync(messages, ct);
                promptTokens += first.PromptTokens;
                completionTokens += first.CompletionTokens;
                var truncated = first.Truncated;
                var raw = first.Text;

                // Kiểm tra số liệu: giá, giờ, điện thoại phải có trong dữ liệu đã truy xuất và đúng địa điểm
                var items = FactCheck.Items(snapshot, context, usedIds);
                List<string> Problems(string t) => Mode != AnswerMode.Full ? [] :
                    FactCheck.Find(t.Replace(NoInfoMarker, ""), context, items).Select(p => p.Message)
                        .Concat(suCo is null ? [] : KhanCap.SoLa(t, context)).Distinct().ToList();
                var problems = Problems(raw);
                if (problems.Count > 0)
                {
                    guardRetry = true;
                    _log.LogWarning("Kiểm tra số liệu: câu trả lời có {Problems} không có trong dữ liệu, yêu cầu viết lại",
                        string.Join(", ", problems));
                    var retry = new List<LlmMessage>(messages)
                    {
                        new("assistant", raw),
                        new("user", "[Kiểm tra tự động của hệ thống] Câu trả lời vừa rồi có thông tin không khớp DỮ LIỆU DU LỊCH: " +
                                    string.Join(", ", problems) + ". Hãy viết lại câu trả lời cho câu hỏi trước đó của khách, chỉ dùng " +
                                    "DỮ LIỆU DU LỊCH. Sửa hoặc bỏ đúng những số liệu vừa liệt kê, giữ nguyên các giá, giờ mở cửa, số điện thoại khác đã đúng với dữ liệu.")
                    };
                    var second = await _llm.CompleteAsync(retry, ct);
                    promptTokens += second.PromptTokens;
                    completionTokens += second.CompletionTokens;
                    truncated = second.Truncated;
                    raw = second.Text;
                    var stillWrong = Problems(raw);
                    if (stillWrong.Count > 0)
                    {
                        var kept = FactCheck.Strip(raw.Replace(NoInfoMarker, ""), context, items);
                        _log.LogWarning("Kiểm tra số liệu: lần viết lại vẫn sai ({Problems}), {Action}",
                            string.Join(", ", stillWrong), kept is null ? "chặn câu trả lời" : "bỏ riêng phần sai");
                        if (suCo is { ChiHoTro: true }) raw = KhanCap.TraLoiSan(snapshot, suCo);   // số khẩn cấp sai thì dùng câu soạn sẵn
                        else raw = kept is null ? GuardReply + " " + NoInfoMarker : kept + "\n\n" + StrippedNote;
                    }
                }

                timer.Stop();
                // Bị cắt vì hết LLM_MAX_TOKENS: bỏ dòng dở dang cuối cùng và báo cho khách
                if (truncated && Mode == AnswerMode.Full && !raw.Contains(NoInfoMarker, StringComparison.Ordinal))
                    raw = (raw.LastIndexOf('\n') is > 80 and var cut ? raw[..cut].TrimEnd() : raw) + "\n\n" + TruncatedNote;
                (reply, answered) = ParseReply(raw);
                if (Mode == AnswerMode.Full)
                {
                    reply = FactCheck.BoGhiChuNoiBo(FactCheck.VietnameseCountries(FactCheck.FixUpdateDates(FactCheck.FixAddresses(reply, snapshot, items), items)));
                    if (answered && FactCheck.SaysNoData(reply) && TravelRetriever.Detect(snapshot, tra.Text, tra.Truoc, now) is { Destinations.Count: 0, CountriesFound.Count: 0, Region: null, Near: null, Provinces.Count: 0 })
                        answered = false;
                    reply = TimQuan.SapLich(quan, reply);
                    if (quan is not null) reply = TimQuan.InDam(snapshot, quan, reply);
                    if (!answered && FactCheck.SaysNoData(reply)) reply = FactCheck.OnlyKnownSuggestions(reply, tra.Text, snapshot, now.Month);
                }
                if (suCo is { ChiHoTro: true })
                {
                    (reply, sources) = KhanCap.GhiNguon(KhanCap.BoSung(SourceAttribution.BoDongNguon(reply), snapshot, suCo), snapshot, suCo);
                    answered = true;
                }
                // Ghi nguồn Wikivoyage do code thêm (chỉ khi câu trả lời thật sự nói về điểm đến đó)
                else
                {
                    (reply, sources) = Mode != AnswerMode.Full ? (reply, []) : answered ? SourceAttribution.ApplyWithLinks(reply, snapshot, context, usedIds)
                                                : SourceAttribution.ApplyWithLinks(reply, snapshot with { DiemDens = [], DiaDiems = [] }, context);
                    if (Mode == AnswerMode.Full && answered && TravelRetriever.Detect(snapshot, tra.Text, tra.Truoc, now) is var hoi
                        && (hoi.Destinations.Count > 0 || hoi.CountriesFound.Count > 0 || hoi.Months.Count > 0 || hoi.Tags.Count > 0
                            || hoi.Region is not null || hoi.Near is not null)
                        && SourceAttribution.TuBienSoan(reply, snapshot, usedIds) is { } nguon)
                        reply += (sources.Count > 0 ? "\n" : "\n\n") + nguon;
                    if (Mode == AnswerMode.Full && answered)
                    {
                        // Quán được nhắc tên: link vào tên quán; địa chỉ quán không tính là nhắc tới địa điểm tham quan
                        var quans = quan is not null ? TimQuan.QuanTrongCau(snapshot, quan, reply) : TimQuan.QuanNhacLai(snapshot, text, reply, daTraLoi);
                        var nut = quans.Select(GoogleMaps.NutQuan).Concat(GoogleMaps.NutsTheoLuot(text, TimQuan.BoDiaChi(reply, quans), daTraLoi.LastOrDefault(), snapshot, usedIds)).DistinctBy(n => n.Label).Concat(TimQuan.NutThem(snapshot, text, quan, tra)).ToList();
                        if (quan is not null && quans.Count > 0) (reply, sources) = (reply + (SourceAttribution.BoDongNguon(reply) != reply ? "\n" : "\n\n") + TimQuan.DongNguon, [.. sources, TimQuan.OSM]);
                        sources = [.. nut, .. sources];
                    }
                    if (suCo is not null)
                    {
                        // Trả lời chuyện du lịch nhưng có nhắc nơi khám: thêm bản đồ của nơi đó
                        var (coNguon, them) = KhanCap.GhiNguon(reply, snapshot, suCo);
                        reply = coNguon;
                        sources = sources.Concat(them).ToList();
                    }
                }
                _log.LogInformation("Phiên {Db}: LLM mất {Ms} ms, token vào={In}, ra={Out}, viết lại={Retry}, answered={Answered}",
                    state.DbId, timer.ElapsedMilliseconds, promptTokens, completionTokens, guardRetry, answered);
            }
            catch (LlmException ex)
            {
                _log.LogError(ex, "Gọi LLM thất bại (status {Status})", ex.StatusCode);
                reply = ex.StatusCode == 429 ? QuotaReply : FallbackReply;
                answered = false;
                llmOk = false;
                if (suCo is { ChiHoTro: true })
                {
                    // Khách đang gặp nạn: không để trống tay vì lỗi mạng hay hết lượt gọi
                    (reply, sources) = KhanCap.GhiNguon(KhanCap.TraLoiSan(snapshot, suCo), snapshot, suCo);
                    answered = llmOk = true;
                }
                else if (quan is { Nois.Count: > 0 })
                {
                    // Hết lượt gọi vẫn đưa được danh sách quán có sẵn trong dữ liệu
                    (reply, var nutSan) = TimQuan.TraLoi(snapshot, quan, daTraLoi);
                    (reply, sources) = (TimQuan.KhiMoHinhBan + reply, nutSan);
                    answered = llmOk = true;
                }
            }

            var cost = promptTokens * _settings.PriceInputPer1M / 1_000_000m +
                       completionTokens * _settings.PriceOutputPer1M / 1_000_000m;
            state.Tokens += promptTokens + completionTokens;
            state.CostUsd += cost;

            if (llmOk) GhiNho(state, text, reply);

            // Khách xóa cuộc trò chuyện trong lúc đang chờ trả lời: không ghi lại nội dung nữa
            if (!state.Deleted)
            {
                SafeLog(state.DbId, "user", cauDay, answered, now);
                SafeLog(state.DbId, "assistant", reply, true, now);
                if (llmOk && clientId is not null) SafeSaveTurn(token, clientId, state, cauDay, reply, sources, now);
            }
            if (promptTokens + completionTokens > 0)
                SafeLogUsage(state.DbId, now, promptTokens, completionTokens, cost, guardRetry);

            var usage = new UsageInfo(promptTokens, completionTokens, decimal.Round(cost, 6),
                state.Tokens, decimal.Round(state.CostUsd, 6),
                _settings.PriceInputPer1M > 0 || _settings.PriceOutputPer1M > 0, _settings.UsdToVnd);
            return new ChatResponse(reply, token, answered, usage, sources.Count > 0 ? sources : null,
                llmOk && xinFile is not null ? YeuCauXuat.KemTraLoi(xinFile, reply) : null, !llmOk);
        }
        finally
        {
            state.Gate.Release();
        }
    }

    /// <summary>Dữ liệu đưa cho mô hình ở một lượt: quán ăn, khu vực khách hỏi và dữ liệu điểm đến. truocQuan: các câu trước dùng để hiểu câu hỏi quán, xem <see cref="TimQuan.CauTruoc"/>.</summary>
    public static (TimQuan.CauTra Tra, KhanCap.TinhHuong? SuCo, TimQuan.YeuCau? Quan, string Context, IReadOnlyList<int> UsedIds) NguCanh(
        TravelSnapshot s, string text, IReadOnlyList<string> truoc, IReadOnlyList<string> truocQuan, DateTime now)
    {
        var quan = KhanCap.Doc(s, text, truoc, now) is null ? TimQuan.Doc(s, text, truocQuan) : null;
        var tra = TimQuan.ChuanBi(s, text, truoc, quan);
        var suCo = KhanCap.Doc(s, tra.Text, tra.Truoc, now, tra.Khu);
        quan = suCo is not null ? null : quan ?? TimQuan.QuanChoLich(text, tra.Khu);
        var context = TravelRetriever.Build(s, tra.Text, tra.Truoc, now, out var usedIds, tra.Khu, quan);
        return (tra, suCo, quan, quan is not null && TimQuan.NguCanh(s, quan) is { Length: > 0 } quanAn ? quanAn + "\n\n" + context : context, usedIds);
    }

    private void GhiNho(SessionState state, string hoi, string traLoi)
    {
        state.History.Add(new("user", hoi));
        state.History.Add(new("assistant", traLoi));
        var excess = state.History.Count - _settings.MaxHistoryMessages;
        if (excess > 0) state.History.RemoveRange(0, excess + (excess % 2));
    }

    // Bỏ các lượt chỉ yêu cầu xuất file (câu hỏi và câu trả lời đi liền nhau)
    private static List<HistoryMessage> BoLuotXuatFile(IReadOnlyList<HistoryMessage> tin) =>
        tin.Where((m, i) => !(m.Role == "user" ? i + 1 < tin.Count && YeuCauXuat.LaTraLoi(tin[i + 1].Content) : YeuCauXuat.LaTraLoi(m.Content))).ToList();

    /// <summary>Các lượt hỏi đáp trước của cuộc trò chuyện: lấy đủ trong lịch sử, không có thì lấy phần còn nhớ.</summary>
    private List<(string, string)> LuotTruoc(string token, string? clientId, SessionState state)
    {
        var tin = clientId is not null && SafeLoad(token, clientId) is { } luu ? BoLuotXuatFile(luu.Messages).Select(m => (m.Role, m.Content)).ToList()
            : state.History.Select(m => (m.Role, m.Content)).ToList();
        return tin.Zip(tin.Skip(1)).Where(x => x.First.Role == "user" && x.Second.Role == "assistant").Select(x => (x.First.Content, x.Second.Content)).ToList();
    }

    /// <summary>Một cuộc trò chuyện cũ kèm nút tải file ở những lượt khách đã xin.</summary>
    public ConversationDetail? OpenConversation(string id, string clientId) =>
        _history?.Get(id, clientId) is { } c ? c with { Messages = YeuCauXuat.GanNut(c.Messages, _repo.GetSnapshot(), _now()) } : null;

    private string Sanitize(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) throw new ChatInputException("Bạn chưa nhập câu hỏi.");
        var cleaned = new string(message.Where(c => !char.IsControl(c) || c == '\n' || c == '\t').ToArray()).Trim();
        if (cleaned.Length == 0) throw new ChatInputException("Bạn chưa nhập câu hỏi.");
        if (cleaned.Length > _settings.MaxMessageLength)
            throw new ChatInputException($"Tin nhắn quá dài (tối đa {_settings.MaxMessageLength} ký tự).");
        return cleaned;
    }

    private static (string Reply, bool Answered) ParseReply(string raw)
    {
        if (!raw.Contains(NoInfoMarker, StringComparison.Ordinal)) return (raw.Trim(), true);
        var cleaned = raw.Replace(NoInfoMarker, "", StringComparison.Ordinal).Trim();
        return (cleaned.Length == 0 ? NoInfoReply : cleaned, false);
    }

    private string LoadPrompt()
    {
        if (!File.Exists(_settings.PromptPath))
            throw new InvalidOperationException($"Không tìm thấy system prompt: {_settings.PromptPath}");
        return File.ReadAllText(_settings.PromptPath).Trim();
    }

    private SessionState NewState(string? clientId)
    {
        var started = _now();
        return new SessionState { DbId = SafeCreateSession(started), DbStartedAt = ChatHistory.Stamp(started), ClientId = clientId };
    }

    private ConversationDetail? SafeLoad(string id, string clientId)
    {
        try { return _history?.Get(id, clientId); }
        catch (Exception ex) { _log.LogError(ex, "Không đọc được lịch sử trò chuyện"); return null; }
    }

    private void SafeSaveTurn(string id, string clientId, SessionState state, string question, string answer, IReadOnlyList<SourceLink> sources, DateTime now)
    {
        try { _history?.SaveTurn(id, clientId, question, answer, sources, state.Tokens, state.CostUsd, state.DbId, state.DbStartedAt, now); }
        catch (Exception ex) { _log.LogError(ex, "Không lưu được lịch sử trò chuyện (chatbot vẫn trả lời)"); }
    }

    /// <summary>Xóa một cuộc trò chuyện (id null: tất cả) của trình duyệt này, gồm cả nội dung trong nhật ký. Trả về số cuộc đã xóa.</summary>
    public int DeleteConversations(string? id, string clientId)
    {
        if (_history is null) return 0;
        foreach (var kv in _sessions.Where(k => k.Value.ClientId == clientId && (id is null || k.Key == id)).ToList())
        {
            kv.Value.Deleted = true;
            _sessions.TryRemove(kv.Key, out _);
        }
        var (ids, logs) = _history.Delete(id, clientId);
        foreach (var (sessionId, startedAt) in logs)
            _repo.DeleteLoggedMessages(sessionId, DateTime.Parse(startedAt, System.Globalization.CultureInfo.InvariantCulture));
        return ids.Count;
    }

    private long SafeCreateSession(DateTime started)
    {
        try { return _repo.CreateSession(started); }
        catch (Exception ex)
        {
            _log.LogError(ex, "Không tạo được phiên trong CSDL (chatbot vẫn trả lời, chỉ không ghi nhật ký)");
            return 0;
        }
    }

    private void SafeLog(long sessionId, string role, string content, bool isAnswered, DateTime now)
    {
        if (sessionId == 0) return;
        try { _repo.LogMessage(sessionId, role, content, isAnswered, now); }
        catch (Exception ex) { _log.LogError(ex, "Không ghi được tin nhắn vào nhật ký"); }
    }

    private void SafeLogUsage(long sessionId, DateTime now, int promptTokens, int completionTokens, decimal cost, bool guardRetry)
    {
        try { _repo.LogUsage(sessionId, now, _settings.Model, promptTokens, completionTokens, cost, guardRetry); }
        catch (Exception ex) { _log.LogError(ex, "Không ghi được thống kê token"); }
    }

    private void CleanupExpiredSessions()
    {
        if (_sessions.Count <= 500) return;
        var cutoff = DateTime.UtcNow - TimeSpan.FromHours(2);
        foreach (var kv in _sessions.Where(k => k.Value.LastUsedUtc < cutoff).ToList())
            _sessions.TryRemove(kv.Key, out _);
    }
}
