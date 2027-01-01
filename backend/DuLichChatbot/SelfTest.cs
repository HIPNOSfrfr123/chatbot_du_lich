using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Kiểm thử các module không cần LLM và không cần gói ngoài: dotnet run -- --self-test
/// Chạy trên CSDL thật (02_Data_DuLich/du_lich.db). Mỗi lỗi in ra một dòng [FAIL]; mã thoát 1 nếu có lỗi.
/// </summary>
public static class SelfTest
{
    private static int _pass, _fail;

    private static void Check(bool ok, string name, string? detail = null)
    {
        if (ok) { _pass++; return; }
        _fail++;
        Console.WriteLine($"[FAIL] {name}" + (detail is null ? "" : $" | {detail}"));
    }

    public static int Run(TravelSnapshot s)
    {
        var now = new DateTime(2026, 12, 20, 15, 0, 0);
        DetectionTests(s, now);
        ItineraryTests(s);
        GuardTests();
        FactTests(s, now);
        AttributionTests(s, now);
        PhienBanTests();
        DataTests(s);
        HistoryTests(s, now);
        XuatTests(s, now);
        ThucNghiemTests(s);
        ParserTests(s, now);
        ContextTests(s, now);
        KhanCapTests(s, now);
        GoogleMapsTests(s, now);
        TimQuanTests(s, now);
        ClientTests(s, now);
        Console.WriteLine($"Self-test: {_pass} đạt, {_fail} lỗi.");
        return _fail == 0 ? 0 : 1;
    }

    /// <summary>Ghi lịch trình 1-5 ngày của mọi điểm đến ra file (so sánh trước và sau khi sửa thuật toán xếp lịch).</summary>
    public static int DumpItineraries(TravelSnapshot s, string path)
    {
        using var w = new StreamWriter(path);
        foreach (var d in s.DiemDens)
            foreach (var days in new[] { 1, 2, 3, 4, 5 })
            {
                w.WriteLine($"## {d.Ma} {days}");
                foreach (var l in ItineraryBuilder.Build(s.DiaDiems.Where(x => x.DiemDenId == d.Id).ToList(), days)) w.WriteLine(l);
            }
        return 0;
    }

    // ---------- Nhận diện điểm đến, quốc gia, tháng, số ngày ----------
    private static void DetectionTests(TravelSnapshot s, DateTime now)
    {
        void Dest(string q, string? ma, string? country = null, string? notCountry = null)
        {
            var d = TravelRetriever.Detect(s, q, [], now);
            var first = d.Destinations.FirstOrDefault()?.Ma;
            Check(first == ma, $"Nhận diện \"{q}\" → {ma ?? "(không có)"}", $"thực tế: {first ?? "(không có)"}");
            if (country is not null) Check(d.CountriesFound.Contains(country), $"\"{q}\" có quốc gia {country}", string.Join(",", d.CountriesFound));
            if (notCountry is not null) Check(!d.CountriesFound.Contains(notCountry), $"\"{q}\" không nhầm quốc gia {notCountry}", string.Join(",", d.CountriesFound));
        }
        Dest("Đi Lào Cai mùa nào đẹp?", "sa_pa", notCountry: "Lào");
        Dest("Đi Mỹ Tho 1 ngày", "my_tho", notCountry: "Mỹ");
        Dest("Ăn đồ gì ngon ở Huế?", "hue", notCountry: "Ấn Độ");
        Dest("Sài Gòn có gì chơi?", "tp_hcm");
        Dest("di da lat 3n2d choi gi", "da_lat");
        Dest("Chùa Tam Chúc mở cửa mấy giờ?", "ninh_binh");
        Dest("Lịch trình 2 ngày ở Cát Bà", "cat_ba");
        Dest("Đi Chùa Hương từ Hà Nội thế nào?", "ha_noi");
        Dest("Tháng 8 đi Nam Du được không?", "nam_du");
        Dest("Lịch trình 3 ngày ở London", "london");
        Dest("Đi Ấn Độ chơi gì?", null, country: "Ấn Độ");
        Dest("Sang Mỹ du lịch nên đi đâu?", null, country: "Mỹ");
        Dest("Đi Lào nên đi đâu?", null, country: "Lào");
        Dest("Lịch trình 3 ngày ở Buenos Aires", null);
        // Bổ sung tỉnh thành 12/2026: tên tỉnh cũ, tỉnh mới sau sáp nhập, tên địa điểm nổi tiếng
        Dest("Nghệ An có gì chơi?", "nghe_an");
        Dest("Quê Bác Hồ ở đâu, đi thế nào?", "nghe_an");
        Dest("Lịch trình 2 ngày ở Quảng Trị", "quang_tri");
        Dest("Đi Thái Bình ăn gì?", "thai_binh");
        Dest("Hồ Ba Bể có gì đẹp?", "bac_kan");
        Dest("Côn Sơn Kiếp Bạc ở đâu?", "hai_duong");
        Dest("Côn Đảo có gì chơi?", "con_dao");
        Dest("Đi Vĩnh Phúc chơi đâu?", "tam_dao");
        Dest("Tháng 9 đi Mù Cang Chải được không?", "yen_bai");
        Dest("Vịnh Nha Trang có gì?", "nha_trang");
        // Câu thường không được nhầm thành điểm đến (tên gọi trùng từ thường khi bỏ dấu)
        foreach (var q in new[]
                 {
                     "Món ăn ngon của Việt Nam là gì?", "mon ngon cua viet nam", "Đặc điểm của từng miền", "Đi đâu ngắm lá vàng mùa thu?", "Mùa hạ năm nay nên đi đâu?",
                     "mua ha nam nay di dau", "Biển tháng này có gió to không?", "Vùng cao lạnh thì đi đâu?", "Từ Nga bay sang Việt Nam mất bao lâu?",
                     "Đảo nào ở Thái Bình Dương đẹp?", "Biển hoa oải hương ở đâu?", "Chỗ nào màu son đỏ chụp ảnh đẹp?", "Xem lại giá lại giúp mình",
                     "Mùa xuân mang đến điều gì?", "Ở đó có tổ chức lễ hội không?", "Thủ đô nước Pháp là gì?", "Cả hai đường đều đẹp à?",
                 })
            Dest(q, null);
        Dest("Cho ra lịch trình 3 ngày ở Huế", "hue");
        Dest("Thời tiết của từng tháng ở Đà Lạt", "da_lat");
        Dest("Công viên Hòa Bình ở Hiroshima có gì?", "hiroshima");
        // Đúng tên thì vẫn phải nhận: có dấu, không dấu, chữ thường, sai hỏi ngã, đặt dấu kiểu cũ
        Dest("Cửa Việt có gì chơi?", "quang_tri");
        Dest("biển cửa tùng đẹp không", "quang_tri");
        Dest("La Vang ở đâu", "quang_tri");
        Dest("di nghe an choi gi", "nghe_an");
        Dest("quãng trị có gì", "quang_tri");
        Dest("Hoà Bình có gì chơi?", "mai_chau");
        Dest("ha nam co gi choi", "ha_nam");
        Dest("Cao Lãnh có gì?", "dong_thap");
        Dest("đi đăk lăk", "buon_ma_thuot");
        Dest("Đi Biên Hòa chơi", "dong_nai");
        // Mọi tên gọi trong CSDL (đúng dấu và bỏ dấu) phải trỏ về đúng điểm đến của nó
        var byId = s.DiemDens.ToDictionary(d => d.Id, d => d.Ma);
        foreach (var t in s.TenGois)
        {
            var names = new List<string> { t.CachGoi };
            if (!NeedAccentsForTest(t.CachGoi)) names.Add(TextUtil.Normalize(t.CachGoi).Trim());
            foreach (var n in names)
            {
                var cs = new List<string>();
                var got = TravelRetriever.DetectDestinations(s, "Đi " + n + " chơi", cs);
                Check(cs.Count > 0 || got.Any(d => d.Id == t.DiemDenId), $"Tên gọi \"{n}\" → {byId[t.DiemDenId]}", string.Join(",", got.Select(d => d.Ma)));
            }
        }

        var a = TravelRetriever.Detect(s, "di da lat 3n2d choi gi", [], now);
        Check(a.Days == 3, "\"3n2d\" → 3 ngày", $"thực tế: {a.Days}");
        var b = TravelRetriever.Detect(s, "Tháng 7 đi Pokhara có ổn không?", [], now);
        Check(b.Months.SequenceEqual([7]), "\"Tháng 7\" → tháng 7", string.Join(",", b.Months));
        var c = TravelRetriever.Detect(s, "Còn ăn gì ở đó?", ["Lịch trình 2 ngày ở Ninh Bình"], now);
        Check(c.Destinations.FirstOrDefault()?.Ma == "ninh_binh" && c.FromPrevious, "Câu nối tiếp hiểu theo câu trước (Ninh Bình)");
    }

    private static bool NeedAccentsForTest(string name) => TravelRetriever.RequiresAccents(TextUtil.Normalize(name).Trim());

    // ---------- Xếp lịch trình: đủ ngày, không trùng địa điểm, không xếp tour nhiều ngày ----------
    private static void ItineraryTests(TravelSnapshot s)
    {
        var dayLine = new Regex(@"^- Ngày (\d+)", RegexOptions.Compiled);
        var item = new Regex(@"(?:Sáng|Chiều|Tối|Cả ngày): (.+?) \(khoảng", RegexOptions.Compiled);
        int checkedPlans = 0;
        foreach (var d in s.DiemDens)
        {
            var places = s.DiaDiems.Where(x => x.DiemDenId == d.Id).ToList();
            foreach (var days in new[] { 1, 2, 3, 4, 5 })
            {
                var lines = ItineraryBuilder.Build(places, days);
                var nums = lines.Select(l => dayLine.Match(l)).Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).ToList();
                Check(nums.SequenceEqual(Enumerable.Range(1, days)), $"{d.Ten} {days} ngày: đánh số Ngày 1..{days}", string.Join(",", nums));
                var names = lines.Where(l => dayLine.IsMatch(l)).SelectMany(l => item.Matches(l).Select(m => m.Groups[1].Value)).ToList();
                Check(names.Count == names.Distinct().Count(), $"{d.Ten} {days} ngày: không trùng địa điểm",
                    string.Join(", ", names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key)));
                var multi = places.Where(p => p.Gio > 12).Select(p => p.Ten).ToHashSet();
                Check(!names.Any(multi.Contains), $"{d.Ten} {days} ngày: không xếp tour nhiều ngày vào lịch");
                checkedPlans++;
            }
            // Chuyến 2 ngày không bỏ trống khi vẫn còn điểm ngắn ưu tiên 1 chưa xếp (lỗi Quảng Trị ở lần chạy v1.8.2)
            var two = string.Join("\n", ItineraryBuilder.Build(places, 2).Where(l => l.StartsWith("- Chưa xếp")));
            if (d.Ma == "quang_tri") Check(!two.Contains("Thành cổ Quảng Trị"), "Quảng Trị 2 ngày: có Thành cổ Quảng Trị", two);
            // Chuyến đủ dài (bằng số ngày gợi ý tối đa) phải có mọi địa điểm ưu tiên 1
            var full = ItineraryBuilder.Build(places, Math.Max(d.NgayDen, 1));
            var all = string.Join("\n", full.Where(l => dayLine.IsMatch(l)));
            foreach (var p in places.Where(p => p.UuTien == 1 && p.Gio <= 12))
                Check(all.Contains(p.Ten + " (khoảng"), $"{d.Ten} {d.NgayDen} ngày: có địa điểm ưu tiên 1 \"{p.Ten}\"");
        }
        Check(checkedPlans == s.DiemDens.Count * 5, "Đã kiểm tra lịch trình cho mọi điểm đến");
    }

    // ---------- Lớp chặn số liệu ----------
    private static void GuardTests()
    {
        const string ctx = "- Tháp Nhạn: [Giờ mở cửa: 06:30 - 21:00; Giá vé: 15.000 VNĐ/người]\n" +
                           "  - Sairee Cottage Diving (giờ: 6am to 11pm; điện thoại: +66 77456374; giá: 9,800 baht)\n" +
                           "- British Museum [Giờ mở cửa: Sa-W 10:00-17:30, Th F 10:00-20:30]";
        void Ok(string reply, string name) { var p = AnswerGuard.Check(reply, ctx); Check(p.Count == 0, "Chặn số liệu, hợp lệ: " + name, string.Join(", ", p)); }
        void Bad(string reply, string name) { var p = AnswerGuard.Check(reply, ctx); Check(p.Count > 0, "Chặn số liệu, phải chặn: " + name); }
        Ok("Vé tháp Nhạn 15.000 đồng.", "giá đúng, khác cách viết");
        Bad("Vé tháp Nhạn 20.000 đồng.", "giá bịa");
        Check(AnswerGuard.Check("Giường tập thể 7,5 USD.", "(giá: Dorm USD7.50, double USD30)").Count == 0, "Giá 7,5 USD khớp USD7.50");
        Check(AnswerGuard.Check("Khoảng 300.000đ đến 500.000đ một người.", "(giá: 300-500k dong per person)").Count == 0, "Giá 300.000đ khớp 300-500k");
        Check(AnswerGuard.Check("Phòng 810.000 đồng.", "- KS (giá: standard 300,000; superior (4 người) 810,000 dong; điện thoại: +84 24 3824-5732): gần chợ").Count == 0, "Giá đứng sau dấu chấm phẩy vẫn được nhận");
        Check(AnswerGuard.Check("Phòng 573.200 đồng.", "- KS (giá: 300,000 dong; điện thoại: +84 24 3824-5732): gần chợ").Count == 1, "Giá không có trong dữ liệu vẫn bị chặn");
        Check(AnswerGuard.Check("Khoảng 300k.", "(giá: 300,000 dong)").Count == 0, "Giá 300k khớp 300,000");
        Check(AnswerGuard.Check("Khoảng 400k.", "(giá: 300-500k dong)").Count == 1, "Giá 400k không có trong dữ liệu");
        Ok("Khóa lặn 9800 baht, gọi +66 77456374.", "giá và số điện thoại đúng");
        Bad("Gọi số +66 77 999 1234 để đặt.", "số điện thoại bịa");
        Ok("Tháp Nhạn mở cửa 6h30 đến 21h.", "giờ đúng, viết kiểu 6h30");
        Ok("Sairee mở cửa từ 6 giờ sáng đến 11 giờ tối? Theo dữ liệu mở cửa 6:00 đến 23:00.", "giờ đúng, quy đổi am/pm");
        Bad("Tháp Nhạn mở cửa từ 07:00 đến 19:00.", "giờ mở cửa bịa");
        Bad("Bảo tàng mở cửa khoảng 2 giờ chiều.", "giờ mở cửa bịa (2 giờ chiều)");
        Ok("Nên xuất phát lúc 5h30 để ngắm bình minh.", "giờ gợi ý, không phải giờ mở cửa");
        Ok("Tham quan khoảng 2 giờ là đủ.", "thời lượng, không phải giờ");
    }

    // ---------- Số liệu theo từng địa điểm (lỗi thấy ở lần chạy v1.8.4) ----------
    private static void FactTests(TravelSnapshot s, DateTime now)
    {
        (string Ctx, List<FactCheck.Item> Items) Load(string q)
        {
            var ctx = TravelRetriever.Build(s, q, [], now, out var used);
            return (ctx, FactCheck.Items(s, ctx, used));
        }
        var (bm, bmItems) = Load("Giờ mở cửa của Bảo tàng Anh ở London?");
        const string bad = "Giờ mở cửa của Bảo tàng Anh (British Museum): thứ Bảy đến thứ Tư từ 10:00 đến 17:30; khu vực Great Court mở cửa đến 18:00 và đến 21:00 vào thứ Năm. Hãy kiểm tra lại trước khi đi.";
        Check(AnswerGuard.Check(bad, bm).Count == 0 && FactCheck.Find(bad, bm, bmItems).Count == 1, "Giờ của nơi khác bị phát hiện (Bảo tàng Anh, 21:00)");
        Check(FactCheck.Find(bad.Replace("21:00", "23:00"), bm, bmItems).Count == 0, "Giờ đúng của Bảo tàng Anh được giữ (23:00 = 11PM)");
        Check(FactCheck.Find("Giờ mở cửa của Bảo tàng Anh (British Museum):\n- Thứ Bảy: 10:00 - 17:30\n- Great Court mở cửa đến 21:00 thứ Năm", bm, bmItems).Count == 1, "Giờ sai ở gạch đầu dòng dưới câu dẫn vẫn bị phát hiện");
        var kept = FactCheck.Strip(bad, bm, bmItems);
        Check(kept is not null && kept.Contains("17:30.") && !kept.Contains("21:00") && kept.Contains("kiểm tra lại"), "Chỉ bỏ vế có giờ sai, giữ phần đúng", kept);

        var (hue, hueItems) = Load("Đi Huế nên ăn gì?");
        const string food = "Các món nên thử ở Huế:\n- **Bún bò Huế**: bún sợi to, nước dùng đậm mùi sả.\n- **Cơm hến**: cơm nguội trộn hến xào, giá khoảng 15.000 đồng.\n- **Chè Huế**: nhiều loại chè (giá 12.345 đồng).";
        var foodKept = FactCheck.Strip(food, hue, hueItems);
        Check(foodKept is not null && foodKept.Contains("Bún bò") && foodKept.Contains("Chè Huế") && !foodKept.Contains("12.345") && !foodKept.Contains("15.000"), "Một giá sai không làm mất cả câu trả lời (món ăn Huế)", foodKept);
        Check(FactCheck.Strip("Vé vào cửa là 99.999 đồng.", hue, hueItems) is null, "Câu trả lời chỉ có số liệu sai thì vẫn bị chặn");
        Check(AnswerGuard.Check("Quán ở số 87 Đ. Võ Thị Sáu.", hue).Count == 0, "\"87 Đ. Võ Thị Sáu\" là địa chỉ, không phải giá 87 đồng");
        Check(AnswerGuard.Check("Mở cửa 12:00 đến 24:00.", "(giờ: noon to midnight)").Count == 0, "noon, midnight trong dữ liệu khớp 12:00, 24:00");

        var (_, hnItems) = Load("Gợi ý vài hostel giá rẻ ở Hà Nội");
        var addr = FactCheck.FixAddresses("- **Sweet Family Guesthouse**\n  - Khu vực: 14 Bát Sủ\n- **Especen Hotel** (28-38 Thợ Nhuộm & 41 Ngõ Huyện)", s, hnItems);
        Check(addr.Contains("14 Bát Sứ") && addr.Contains("28-38 Thọ Xương & 41 Ngõ Huyện"), "Tên đường đoán sai được sửa theo dữ liệu", addr);
        var (_, hueQuan) = Load("Ở Huế nên ăn gì, quán nào ngon?");
        var ngay = FactCheck.FixUpdateDates("- **Quán Cơm Chay - Nhật Lệ** (85 Nhật Lệ; cập nhật trên Wikivoyage: 22/01/2022)\n- **Hông Thùy** (cập nhật 2024-01-31)\n- **Quán Cơm Chay - Nhật Lệ**, theo Wikivoyage, cập nhật 2022-01-22", hueQuan);
        Check(ngay.Contains("Wikivoyage: 22/01/2023)") && ngay.Contains("cập nhật 2024-01-31") && ngay.EndsWith("cập nhật 2023-01-22"), "Ngày cập nhật ghi sai được sửa theo dữ liệu", ngay);
        Check(FactCheck.VietnameseCountries("Tokyo (Japan)") == "Tokyo (Nhật Bản)", "Tên quốc gia viết bằng tiếng Việt");
        const string goiYDung = "Dữ liệu chưa có thông tin về **Tashkent**. Bạn có muốn đổi sang **Hà Nội**, **Hong Kong** hoặc **Bangkok** (Thái Lan) không?";
        Check(FactCheck.OnlyKnownSuggestions(goiYDung, "Lịch trình 3 ngày ở Tashkent", s, 1) == goiYDung, "Gợi ý nơi có dữ liệu thì giữ nguyên", FactCheck.OnlyKnownSuggestions(goiYDung, "Lịch trình 3 ngày ở Tashkent", s, 1));
        var nhamNoi = FactCheck.OnlyKnownSuggestions("Dữ liệu hiện chưa có thông tin về Buenos Aires. Bạn có muốn đổi sang **Rio de Janeiro** (Brazil), **Santiago** (Chile) không?", "Lịch trình 3 ngày ở Buenos Aires", s, 1);
        Check(nhamNoi.Contains("chưa có thông tin về Buenos Aires.") && nhamNoi.Contains("**Rio de Janeiro**") && !nhamNoi.Contains("Santiago") && nhamNoi.Split("**").Length == 7, "Bỏ nơi không có dữ liệu khỏi phần gợi ý", nhamNoi);
        var nhamHet = FactCheck.OnlyKnownSuggestions("Dữ liệu hiện chưa có thông tin về Tashkent. Bạn thử **Almaty**, **Bishkek** nhé?", "Lịch trình 3 ngày ở Tashkent", s, 7);
        Check(!nhamHet.Contains("Almaty") && nhamHet.Split("**").Length == 7, "Gợi ý sai hết thì thay bằng nơi đẹp trong tháng", nhamHet);
        Check(FactCheck.SaysNoData("Buenos Aires chưa có trong danh sách điểm đến.") && !FactCheck.SaysNoData("Tháng 7 nên đi Bali. Mình chưa có dữ liệu giá."), "Nhận ra câu trả lời nói chưa có dữ liệu");
        Check(!TravelRetriever.Build(s, "Ở Varanasi nên ở khu nào?", [], now, out _).Contains("Nhận phòng ?"), "Ngữ cảnh không còn \"Nhận phòng ?\"");
    }

    // ---------- Ghi nguồn ----------
    private static void AttributionTests(TravelSnapshot s, DateTime now)
    {
        (string Text, List<SourceLink> Links) Run(string q, string reply)
        {
            var ctx = TravelRetriever.Build(s, q, [], now, out var used);
            return SourceAttribution.ApplyWithLinks(reply, s, ctx, used);
        }
        var r1 = Run("Đi Sa Pa nên ở khu nào?", "Ở trung tâm gần công viên, nhân viên thân thiện, có bánh mì kẹp, mua áo ấm.");
        Check(!r1.Text.Contains("Viên (Áo)") && !r1.Text.Contains("Kep"), "Không ghi nguồn nhầm cho Viên, Kep (từ chung)", r1.Text[^Math.Min(200, r1.Text.Length)..]);
        var r2 = Run("Lịch trình 3 ngày ở Paris", "Ngày 1 đi Paris.\nNguồn: Wikivoyage (tự viết).");
        Check(!r2.Text.Contains("(tự viết)") && r2.Text.Contains("CC BY-SA 4.0 (phỏng dịch): Paris"), "Xóa dòng nguồn mô hình tự viết, thêm dòng nguồn đúng");
        var r3 = Run("Chùa Tam Chúc mở cửa mấy giờ?", "Khu tâm linh Tam Chúc mở cửa 06:30 - 18:30.");
        Check(r3.Text.Contains("Tam Chúc trích từ Wikivoyage tiếng Việt") && r3.Links.Any(l => l.Url.StartsWith("https://vi.wikivoyage.org/")),
            "Ghi nguồn theo từng địa điểm (Tam Chúc, Wikivoyage tiếng Việt) kèm link");
        var r4 = Run("Lên lịch trình 3 ngày ở Đà Lạt", "Ngày 1 hồ Xuân Hương.");
        Check(!r4.Text.Contains("Wikivoyage") && r4.Links.Count == 0, "Dữ liệu tự biên soạn (Đà Lạt) không có dòng nguồn Wikivoyage");
        var r6 = Run("Lịch trình 3 ngày ở London", "Ngày 1 đi London, British Museum.");
        Check(r6.Text.Contains("Địa điểm tham quan của Luân Đôn (London) phỏng dịch từ Wikivoyage (các cộng tác viên Wikivoyage, bản tháng 12/2026), giấy phép CC BY-SA 4.0"),
            "Điểm đến đợt 3 ghi nguồn bản 12/2026, CC BY-SA 4.0");
        var r7 = Run("Ko Tao có gì chơi?", "Ở Ko Tao nên đi Vịnh Shark Bay và Đảo Ko Nang Yuan.");
        Check(r7.Text.Contains("Vịnh Shark Bay") && r7.Text.Contains("phỏng dịch từ Wikivoyage tiếng Anh"), "Địa điểm sửa tay (Ko Tao) ghi nguồn phỏng dịch theo từng dòng");
        // Ngày cập nhật của giá, giờ, điện thoại được trích (code tự thêm khi câu trả lời ghi thiếu hoặc gộp thành "bản tháng 12/2026")
        const string note = "giá, giờ, điện thoại vừa nêu";
        Check(r3.Text.Contains(note) && r3.Text.Contains("Khu tâm linh Tam Chúc 11/10/2026"), "Nêu ngày cập nhật khi trích giờ mở cửa (Tam Chúc)", r3.Text);
        var ctxSaPa = TravelRetriever.Build(s, "Đi Sa Pa nên ở khu nào?", [], now, out _);
        if (ctxSaPa.Contains("  - Thai Binh Sa Pa Hotel (") && ctxSaPa.Contains("  - Chau Long Sapa Hotel ("))
        {
            var r8 = Run("Đi Sa Pa nên ở khu nào?", "- Thai Binh Sa Pa Hotel: USD22–25 (theo bản tháng 12/2026).\n- Chau Long Sapa Hotel: USD50–160.");
            Check(r8.Text.Contains("Thai Binh Sa Pa Hotel 28/03/2018") && r8.Text.Contains("Không ghi ngày cập nhật: Chau Long Sapa Hotel"),
                "Nêu đúng ngày từng khách sạn khi mô hình gộp thành bản 12/2026", r8.Text[^Math.Min(300, r8.Text.Length)..]);
            var r9 = Run("Đi Sa Pa nên ở khu nào?", "- Thai Binh Sa Pa Hotel: USD22–25 (theo Wikivoyage, cập nhật 28/03/2018).");
            Check(!r9.Text.Contains(note), "Không thêm dòng ngày khi câu trả lời đã ghi đúng năm cập nhật");
            var r10 = Run("Đi Sa Pa nên ở khu nào?", "Có thể ở Thai Binh Sa Pa Hotel gần trung tâm.");
            Check(!r10.Text.Contains(note), "Không thêm dòng ngày khi chỉ nhắc tên, không trích số liệu");
        }
        else Check(false, "Ngữ cảnh Sa Pa có Thai Binh Sa Pa Hotel và Chau Long Sapa Hotel (dữ liệu kiểm thử ngày cập nhật)");
        var r12 = Run("Sài Gòn có gì chơi?", "- Dinh Độc Lập: vé 40.000 đồng, điện thoại +84 8 969 3272 (theo bản tháng 12/2026).");
        Check(!TravelRetriever.Build(s, "Sài Gòn có gì chơi?", [], now, out _).Contains("  - Independence Palace (") || r12.Text.Contains("Independence Palace 08/11/2025"),
            "Nhận ra mục gọi bằng tên tiếng Việt qua số điện thoại, giá (Dinh Độc Lập)", r12.Text[^Math.Min(300, r12.Text.Length)..]);
        var r11 = Run("Lịch trình 3 ngày ở London", "Ngày 1: British Museum (mở cửa 10:00, theo Wikivoyage cập nhật năm 2024).");
        Check(!r11.Text.Contains(note), "Không thêm dòng ngày khi đã ghi năm (British Museum 2024)");
        // Địa điểm tỉnh thành bổ sung 12/2026: ghi ngày, ghi nguồn theo từng dòng; mục gọi bằng tên khác vẫn được ghi nguồn qua số liệu đã trích
        var r13 = Run("Quê Bác Hồ ở Nghệ An mở cửa mấy giờ?", "Khu di tích Kim Liên mở cửa 07:00 - 17:00, miễn phí.");
        Check(r13.Text.Contains("Khu di tích Kim Liên (Làng Sen, quê Bác Hồ) 03/11/2026") && r13.Text.Contains("trích từ Wikivoyage tiếng Việt"),
            "Kim Liên: ngày cập nhật và nguồn Wikivoyage tiếng Việt", r13.Text[^Math.Min(300, r13.Text.Length)..]);
        var r14 = Run("Mù Cang Chải có bay dù lượn không?", "Có, bay dù lượn đôi ở đèo Khau Phạ giá từ 2.190.000 đồng.");
        Check(r14.Text.Contains("Bay dù lượn đôi đèo Khau Phạ 10/11/2026") && r14.Text.Contains("phỏng dịch từ Wikivoyage tiếng Anh")
              && r14.Links.Any(l => l.Url.StartsWith("https://en.wikivoyage.org/")),
            "Mục gọi bằng tên khác nhưng trích giá vẫn được ghi nguồn (dù lượn Khau Phạ)", r14.Text[^Math.Min(400, r14.Text.Length)..]);
        // Số tháng, thời lượng không phải giá, giờ: không thêm dòng ngày cập nhật thừa (lỗi ở lần chạy v1.8.2)
        var r15 = Run("Đi Trung Quốc nên đi đâu?", "- **Thâm Quyến:** công viên Cửa sổ thế giới (Window of The World). (Thời gian đẹp nhất: tháng 10, 11, 12).");
        Check(!r15.Text.Contains(note), "Không nhầm số tháng thành giá, giờ (Window of The World)", r15.Text);
        var r16 = Run("Lịch trình 2 ngày ở Quảng Trị", "Sáng: Di tích Hiền Lương – Bến Hải (cầu Hiền Lương, vĩ tuyến 17) (khoảng 1.5 giờ)");
        Check(!r16.Text.Contains(note), "Không nhầm thời lượng, vĩ tuyến 17 thành giờ mở cửa (Hiền Lương)", r16.Text);
        // Lỗi thấy ở lần chạy v1.8.3
        var hg = TravelRetriever.Build(s, "Khi nào đi Hà Giang đẹp nhất?", [], now, out _);
        Check(hg.Contains("tháng 10, 11: Mùa hoa tam giác mạch"), "Hỏi thời điểm: ngữ cảnh có ghi chú theo tháng (Hà Giang, tam giác mạch)");
        var md = TravelRetriever.Build(s, "Măng Đen có gì chơi?", [], now, out _);
        Check(md.Contains("Gỏi lá") && md.Contains("Khu vực nên ở:"), "Hỏi có gì chơi: ngữ cảnh có món nên thử và nơi ở (Măng Đen)");
        var hk = TravelRetriever.Build(s, "Lịch trình 3 ngày ở Hồng Kông", [], now, out _);
        Check(hk.Contains("Cả ngày: Hong Kong Disneyland"), "Hồng Kông 3 ngày: không bỏ trống ban ngày khi còn điểm trọn ngày");
        Check(TravelRetriever.Build(s, "Lịch trình 4 ngày ở Tokyo", [], now, out _).Contains("Chiều: tự do"), "Buổi trống được ghi rõ là tự do (Tokyo ngày 1)");
        var r17 = Run("Chùa Tam Chúc mở cửa mấy giờ?", "Khu tâm linh Tam Chúc mở cửa 06:30 - 18:30 (theo Wikivoyage, cập nhật 11/10/2026).");
        Check(r17.Text.Contains("hãy kiểm tra lại trước khi đi"), "Trích giờ mở cửa thì luôn có lời nhắc kiểm tra lại (Tam Chúc)", r17.Text);
        var r18 = Run("Ăn đồ gì ngon ở Huế?", "* **Hông Thùy** (86 Hàn Thuyên): các món ốc giá 30,000 - 60,000 dong (cập nhật 31/01/2024).");
        Check(!r18.Text.Contains("Blind Massage"), "Giá của quán ăn không bị gán ngày của nơi khác (Hông Thùy, Blind Massage)", r18.Text);
        Check(!r4.Text.Contains("kiểm tra lại"), "Không trích giá, giờ thì không thêm lời nhắc (Đà Lạt)");
        // Ngữ cảnh theo mùa và món ăn
        var c1 = TravelRetriever.Build(s, "Đi đâu ngắm lá vàng mùa thu?", [], now, out var ids1);
        Check(c1.Contains("LÁ VÀNG, LÁ ĐỎ") && c1.Contains("- Kyoto (Nhật Bản)") && ids1.Count > 3, "Hỏi lá vàng: đưa nơi có ghi chú lá vàng, lá đỏ");
        Check(!TravelRetriever.Build(s, "La Vang ở đâu?", [], now, out _).Contains("LÁ VÀNG"), "La Vang không bị hiểu là lá vàng");
        Check(TravelRetriever.Build(s, "Món ăn ngon của Việt Nam là gì?", [], now, out _).Contains("Món nên thử: "), "Hỏi món ăn Việt Nam: có món của từng nơi trong ngữ cảnh");
        var r5 = Run("Ma Cao có gì chơi?", "Ở Ma Cao có The Venetian tái hiện Venice.");
        Check(!r5.Text.Contains("Venice lấy từ"), "Không ghi nguồn cho điểm đến không có trong ngữ cảnh (Venice)");
        Check(r5.Links.All(l => l.Url.StartsWith("https://") && l.LicenseUrl.StartsWith("https://creativecommons.org/")), "Link nguồn, giấy phép là https");
    }

    // ---------- Lịch sử trò chuyện (CSDL tạm, LLM giả) ----------
    private sealed class FakeLlm : ILlmClient
    {
        public IReadOnlyList<LlmMessage> Last = [];
        public Func<Task>? Before;
        public string? Reply;
        public async Task<LlmResult> CompleteAsync(IReadOnlyList<LlmMessage> messages, CancellationToken ct)
        {
            Last = messages.ToList();
            if (Before is not null) await Before();
            return new LlmResult(Reply ?? "Trả lời thử " + messages.Count(m => m.Role == "user"), 12, 10, 2);
        }
    }

    private sealed class FakeRepo(TravelSnapshot s) : ITravelRepository
    {
        private long _next;
        public readonly List<(long Session, string Content)> Log = [];
        public readonly Dictionary<long, DateTime> Started = [];
        public TravelSnapshot GetSnapshot() => s;
        public long CreateSession(DateTime now) { Started[++_next] = now; return _next; }
        public void LogMessage(long sessionId, string role, string content, bool isAnswered, DateTime now) => Log.Add((sessionId, content));
        public void DeleteLoggedMessages(long sessionId, DateTime startedAt)
        { if (Started.TryGetValue(sessionId, out var t) && t == startedAt) Log.RemoveAll(x => x.Session == sessionId); }
        public void LogUsage(long sessionId, DateTime now, string model, int promptTokens, int completionTokens, decimal costUsd, bool guardRetry) { }
        public UsageSummary GetUsageSummary(DateTime now) => new(0, 0, 0, 0, 0, 0);
    }

    // ---------- Khách ốm, gặp nạn, mất giấy tờ ----------
    private static void KhanCapTests(TravelSnapshot s, DateTime now)
    {
        Check(s.SoKhanCaps.Count >= 44, "có số khẩn cấp các nước");
        foreach (var nuoc in s.DiemDens.Select(d => d.QuocGia).Distinct()) Check(s.SoKhanCaps.Any(x => x.QuocGia == nuoc), "số khẩn cấp " + nuoc);
        foreach (var d in s.DiemDens) Check(s.HoTros.Any(h => h.Loai == "benh_vien" && h.DiemDenId == d.Id), "có bệnh viện: " + d.Ten);

        // Câu đơn: loại tình huống. ! = nguy hiểm, + = chỉ kèm vào câu trả lời du lịch. null: không phải tình huống cần giúp.
        foreach (var (cau, mong) in new (string, string?)[]
        {
            ("t đang đi thì ốm sắp chết", "YTe!"), ("toi bi om o da nang", "YTe"), ("bị sốt cao ở Huế", "YTe"), ("con tôi co giật", "YTe!"), ("bạn tôi bị tai nạn xe ở Đà Lạt", "YTe!"), ("dau bung qua", "YTe"),
            ("bệnh viện gần Hội An", "YTe"), ("nhà thuốc ở Sa Pa", "YTe"), ("bị rắn cắn", "YTe!"), ("kho tho qua", "YTe!"), ("tôi không muốn sống nữa", "YTe!"),
            ("mất hộ chiếu ở Bangkok", "GiayTo"), ("mat passport o nhat", "GiayTo"), ("bị móc túi ở Paris", "AnNinh"), ("tôi bị lạc ở Tokyo", "AnNinh"), ("mất ví rồi", "AnNinh"),
            ("đại sứ quán Việt Nam ở Hàn Quốc", "HoiThongTin"), ("đồn công an ở Hà Nội", "HoiThongTin"), ("số khẩn cấp ở Pháp", "HoiThongTin"),
            ("tôi hơi sốt, có chỗ nào chơi nhẹ nhàng ở Đà Lạt không", "YTe+"),
            ("tôi muốn xuống sài gòn", null), ("nên đi đâu?", null), ("Đà Lạt có gì chơi", null), ("đau đầu không biết chọn Huế hay Hội An", null), ("đói sắp chết, ăn gì ở Huế", null), ("ốc ở Sài Gòn ăn đâu ngon", null),
            ("đi biển cho khỏi bị say nắng", null), ("Hà Nội có hay bị móc túi không", null), ("cho tôi ôm trọn cảnh Sa Pa", null), ("bun dau mam tom o dau ngon", null), ("nước sốt phở", null), ("đi từ từ thôi cũng được", null),
            ("đi đâu đầu năm", null), ("nóng muốn chết, đi đâu cho mát", null), ("bảo tàng công an ở Hà Nội", null), ("lịch trình 3 ngày ở Huế", null), ("quán nào ngon ở Đà Nẵng", null), ("mất bao lâu từ Hà Nội đi Sa Pa", null),
        })
        {
            var t = KhanCap.Doc(s, cau, [], now);
            var co = t is null ? null : t.Loai + (t.NguyHiem ? "!" : "") + (t.ChiHoTro ? "" : "+");
            Check(co == mong, $"tình huống \"{cau}\"", $"cần {mong ?? "không"}, được {co ?? "không"}");
        }

        // Nhiều lượt: (các câu, câu cuối phải có, câu cuối không được có)
        string Cuoi(params string[] luot) => TravelRetriever.Build(s, luot[^1], luot[..^1].Reverse().ToList(), now, out _);
        void Ctx(string[] luot, string[] co, string[] khong)
        {
            var c = Cuoi(luot);
            foreach (var x in co) Check(c.Contains(x), $"{string.Join(" → ", luot)}: có \"{x}\"", c.Length > 600 ? c[..600] : c);
            foreach (var x in khong) Check(!c.Contains(x), $"{string.Join(" → ", luot)}: không có \"{x}\"");
        }
        const string Giup = "KHÁCH CẦN TRỢ GIÚP";
        string[] anh = ["tôi muốn xuống sài gòn", "t đang đi thì ốm sắp chết", "nên đi đâu?"];
        Ctx(anh[..1], ["Khách mới chỉ nói muốn đi TP. Hồ Chí Minh", "Dinh Độc Lập", "Cơm tấm", "Khu vực lưu trú"], [Giup, "Independence Palace", "40.000", "40,000"]);
        Ctx(anh[..2], [Giup, "113 hoặc 115", "Bệnh viện Chợ Rẫy", "201B Nguyễn Chí Thanh"], ["Dinh Độc Lập", "Cơm tấm"]);
        Ctx(anh, [Giup, "113 hoặc 115", "Bệnh viện Chợ Rẫy", "nêu ở câu trước"], ["Dinh Độc Lập", "Independence"]);
        Ctx([.. anh, "đỡ rồi, giờ đi chơi đâu ở Sài Gòn"], ["Dinh Độc Lập"], [Giup]);
        Ctx(["tôi bị sốt ở Đà Lạt", "lịch trình 2 ngày nhẹ nhàng"], [Giup, "Khách vẫn đang hỏi chuyện du lịch", "Hồ Xuân Hương"], []);
        Ctx(["bệnh viện ở Huế", "Huế có gì chơi"], ["Đại Nội"], [Giup]);
        Ctx(["tôi bị ốm"], [Giup, "chưa biết", "113 hoặc 115"], ["### Bệnh viện"]);
        Ctx(["tôi bị ốm", "ở Đà Nẵng"], [Giup, "### Bệnh viện", "Nơi: Đà Nẵng"], []);
        Ctx(["mất hộ chiếu ở Bangkok"], [Giup, "191", "Đại sứ quán Việt Nam tại Bangkok", KhanCap.BaoHoCongDan, "Bước 1"], ["### Bệnh viện"]);
        Ctx(["tôi đang ở Tokyo", "mất hộ chiếu rồi"], ["Nhật Bản", "110", "Đại sứ quán Việt Nam tại Tokyo"], []);
        Ctx(["đại sứ quán Hàn Quốc ở Hà Nội"], ["Cơ quan đại diện của Hàn Quốc tại Việt Nam"], ["Cơ quan đại diện Việt Nam ở"]);
        Ctx(["đại sứ quán Việt Nam ở Hàn Quốc"], ["Cơ quan đại diện Việt Nam ở Hàn Quốc"], ["Cơ quan đại diện của"]);
        Ctx(["đồn công an ở Hà Nội"], ["### Công an", "113"], ["### Bệnh viện"]);
        Ctx(["số cấp cứu ở Thái Lan là gì"], ["1669", "Khách chỉ hỏi để biết"], []);
        Ctx(["bị móc túi ở Paris mất hết tiền"], ["khóa thẻ", "Miromesnil"], []);
        foreach (var (c, n) in new (string, string?)[] { ("sang hàn tháng 3", "Hàn Quốc"), ("du lịch thái 5 ngày", "Thái Lan"), ("đi mỹ tho", null), ("đi sinh nhật", null), ("đi úp mì", null), ("đi thái nguyên", null), ("đi chủ nhật", null) })
            Check(KhanCap.NuocGoiTat(c) == n, "tên nước gọi tắt: " + c, KhanCap.NuocGoiTat(c));
        Check(KhanCap.Doc(s, "gọi cấp cứu giúp tôi", [], now) is { NguyHiem: true }, "cần cấp cứu vẫn là nguy hiểm");
        Ctx(["muốn đi nhật"], ["gợi ý ngay 3 đến 4 điểm đến", "Tokyo"], [Giup]);
        Check(FactCheck.BoGhiChuNoiBo("**Ngày 1 (dành trọn ngày; khu vực Mỹ Đức (cách khoảng 60 km)):**\n- **Lac Canh**: 11 Hàng Cá | This excellent restaurant is popular with locals.\n| Nơi | This is the one |\n- **Bún chả**: 1 Hàng Mành | bún chả")
              == "**Ngày 1 (Mỹ Đức (cách khoảng 60 km)):**\n- **Lac Canh**: 11 Hàng Cá\n| Nơi | This is the one |\n- **Bún chả**: 1 Hàng Mành | bún chả", "bỏ loại ngày và mô tả tiếng Anh chép từ dữ liệu", FactCheck.BoGhiChuNoiBo("- **Lac Canh**: 11 Hàng Cá | This excellent restaurant is popular with locals."));
        Check(FactCheck.BoGhiChuNoiBo("Ghé **Thảo Cầm Viên** [giải trí; khu vực Quận 1; khoảng 2 giờ; hợp buổi sáng] - vườn thú.") == "Ghé **Thảo Cầm Viên** - vườn thú.", "bỏ ghi chú nội bộ trong ngoặc vuông");
        Check(SourceAttribution.BoDongNguon("Đến Bệnh viện A.\n\nNguồn: địa chỉ, bản đồ © các cộng tác viên OpenStreetMap (ODbL); lấy ngày 02/01/2027.") == "Đến Bệnh viện A.", "bỏ dòng nguồn mô hình chép lại");
        Check(FactCheck.SaysNoData("Dữ liệu của mình hiện chưa ghi nhận thông tin về Tashkent."), "nhận ra câu chưa ghi nhận thông tin");
        Ctx(["bị chó cắn ở Sa Pa"], ["xà phòng"], ["không garô"]);
        Ctx(["bị rắn cắn ở Sa Pa", "giờ sao"], ["không garô"], []);
        Ctx(["lạc mất con ở Đà Nẵng"], ["gọi thêm 111", "phát loa"], []);
        Ctx(["bạn tôi ngất rồi"], ["còn thở không"], []);
        Check(KhanCap.GhiNguon("Lãnh sự quán Hoa Kỳ ở số 4 Lê Duẩn.", s, KhanCap.Doc(s, "lãnh sự quán Mỹ ở sài gòn", [], now)!).Text.Contains("Nguồn:"), "nhận ra cơ quan qua địa chỉ");
        Ctx(["xin visa Mỹ thì đến đâu, lãnh sự quán ở sài gòn địa chỉ nào"], ["Cơ quan đại diện của Mỹ tại Việt Nam", "4 Lê Duẩn"], []);
        Ctx(["lãnh sự quán Nhật Bản ở sài gòn"], ["Cơ quan đại diện của Nhật Bản tại Việt Nam"], []);
        Ctx(["đại sứ quán Việt Nam ở Nhật Bản"], ["Cơ quan đại diện Việt Nam ở Nhật Bản"], ["Cơ quan đại diện của"]);
        Ctx(["tôi bị sốt ở Đà Lạt", "cảm ơn"], [], [Giup]);
        Ctx(["tôi bị sốt ở Đà Lạt", "cảm ơn", "nên đi đâu?"], [Giup], []);
        Ctx(["mất ví ở Hội An, trong đó có cccd"], ["VNeID", "khóa thẻ"], []);
        Ctx(["bị cướp ở Mỹ"], ["911"], []);
        Ctx(["Dinh Độc Lập vé bao nhiêu"], ["CƠ SỞ THAM KHẢO"], [Giup]);

        // Sau khi mô hình trả lời
        var tt = KhanCap.Doc(s, anh[2], [anh[1], anh[0]], now)!;
        var ctx = Cuoi(anh);
        Check(KhanCap.BoSung("Bạn bình tĩnh nhé.", s, tt) is var bs && bs.StartsWith("**Gọi ngay 113 hoặc 115**") && bs.Contains("Chợ Rẫy"), "thiếu số và nơi khám thì bổ sung", bs);
        Check(KhanCap.BoSung("Gọi 115 ngay, đến Bệnh viện Chợ Rẫy.", s, tt) == "Gọi 115 ngay, đến Bệnh viện Chợ Rẫy.", "đủ ý thì giữ nguyên");
        Check(KhanCap.SoLa("Gọi 115 hoặc 113 ngay.", ctx).Count == 0, "số có trong dữ liệu");
        Check(KhanCap.SoLa("Hãy gọi 911 ngay.", ctx).Count == 1, "số lạ bị phát hiện");
        Check(KhanCap.TraLoiSan(s, tt) is var san && san.Contains("113 hoặc 115") && san.Contains("Chợ Rẫy"), "câu soạn sẵn đủ số và nơi khám", san);
        var (coNguon, lk) = KhanCap.GhiNguon("Gọi 115 ngay, đến Bệnh viện Chợ Rẫy.", s, tt);
        Check(coNguon.Contains("OpenStreetMap") && lk.Any(l => l.Label.Contains("Chợ Rẫy")), "ghi nguồn bản đồ", coNguon);
        Check(lk.All(l => l.Url.StartsWith("https://")), "liên kết nguồn là https");
        // CSDL cũ chưa có hai bảng mới vẫn chạy
        var cu = s with { SoKhanCaps = [], HoTros = [] };
        Check(KhanCap.Doc(cu, anh[1], [], now) is null && !TravelRetriever.Build(cu, anh[1], [], now, out _).Contains(Giup), "CSDL cũ không có dữ liệu khẩn cấp");

        // Hết lượt gọi mô hình khi khách gặp nạn: vẫn có số và nơi khám
        var llm = new FakeLlm { Before = () => throw new LlmException("hết lượt", 429) };
        var hong = QuaDichVu(s, llm, now, "chet");
        Check(hong.Answered && hong.Reply.Contains("113 hoặc 115") && hong.Reply.Contains("Chợ Rẫy"), "mất mô hình lúc khách gặp nạn vẫn trả lời", hong.Reply);
        var that = QuaDichVu(s, new FakeLlm { Reply = "Bạn bình tĩnh, gọi 999 ngay nhé." }, now, "chet");
        Check(!that.Reply.Contains("999") && that.Reply.Contains("113 hoặc 115"), "mô hình bịa số khẩn cấp thì dùng câu soạn sẵn", that.Reply);
        var choi = QuaDichVu(s, new FakeLlm { Before = () => throw new LlmException("hết lượt", 429) }, now, "choi");
        Check(!choi.Answered, "mất mô hình ở câu du lịch thì vẫn báo lỗi như cũ", choi.Reply);
    }

    private static ChatResponse QuaDichVu(TravelSnapshot s, FakeLlm llm, DateTime now, string kieu)
    {
        var dir = Path.Combine(Path.GetTempPath(), "dulich_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var prompt = Path.Combine(dir, "prompt.md");
            File.WriteAllText(prompt, "Trợ lý du lịch.");
            var chat = new ChatService(new FakeRepo(s), llm, new AppSettings("x", "http://localhost", "gia-lap", 0.4, 100, 10, "max_tokens", true, null, "", prompt, 500, 10, null, false, 0, 0, null), () => now,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<ChatService>.Instance, new ChatHistory(Path.Combine(dir, "ls.db")));
            return chat.HandleAsync(kieu == "chet" ? "ở sài gòn t ốm sắp chết" : kieu == "choi" ? "Đà Lạt có gì chơi" : kieu, null, CancellationToken.None, "a").GetAwaiter().GetResult();
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    // ---------- Nút Google Maps ----------
    private static void GoogleMapsTests(TravelSnapshot s, DateTime now)
    {
        int Id(string ten) => s.DiemDens.First(d => d.Ten == ten).Id;
        var dl = GoogleMaps.Nuts("- Sáng: **Ga Đà Lạt**, rồi **Hồ Xuân Hương**.\n- Tối: Chợ Đà Lạt và chợ đêm.\n\nNguồn: dữ liệu nhóm tự biên soạn (Langbiang).", s, [Id("Đà Lạt")]);
        Check(string.Join("|", dl.Select(x => x.Label)) == "Ga Đà Lạt|Hồ Xuân Hương|Chợ Đà Lạt và chợ đêm", "nút Google Maps theo thứ tự trong câu, không lấy dòng nguồn", string.Join("|", dl.Select(x => x.Label)));
        Check(dl[2].BanDo == "Chợ Đà Lạt, Đà Lạt, Việt Nam" && dl[2].Url.StartsWith("https://www.google.com/maps/search/?api=1&query=Ch%E1%BB%A3"), "ô tìm kiếm Google Maps", dl[2].Url);
        Check(GoogleMaps.Nuts("Bạn đi ga đà lạtt và gà Đà Lạt", s, [Id("Đà Lạt")]).Count == 0, "khác dấu hoặc dính chữ thì không gắn nút");
        Check(GoogleMaps.Nuts("Sáng: Thiền viện Trúc Lâm. Chiều: Hồ Tuyền Lâm.", s, [Id("Đà Lạt")]).Select(x => x.Label).SequenceEqual(["Thiền viện Trúc Lâm", "Hồ Tuyền Lâm"]), "tên gộp hai nơi được nhắc riêng thì mỗi nơi một nút");
        Check(GoogleMaps.Nuts("Ga Đà Lạt", s, [Id("Huế")]).Count == 0, "chỉ gắn nơi thuộc điểm đến đang nói");
        var bv = s.HoTros.First(h => h.Ten == "Severance Hospital");
        Check(GoogleMaps.NutHoTro(bv, s).BanDo == "세브란스병원, Seoul, Hàn Quốc", "bệnh viện nước ngoài tìm bằng tên bản địa", GoogleMaps.NutHoTro(bv, s).BanDo);
        var vq = s.HoTros.First(h => h.Ten == "Bệnh viện Vinmec Phú Quốc");
        Check(GoogleMaps.NutHoTro(vq, s).BanDo is { } vqb && vqb.Split("Phú Quốc").Length == 3, "không lặp tên nơi trong ô tìm", GoogleMaps.NutHoTro(vq, s).BanDo);
        var ha = s.CoSos.First(x => x.DiemDenId == Id("Hội An") && x.Ten == "Bale Well Restaurant");
        Check(GoogleMaps.Nuts("Ghé Bale Well Restaurant.", s, [Id("Hội An")])[0].BanDo!.Contains(ha.DiaChi!), "quán ăn tìm kèm địa chỉ", GoogleMaps.Nuts("Ghé Bale Well Restaurant.", s, [Id("Hội An")])[0].BanDo);
        Check(GoogleMaps.NutsTheoLuot("cho tôi xem bản đồ", "Bấm nút Google Maps ở dưới.", "Ghé **Ga Đà Lạt** nhé.", s, [Id("Đà Lạt")])[0].Label == "Ga Đà Lạt", "xin bản đồ thì lấy nơi của câu trước");
        Check(GoogleMaps.NutsTheoLuot("bản đồ Huế", "Bấm nút ở dưới.", null, s, [Id("Huế")])[0].BanDo == "Huế, Việt Nam", "xin bản đồ cả điểm đến");
        Check(GoogleMaps.NutsTheoLuot("Huế có món gì", "Bún bò Huế.", null, s, [Id("Huế")]).Count == 0, "không hỏi bản đồ thì không thêm nút thừa");
        var mv = KhanCap.Doc(s, "mất ví ở Hội An", [], now)!;
        Check(KhanCap.GhiNguon("Gọi 113.", s, mv).Links.Any(l => l.BanDo == "công an phường gần đây"), "mất ví thì có nút tìm công an gần chỗ khách");
        // Lưu vào lịch sử rồi đọc lại vẫn là nút bản đồ; nguồn thường không có trường banDo
        var json = System.Text.Json.JsonSerializer.Serialize(dl[0], new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Check(json.Contains("\"banDo\"") && System.Text.Json.JsonSerializer.Deserialize<SourceLink>(json, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)) == dl[0], "nút bản đồ lưu được vào lịch sử", json);
    }

    // ---------- Quán ăn quanh một khu vực ----------
    private static void TimQuanTests(TravelSnapshot s, DateTime now)
    {
        // Dữ liệu
        var tinh = s.TinhThanhs.Select(t => t.Ten).ToHashSet();
        Check(s.QuanAns.Count > 15000 && s.KhuVucs.Count > 10000, "đủ dữ liệu quán ăn và khu vực", $"{s.QuanAns.Count}, {s.KhuVucs.Count}");
        Check(s.QuanAns.All(q => tinh.Contains(q.Tinh)) && s.KhuVucs.All(k => tinh.Contains(k.Tinh)), "quán và khu vực thuộc 34 tỉnh, thành", string.Join(", ", s.QuanAns.Select(q => q.Tinh).Concat(s.KhuVucs.Select(k => k.Tinh)).Where(t => !tinh.Contains(t)).Distinct().Take(3)));
        Check(s.QuanAns.All(q => q.Lat is > 6 and < 23.5 && q.Lon is > 102 and < 117.5 && q.Loai is "quan_an" or "ca_phe" or "do_an_nhanh" or "bar" or "banh" && !q.Ten.Contains('*') && !(q.Ten + q.DiaChi).Contains('\u00d0') && q.Ten.Trim() == q.Ten && (!q.CoSoNha || q.DiaChi is not null && q.DiaChi.Any(char.IsDigit) && !q.DiaChi.StartsWith("gần "))),
            "từng quán có tọa độ, loại, tên hợp lệ", s.QuanAns.FirstOrDefault(q => q.Ten.Contains('*') || q.Ten.Trim() != q.Ten)?.Ten);
        Check(s.TinhThanhs.All(t => s.QuanAns.Any(q => q.Tinh == t.Ten)), "tỉnh nào cũng có quán", s.TinhThanhs.FirstOrDefault(t => s.QuanAns.All(q => q.Tinh != t.Ten))?.Ten);

        // Mỗi dòng: các lượt hỏi cách nhau bằng " ||| ", xét lượt cuối. "kèm": mô hình trả lời, danh sách quán chỉ đưa thêm.
        static string Tom(TimQuan.YeuCau? y) => y is null ? "-" : (y.KemMoHinh ? "kèm " : "") + (y.Khac ? "thêm " : "") + y.LoiTim + (y.QuanhDay ? " gần đây" : "")
            + (y.Nois.Count > 0 ? " @ " + string.Join(" + ", y.Nois.Select(n => n.TenDayDu)) : "") + (y.LuaChon.Count > 0 ? " chọn" : "") + (y.NoiLa is null ? "" : " lạ: " + y.NoiLa);
        foreach (var (hoi, mong) in new[]
        {
            ("loanh quanh hà đông có quán ăn nào", "quán ăn @ Hà Đông, Hà Nội"), ("loanh quanh ha dong co quan an nao", "quán ăn @ Hà Đông, Hà Nội"), ("quan an quanh ha dong", "quán ăn @ Hà Đông, Hà Nội"),
            ("Gần Hà Đông ăn gì ngon?", "quán ăn @ Hà Đông, Hà Nội"), ("quán cà phê ở Cầu Giấy", "quán cà phê @ Cầu Giấy, Hà Nội"), ("quan ca phe o cau giay", "quán cà phê @ Cầu Giấy, Hà Nội"),
            ("quán ăn ở phường Mộ Lao", "quán ăn @ phường Mộ Lao, Hà Đông, Hà Nội"), ("quán ăn đường Tô Hiệu Hà Đông", "quán ăn @ đường Tô Hiệu, Hà Đông, Hà Nội"), ("lẩu quận 10", "quán lẩu @ Quận 10, TP. Hồ Chí Minh"),
            ("quán ăn q1", "quán ăn @ Quận 1, TP. Hồ Chí Minh"), ("nhà hàng gần Hồ Tây", "quán ăn @ Hồ Tây, Hà Nội"), ("ăn gì quanh chợ Bến Thành", "quán ăn @ Chợ Bến Thành, TP. Hồ Chí Minh"),
            ("bia hơi Tạ Hiện", "quán nhậu @ Tạ Hiện, Hà Nội"), ("quán ăn gần bệnh viện Bạch Mai", "quán ăn @ Bệnh viện Bạch Mai, Hà Nội"), ("bún bò Huế ở Hà Đông", "quán bún bò @ Hà Đông, Hà Nội"),
            ("quán ăn Hàn Quốc ở Cầu Giấy", "nhà hàng Hàn Quốc @ Cầu Giấy, Hà Nội"), ("quán ăn đường Nguyễn Huệ Quận 1", "quán ăn @ đường Nguyễn Huệ, Quận 1, TP. Hồ Chí Minh"), ("nem nướng quận 10", "quán nem nướng @ Quận 10, TP. Hồ Chí Minh"),
            ("quán ăn gần sân bay Tân Sơn Nhất", "quán ăn @ Sân bay Tân Sơn Nhất, TP. Hồ Chí Minh"), ("quán ăn ở Tân Lập", "quán ăn chọn"), ("quán ăn gần phố đi bộ", "quán ăn chọn"),
            ("quán ăn gần trường tiểu học Kim Đồng", "quán ăn lạ: trường tiểu học Kim Đồng"), ("vincom hà đông có quán nào", "quán ăn @ Hà Đông, Hà Nội lạ: vincom hà đông"),
            ("quán mở 24h ở Cầu Giấy", "quán ăn @ Cầu Giấy, Hà Nội"), ("quán ăn gần đây", "quán ăn gần đây"), ("quanh chỗ mình có quán cà phê nào không", "quán cà phê gần đây"),
            // Quanh điểm tham quan: có tọa độ riêng, chỉ biết quận huyện, tên có lẫn tên nơi khác, nhiều nơi cùng tên
            ("quanh lăng tự đức có quán ăn nào", "quán ăn @ Lăng Tự Đức, Huế"), ("quanh lăng chủ tịch hồ chí minh có quán ăn nào", "quán ăn @ Lăng Chủ tịch Hồ Chí Minh, Hà Nội"), ("gần đền Gióng có quán ăn nào", "quán ăn @ Sóc Sơn, Hà Nội lạ: Đền Gióng"),
            ("quán ăn gần đền Mẫu Âu Cơ", "quán ăn @ Hạ Hòa, Phú Thọ lạ: Đền Mẫu Âu Cơ"), ("gần chùa Linh Ứng có quán ăn nào", "quán ăn chọn"), ("quán ăn gần thác Bản Giốc", "quán ăn @ Thác Bản Giốc, Trùng Khánh, Cao Bằng"),
            // Cả điểm đến hoặc kèm việc khác: mô hình trả lời
            ("quán ăn ở Đà Lạt", "quán ăn @ Đà Lạt, Lâm Đồng"), ("quán ăn ngon ở Đà Lạt", "kèm quán ăn @ Đà Lạt, Lâm Đồng"), ("quán cà phê nào đẹp ở Đà Lạt", "kèm quán cà phê @ Đà Lạt, Lâm Đồng"), ("lịch trình 1 ngày ở Hà Đông có quán ăn", "kèm quán ăn @ Hà Đông, Hà Nội"), ("Hà Đông có món gì ngon", "kèm quán ăn @ Hà Đông, Hà Nội"), ("quán lẩu ở Đà Nẵng", "quán lẩu @ Đà Nẵng"),
            // Không hỏi quán
            ("đi Huế nên ăn gì", "-"), ("gần Hà Đông có gì chơi", "-"), ("điểm tham quan nào ở Hà Đông", "-"), ("khách sạn ở Cầu Giấy", "-"), ("đại sứ quán Hàn Quốc ở Hà Nội", "-"), ("nhà hàng ở Tokyo", "-"), ("quán ăn ngon ở Lào", "-"),
            ("bún chả là món của tỉnh nào", "-"), ("Lên lịch trình 3 ngày ở Đà Lạt", "-"), ("tháng 12 đi đâu", "-"), ("cà phê trứng là gì", "-"),
            // Nối tiếp
            ("loanh quanh hà đông có quán ăn nào ||| quán khác", "thêm quán ăn @ Hà Đông, Hà Nội"), ("loanh quanh hà đông có quán ăn nào ||| còn cà phê thì sao", "quán cà phê @ Hà Đông, Hà Nội"),
            ("loanh quanh hà đông có quán ăn nào ||| còn Cầu Giấy?", "quán ăn @ Cầu Giấy, Hà Nội"), ("quán lẩu hà đông ||| còn quán nào nữa không", "thêm quán lẩu @ Hà Đông, Hà Nội"),
            ("quán ăn ở Đà Lạt ||| quán khác", "thêm quán ăn @ Đà Lạt, Lâm Đồng"), ("quán ăn ở Tân Lập ||| Thái Nguyên", "quán ăn @ phường Tân Lập, Thái Nguyên"), ("Hồ Gươm có gì hay ||| gần đó có quán ăn nào", "quán ăn @ Hồ Gươm, Hà Nội"),
            ("loanh quanh hà đông có quán ăn nào ||| đi Huế mấy ngày", "-"), ("loanh quanh hà đông có quán ăn nào ||| cảm ơn nhé", "-"), ("loanh quanh hà đông có quán ăn nào ||| quán bún chả mở cửa mấy giờ", "-"),
            ("quán ăn ở Sa Pa ||| còn Hà Giang?", "quán ăn @ Hà Giang, Tuyên Quang"), ("lãnh sự quán Nhật Bản ở Sài Gòn", "-"),
            ("quán ăn Hà Đông Hà Nội", "quán ăn @ Hà Đông, Hà Nội"), ("quán ăn ở Hải An, Hải Phòng", "quán ăn @ Hải An, Hải Phòng"), ("quán ăn ở Cần Giờ TP HCM", "quán ăn @ Cần Giờ, TP. Hồ Chí Minh"),
        })
        {
            var luot = hoi.Split(" ||| ");
            var co = Tom(TimQuan.Doc(s, luot[^1], luot[..^1].Reverse().ToList()));
            Check(co == mong, $"Hỏi quán: \"{hoi}\" → {mong}", "thực tế: " + co);
        }

        // Câu trả lời: chỉ tên và địa chỉ, mỗi quán một link; "quán khác" không lặp lại
        const string HaDong = "loanh quanh hà đông có quán ăn nào";
        var (dau, nguon) = TimQuan.TraLoi(s, TimQuan.Doc(s, HaDong, [])!, []);
        List<string> Ten(string t) => System.Text.RegularExpressions.Regex.Matches(t, @"(?m)^\d+\. \*\*(.+?)\*\*: (.+)$").Select(m => m.Groups[1].Value + "|" + m.Groups[2].Value).ToList();
        Check(Ten(dau).Count == TimQuan.MoiLan && Ten(dau).All(t => t.Contains("phường ") || t.Contains("xã ")), "liệt kê đủ tên và địa chỉ", dau);
        Check(Ten(dau).Select(t => t.Split('|')[0]).SequenceEqual(nguon.Where(n => n.Ghim is not null).Select(n => n.Label)), "mỗi quán có một link, đúng thứ tự", string.Join(", ", nguon.Select(n => n.Label)));
        Check(nguon.Where(n => n.Ghim is not null).All(n => System.Text.RegularExpressions.Regex.IsMatch(Uri.UnescapeDataString(n.Ghim!), @"^https://www\.google\.com/maps/search/\?api=1&query=\d+\.\d+,\d+\.\d+$")), "link ghim là tọa độ");
        Check(dau.EndsWith(TimQuan.DongNguon) && nguon[^1] == TimQuan.OSM, "ghi công OpenStreetMap", dau);
        var (sau, _) = TimQuan.TraLoi(s, TimQuan.Doc(s, "quán khác", [HaDong])!, [dau]);
        Check(Ten(sau).Count >= 4 && !Ten(sau).Intersect(Ten(dau)).Any(), "\"quán khác\" không nêu lại quán cũ", sau);
        var coSo = s.QuanAns.First(q => q.CoSoNha && q.QuanHuyenCu == "Hà Đông");
        var khong = s.QuanAns.First(q => !q.CoSoNha && q.DiaChi is not null);
        Check(GoogleMaps.NutQuan(coSo).BanDo is { } bd && bd.StartsWith(coSo.Ten + ", " + coSo.DiaChi) && bd.EndsWith(coSo.Tinh), "quán có số nhà mở bằng tên và địa chỉ", GoogleMaps.NutQuan(coSo).BanDo);
        Check(GoogleMaps.NutQuan(khong).Url == GoogleMaps.NutQuan(khong).Ghim, "quán không có số nhà mở thẳng tọa độ", GoogleMaps.NutQuan(khong).Url);
        Check(s.QuanAns.Where(q => q.QuanHuyenCu == "Hà Đông").All(q => TimQuan.Km(q.Lat, q.Lon, 20.97, 105.77) < 12), "quán ở Hà Đông nằm trong Hà Đông");
        Check(TimQuan.TraLoi(s, TimQuan.Doc(s, "quán ăn ngon gần hồ gươm", [])!, []).TraLoi.Contains("không có đánh giá"), "hỏi quán ngon thì nói rõ không có đánh giá");
        Check(TimQuan.TraLoi(s, TimQuan.Doc(s, "quán ăn rẻ mở khuya ở hà đông", [])!, []).TraLoi.Contains("chưa có giờ mở cửa, giá của quán") && !dau.Contains("chưa có"), "hỏi giờ, giá thì nói rõ chưa có");
        Check(TimQuan.TraLoi(s, TimQuan.Doc(s, "quán ăn gần đây", [])!, []) is { Nguon: [{ BanDo: "quán ăn gần đây" }] } gd && gd.TraLoi.Contains("không biết bạn đang đứng ở đâu"), "hỏi gần chỗ đang đứng thì mở Google Maps");
        Check(TimQuan.TraLoi(s, TimQuan.Doc(s, "quán ăn gần trường tiểu học Kim Đồng", [])!, []) is { Nguon: [{ BanDo: "quán ăn gần trường tiểu học Kim Đồng" }] } la && !la.TraLoi.Contains("1. "), "nơi chưa có dữ liệu thì không bịa quán");

        // Hỏi riêng một quán vừa liệt kê; nút của quán mô hình nhắc tên
        var quan2 = Ten(dau)[1].Split('|')[0];
        Check(TimQuan.VeQuan(s, "quán số 2 mở cửa mấy giờ", [dau]) is { } v2 && v2.TraLoi.StartsWith($"**{quan2}**") && v2.Nguon[0].Label == quan2, "hỏi quán số 2");
        Check(TimQuan.VeQuan(s, Ten(dau)[3].Split('|')[0] + " giá bao nhiêu", [dau]) is { } v4 && v4.TraLoi.StartsWith($"**{Ten(dau)[3].Split('|')[0]}**"), "hỏi quán theo tên");
        Check(TimQuan.VeQuan(s, "đi Huế mất bao nhiêu tiền", [dau]) is null && TimQuan.VeQuan(s, "quán số 2 mở cửa mấy giờ", []) is null, "không phải hỏi quán vừa liệt kê");
        var lichSu = new List<LlmMessage> { new("user", HaDong), new("assistant", dau), new("user", "quán số 2 mở cửa mấy giờ"), new("assistant", TimQuan.VeQuan(s, "quán số 2 mở cửa mấy giờ", [dau])!.Value.TraLoi) };
        Check(TimQuan.CauTruoc(lichSu, 6).SequenceEqual([HaDong]), "câu hỏi riêng một quán không làm mất khu vực đang nói");
        var daLat = TimQuan.Doc(s, "quán ăn ở Đà Lạt", [])!;
        var nguCanh = TimQuan.NguCanh(s, daLat);
        var mau = System.Text.RegularExpressions.Regex.Match(nguCanh, @"(?m)^- (.+?): (.+)$");
        Check(nguCanh.Contains("QUÁN ĂN QUANH Đà Lạt") && TimQuan.QuanTrongCau(s, daLat, $"Bạn ghé **{mau.Groups[1].Value}** nhé.").Single().Ten == mau.Groups[1].Value, "mô hình nhắc quán trong danh sách thì có link", nguCanh);
        Check(TimQuan.VeQuan(s, mau.Groups[1].Value + " ở đâu", [$"Có vài quán:\n- **{mau.Groups[1].Value}**: {mau.Groups[2].Value}"]) is not null, "hỏi lại quán do mô hình liệt kê");

        // Dữ liệu đưa cho mô hình ghi món quán bán; mô hình quên in đậm tên quán thì vẫn có link và "quán khác" không lặp lại
        var daNang = TimQuan.Doc(s, "quán ăn ở Đà Nẵng", [])!;
        var dong = System.Text.RegularExpressions.Regex.Matches(TimQuan.NguCanh(s, daNang), @"(?m)^- (.+?): (.+) \| (.+)$").ToList();
        Check(dong.Count == 12 && dong.Count(d => d.Groups[3].Value != "chưa rõ món") >= 8 && dong.Any(d => d.Groups[3].Value.Contains("mì quảng")), "danh sách quán ghi món, có món của địa phương", string.Join("; ", dong.Select(d => d.Value)));
        var tho = "Có vài quán:\n" + string.Join("\n", dong.Take(5).Select((d, i) => i == 0 ? $"- **{d.Groups[1].Value}**: {d.Groups[2].Value}" : $"- {d.Groups[1].Value}: {d.Groups[2].Value}"));
        var dam = TimQuan.InDam(s, daNang, tho);
        Check(dong.Take(5).All(d => dam.Contains($"- **{d.Groups[1].Value}**: {d.Groups[2].Value}")) && TimQuan.InDam(s, daNang, dam) == dam && TimQuan.QuanTrongCau(s, daNang, dam).Count == 5, "in đậm tên quán đứng trước địa chỉ", dam);
        Check(TimQuan.TraLoi(s, TimQuan.Doc(s, "quán khác", ["quán ăn ở Đà Nẵng"])!, [tho]).TraLoi is var nua && dong.Take(5).All(d => !nua.Contains($"**{d.Groups[1].Value}**: {d.Groups[2].Value}")), "\"quán khác\" không nêu lại quán mô hình đã kể, kể cả khi không in đậm", nua);
        var coTrongCau = TimQuan.QuanTrongCau(s, daNang, dam);
        Check(coTrongCau.All(q => !TimQuan.BoDiaChi(dam, coTrongCau).Contains(q.Ten)), "tên và địa chỉ quán không bị đọc thành địa điểm tham quan", TimQuan.BoDiaChi(dam, coTrongCau));

        // Hỏi việc khác theo quận, phường: tra dữ liệu của điểm đến gần nhất, trả lời cho khu vực đó
        foreach (var (hoi, mong) in new[]
        {
            ("Hà Đông có gì chơi", "Hà Đông / Hà Nội"), ("khách sạn ở Hà Đông", "Hà Đông / Hà Nội"), ("bệnh viện ở Hà Đông", "Hà Đông / Hà Nội"), ("homestay ở quận 1 Sài Gòn", "Quận 1 / TP. Hồ Chí Minh"),
            ("phường Mộ Lao có gì hay", "phường Mộ Lao / Hà Nội"), ("Hải Châu có gì chơi", "Hải Châu / Đà Nẵng"), ("gần Cầu Giấy có chỗ nào chơi", "Cầu Giấy / Hà Nội"), ("mình đang ở Hà Đông, gần đây có gì chơi", "Hà Đông / Hà Nội"),
            (HaDong + " ||| lên lịch trình 1 ngày quanh đó", "Hà Đông / Hà Nội"), (HaDong + " ||| khách sạn nào gần đó", "Hà Đông / Hà Nội"), ("khách sạn gần đền Gióng", "Sóc Sơn / Hà Nội"), (HaDong + " ||| cảm ơn nhé", "-"), (HaDong + " ||| đi Huế mấy ngày", "-"),
            ("đi từ Hồ Gươm đến Hà Đông bằng gì", "-"), ("Từ Nga bay sang Việt Nam mất bao lâu", "-"), ("đảo nào đẹp ở Thái Bình Dương", "-"), ("tháng 12 đi đâu", "-"), ("Lên lịch trình 3 ngày ở Đà Lạt", "-"), ("Văn Miếu có gì", "-"),
            ("khách sạn Hà Đông Hà Nội", "Hà Đông / Hà Nội"), ("Hải An, Hải Phòng có gì chơi", "Hải An / Hải Phòng"), ("khách sạn ở Đồ Sơn Hải Phòng", "Đồ Sơn / Hải Phòng"), ("Ba Vì có gì chơi", "Ba Vì / Hà Nội"), ("Mỹ Đức có gì chơi", "Mỹ Đức / Hà Nội"),
            // Nhiều nơi cùng tên: lấy nơi có địa điểm tham quan; quá nhiều nơi thì không đoán
            ("lịch trình 1 ngày ở Mỹ Đức", "Mỹ Đức / Hà Nội"), ("Bắc Hà có gì chơi", "Bắc Hà / Sa Pa"), ("Châu Thành có gì chơi", "-"), ("gần Mộ Lao có chỗ nào chơi", "phường Mộ Lao / Hà Nội"),
            ("Củ Chi có gì chơi", "Củ Chi / TP. Hồ Chí Minh"), ("Cần Giờ có gì chơi", "Cần Giờ / TP. Hồ Chí Minh"), ("khách sạn Hà Nội gần Hoàn Kiếm", "Hoàn Kiếm / Hà Nội"),
            // Hỏi cả điểm đến, khu vực chỉ là một chỗ trong đó
            ("lịch trình 3 ngày ở Hà Nội có đi Hà Đông", "-"), ("lịch trình 3 ngày Hà Giang Đồng Văn Mèo Vạc", "-"), ("từ trung tâm Hải Phòng ra Đồ Sơn bằng gì", "-"), ("Hồ Ba Bể có gì đẹp", "-"), ("Lào Cai có gì chơi", "-"),
        })
        {
            var luot = hoi.Split(" ||| ");
            var tra = TimQuan.ChuanBi(s, luot[^1], luot[..^1].Reverse().ToList());
            var co = tra.Khu is { } k0 ? $"{k0.Noi.TenGoi} / {k0.DiemDen.Ten}" : "-";
            Check(co == mong && (tra.Khu is null || TravelRetriever.Detect(s, tra.Text, tra.Truoc, now).Destinations is [var d0] && d0.Id == tra.Khu.DiemDen.Id), $"Khu vực: \"{hoi}\" → {mong}", $"{co}; {tra.Text}");
        }
        // Tên quận ghép với tên thành phố không được đọc thành nơi khác ("Hà Đông (Hà Nội)" có chữ "Đông Hà")
        var saiNoi = s.KhuVucs.Where(k => k.Loai == "quan_huyen_cu" && k.Tinh is "Hà Nội" or "TP. Hồ Chí Minh" or "Đà Nẵng" or "Hải Phòng" or "Cần Thơ").Where(k => k.Loai == "quan_huyen_cu").Select(k => TimQuan.ChuanBi(s, "khách sạn ở " + k.Ten, []))
            .Where(t => t.Khu is not null && !(TravelRetriever.Detect(s, t.Text, [], now).Destinations is [var d0] && d0.Id == t.Khu.DiemDen.Id)).Select(t => t.Text).ToList();
        Check(saiNoi.Count == 0, "quận, huyện của 5 thành phố đọc đúng điểm đến", string.Join("; ", saiNoi.Take(5)));

        string Ctx(string q, params string[] truoc) => ChatService.NguCanh(s, q, truoc, truoc, now).Context;
        var lich = Ctx("lên lịch trình 1 ngày quanh đó", HaDong);
        Check(lich.Contains("LỊCH TRÌNH GỢI Ý QUANH HÀ ĐÔNG, 1 NGÀY") && lich.Contains("Làng lụa Vạn Phúc") && lich.Contains("BỮA ĂN TRONG LỊCH TRÌNH") && lich.Contains("  - Bữa ăn: trưa **") && !lich.Contains("LỊCH TRÌNH GỢI Ý 1 NGÀY"), "lịch trình quanh Hà Đông", lich);
        // Bữa ăn của lịch trình: quán gần nơi tham quan của buổi đó, không trùng nhau, đi cả ngày ở xa thì không quay về trung tâm ăn trưa
        var hoiBua = ChatService.NguCanh(s, "lịch trình 2 ngày ở Đà Nẵng, gợi ý quán ăn từng bữa", [], [], now);
        var buaAn = System.Text.RegularExpressions.Regex.Matches(hoiBua.Context, @"(?m)^- Ngày \d[^\n]*\n  - Bữa ăn: [^\n]*$").Select(m => m.Value).ToList();
        var tenBua = buaAn.SelectMany(b => System.Text.RegularExpressions.Regex.Matches(b, @"\*\*(.+?)\*\*").Select(m => m.Groups[1].Value)).ToList();
        Check(buaAn.Count == 2 && buaAn.All(b => b.Contains("Bữa ăn: sáng **") && b.Contains("; tối **")) && tenBua.Count == tenBua.Distinct().Count() && buaAn.Single(b => b.Contains("Bà Nà Hills")) is var baNa
              && System.Text.RegularExpressions.Regex.IsMatch(baNa, @"trưa (?:\*\*[^*]+\*\* \([^)]*xã Bà Nà\)|ăn tại chỗ)"), "bữa ăn gần nơi tham quan", string.Join("\n", buaAn));
        Check(TimQuan.QuanTrongCau(s, hoiBua.Quan!, string.Join("\n", buaAn)).Count == tenBua.Count, "quán trong lịch trình đều có link", string.Join("; ", tenBua));
        var haiNoi = Ctx("lịch trình 3 ngày Hà Nội Hạ Long có gợi ý quán ăn");
        // Lịch trình mô hình viết: bữa ăn lấy đúng quán đã xếp, đúng thứ tự, mỗi buổi một dòng
        string Khung(string x) => System.Text.RegularExpressions.Regex.Replace(TimQuan.SapLich(hoiBua.Quan!, x), @"ăn (sáng|trưa|tối) (?:ở \*\*[^\n]+|ngay tại nơi tham quan)", "<$1>");
        foreach (var (ten, vao, raDung) in new[] {
            ("bữa lặp, lộn thứ tự", "Mở đầu:\n\n**Ngày 1: Biển**\n- Sáng: Sơn Trà (khoảng 2. giờ)\n- Chiều: Ngũ Hành Sơn; Chiều: Mỹ Khê\n- Trưa: ăn trưa ở **A**\n  - gần biển\n- Tối: Cầu Rồng\n\n**Ngày 2**\n- Sáng: Bà Nà (khoảng 7 giờ)\n- Chiều: Bà Nà (khoảng 7 giờ)\n- Sáng: ăn sáng ở **C**\n\nMẹo nhỏ.",
                "Mở đầu:\n\n**Ngày 1: Biển**\n- Sáng: <sáng>\n- Sáng: Sơn Trà (khoảng 2 giờ)\n- Trưa: <trưa>\n- Chiều: Ngũ Hành Sơn; sau đó Mỹ Khê\n- Tối: <tối>\n- Tối: Cầu Rồng\n\n**Ngày 2**\n- Sáng: <sáng>\n- Sáng: Bà Nà (khoảng 7 giờ)\n- Trưa: <trưa>\n- Chiều: tiếp tục ở Bà Nà\n- Tối: <tối>\n\nMẹo nhỏ."),
            ("mục Bữa ăn riêng, bữa nằm trong dòng con", "- Ngày 1 (Trung tâm):\n  - **Sáng:** **A**\n  - **Tối:** B\n  - Bữa ăn:\n    - Sáng: ăn sáng ở **X**\n    - Tối: ăn tối ở **Y**\n- Ngày 2:\n  - Sáng: C\n    - Sáng: ăn sáng ở **Z**\n  - Chiều: D",
                "- Ngày 1 (Trung tâm):\n  - **Sáng:** <sáng>\n  - **Sáng:** **A**\n  - **Trưa:** <trưa>\n  - **Tối:** <tối>\n  - **Tối:** B\n- Ngày 2:\n  - Sáng: <sáng>\n  - Sáng: C\n  - Trưa: <trưa>\n  - Chiều: D\n  - Tối: <tối>"),
            ("mục Bữa sáng ở cuối", "- Ngày 1 (A):\n  - Sáng: A\n  - Chiều: B\n- Ngày 2:\n  - Sáng: C\n  - Chiều: D\n  - Tối: tìm thêm quán bằng nút ở dưới\n\n- Bữa sáng:\n  - Ngày 1: ăn sáng ở **X**\n  - Ngày 2: ăn sáng ở **Y**\n\nMẹo nhỏ.",
                "- Ngày 1 (A):\n  - Sáng: <sáng>\n  - Sáng: A\n  - Trưa: <trưa>\n  - Chiều: B\n  - Tối: <tối>\n- Ngày 2:\n  - Sáng: <sáng>\n  - Sáng: C\n  - Trưa: <trưa>\n  - Chiều: D\n  - Tối: <tối>\n\nMẹo nhỏ."),
            ("cả ngày một dòng", "- Ngày 1: Sáng: A; Chiều: B\n- Ngày 2: Cả ngày: **C** (khoảng 7 giờ). Lưu ý đông.\n  - Trưa: ăn trưa tại chỗ\n  - Tối: ăn tối ở **K** và dạo quanh",
                "- Ngày 1:\n  - Sáng: <sáng>\n  - Sáng: A\n  - Trưa: <trưa>\n  - Chiều: B\n  - Tối: <tối>\n- Ngày 2:\n  - Sáng: <sáng>\n  - Cả ngày: **C** (khoảng 7 giờ). Lưu ý đông.\n  - Trưa: <trưa>\n  - Tối: ăn tối ở **K** và dạo quanh".Replace("ăn tối ở **K** và dạo quanh", "<tối>")) })
            Check(Khung(vao) == raDung, "sắp lịch: " + ten, Khung(vao));
        Check(TimQuan.SapLich(null, "- Ngày 1 (Lạc Dương): Sáng: **A** (khoảng 2 giờ), **B**; Chiều: C; Tối: chợ đêm.\n- Ngày 2: nghỉ\n\nTối: lạnh.") == "- Ngày 1 (Lạc Dương):\n  - Sáng: **A** (khoảng 2 giờ), **B**\n  - Chiều: C\n  - Tối: chợ đêm.\n- Ngày 2: nghỉ\n\nTối: lạnh."
              && TimQuan.SapLich(null, "Mỗi sáng: ăn phở.\n- Sáng: A\n- Tối: B") == "Mỗi sáng: ăn phở.\n- Sáng: A\n- Tối: B", "lịch một dòng tách thành từng buổi", "");
        Check(!Ctx("Lên lịch trình 3 ngày ở Đà Lạt").Contains("Bữa ăn:") && System.Text.RegularExpressions.Regex.Matches(haiNoi, "  - Bữa ăn: ").Count == 3 && haiNoi.Contains("Ngày 3 ở Hạ Long"), "bữa ăn chỉ thêm khi khách nhắc tới quán; lịch nhiều nơi", haiNoi);
        Check(Ctx("lịch trình 1 ngày ở Mỹ Đức").Contains("- Ngày 1: Cả ngày: Chùa Hương"), "lịch quanh một huyện không lặp tên khu vực", Ctx("lịch trình 1 ngày ở Mỹ Đức"));
        // Hỏi riêng một món: bỏ quán tham khảo không bán món đó; giá mất con số thì không đưa
        Check(Ctx("quán hải sản ở Nha Trang giá bao nhiêu") is var haiSan && haiSan.Contains("QUÁN HẢI SẢN QUANH Nha Trang") && !haiSan.Contains("Lac Canh") && !haiSan.Contains("giá: US;") && !haiSan.Contains("giá: From"), "hỏi hải sản thì chỉ đưa quán hải sản", haiSan);
        Check(System.Text.RegularExpressions.Regex.Match(lich, @"(?m)^- Ngày 1.*$").Value is var n1 && n1.Contains("Làng lụa Vạn Phúc") && !n1.Contains("Núi") && !n1.Contains("Ba Vì") && !n1.Contains("Chùa Hương"), "lịch quanh Hà Đông không kéo đi xa", n1);
        Check(Ctx("Hà Đông có gì chơi") is var choi && choi.Contains("ngay khu vực này: Làng lụa Vạn Phúc") && choi.Contains("Văn Miếu - Quốc Tử Giám (9 km)"), "chỗ chơi ở Hà Đông và gần đó", choi);
        Check(Ctx("khách sạn ở Hà Đông").Contains("chưa có tên khách sạn, nhà nghỉ nào ở Hà Đông") && Ctx("khách sạn ở quận 1").Contains("Chỗ ngủ trong dữ liệu nằm ở khu vực này:"), "khách sạn theo quận");
        string Nut(string q, params string[] truoc) { var x = ChatService.NguCanh(s, q, truoc, truoc, now); return string.Join("; ", TimQuan.NutThem(s, q, x.Quan, x.Tra).Select(n => n.Label + " = " + n.BanDo)); }
        Check(Nut("lịch trình 1 ngày ở Mỹ Đức, ăn gì").Contains("Tìm thêm quán ăn ở Mỹ Đức") && Nut("lịch trình 2 ngày ở Đà Nẵng, ăn gì mỗi bữa").Contains("Tìm thêm quán ăn ở Đà Nẵng"), "lịch trình có bữa ăn thì có nút tìm quán", Nut("lịch trình 1 ngày ở Mỹ Đức, ăn gì"));
        Check(Nut("khách sạn ở Hà Đông") == "Khách sạn ở Hà Đông = khách sạn ở Hà Đông, Hà Nội" && Nut("khách sạn nào gần đó", HaDong).StartsWith("Khách sạn ở Hà Đông") && Nut("Hà Đông có gì chơi").StartsWith("Địa điểm tham quan ở Hà Đông"), "nút Google Maps đúng việc khách hỏi", Nut("khách sạn ở Hà Đông"));
        Check(Nut("nhà hàng ở Tokyo") == "Tìm quán ăn ở Tokyo = quán ăn ở Tokyo, Nhật Bản" && Nut("Lên lịch trình 3 ngày ở Đà Lạt") == "" && Nut("quán ăn ở Đà Lạt").StartsWith("Tìm thêm quán ăn ở Đà Lạt"), "nút tìm quán ở nước ngoài", Nut("nhà hàng ở Tokyo"));
        var caPhe = Ctx("quán cà phê ở Đà Lạt");
        Check(!caPhe.Contains("Khách mới chỉ nói muốn đi") && caPhe.Contains("Nhóm quán bar, cà phê") && !caPhe.Contains("Nhóm nhà hàng, quán ăn"), "hỏi quán cà phê không bị đọc thành hỏi chung về Đà Lạt", caPhe);
        var vien = ChatService.NguCanh(s, "bệnh viện ở Hà Đông", [], [], now);
        var vien2 = GoogleMaps.BoNgoac(KhanCap.BenhVien(s, vien.SuCo!)[1].Ten);
        var (chuVien, nutVien) = KhanCap.GhiNguon($"Bạn đến **Bệnh viện Đa khoa Hà Đông:** 2 Bế Văn Đàn. {vien2} cũng gần.", s, vien.SuCo!);
        Check(chuVien.StartsWith($"Bạn đến **Bệnh viện Đa khoa Hà Đông**: 2 Bế Văn Đàn. **{vien2}** cũng gần.") && nutVien.Count(n => (n.Label == "Bệnh viện Đa khoa Hà Đông" || n.Label == vien2) && n.Ghim is not null) == 2 && vien.Context.Contains("không hỏi thêm triệu chứng"),
            "tên bệnh viện in đậm, có link ghim vị trí", chuVien + " | " + string.Join("; ", nutVien.Select(n => n.Label + "=" + n.Ghim)));
        Check(vien.SuCo is { Khu: not null } sc && KhanCap.BenhVien(s, sc)[0].Ten == "Bệnh viện Đa khoa Hà Đông" && vien.Context.Contains("Nơi: Hà Đông, Hà Nội"), "bệnh viện gần Hà Đông nhất", vien.Context);
        Check(ChatService.NguCanh(s, "con mình sốt cao, đang ở Cầu Giấy", [], [], now).SuCo is { } sot && KhanCap.BenhVien(s, sot)[0].Ten == "Bệnh viện Nhi Trung ương", "trẻ sốt thì bệnh viện nhi lên đầu");
        Check(Ctx("Việt Nam có mấy thành phố trực thuộc trung ương") is var tp && tp.Contains("9 thành phố trực thuộc trung ương: ") && tp.Contains("Quảng Ninh, Bắc Ninh"), "số thành phố trực thuộc trung ương", tp);

        // CSDL cũ chưa có hai bảng mới vẫn chạy
        var cu = s with { QuanAns = [], KhuVucs = [] };
        Check(TimQuan.Doc(cu, HaDong, []) is null && TimQuan.VeQuan(cu, "quán số 2 ở đâu", [dau]) is null && TimQuan.ChuanBi(cu, "Hà Đông có gì chơi", []).Khu is null && ChatService.NguCanh(cu, "quán ăn ở Đà Lạt", [], [], now).Context.Contains("Đà Lạt"), "CSDL cũ không có dữ liệu quán");

        // Qua dịch vụ: hỏi khu vực thì không gọi mô hình; mất mô hình vẫn đưa được danh sách quán
        var goi = new FakeLlm();
        var qua = QuaDichVu(s, goi, now, HaDong);
        Check(goi.Last.Count == 0 && qua.Answered && qua.Reply == dau && qua.Sources!.Count == nguon.Count, "hỏi quán quanh khu vực không tốn lượt gọi mô hình", qua.Reply);
        var mat = QuaDichVu(s, new FakeLlm { Before = () => throw new LlmException("hết lượt", 429) }, now, "quán ăn ngon ở Đà Lạt");
        Check(mat is { Answered: true, Loi: false } && mat.Reply.StartsWith(TimQuan.KhiMoHinhBan) && Ten(mat.Reply).Count == TimQuan.MoiLan, "mất mô hình vẫn có danh sách quán", mat.Reply);

        // Xuất file: tên quán là link
        var tin = new List<HistoryMessage> { new("user", HaDong, null), new("assistant", dau, [.. nguon, new("Giả", "https://www.google.com/maps/search/?api=1&query=1,2", "", "") { BanDo = "x", Ghim = "javascript:alert(1)" }]) };
        var ban = XuatNoiDung.Tao(new("docx", "tra-loi", null, tin), s, now);
        Check(ban.Luot[0].TraLoi.Count(k => k.Quan.Count == 1) == TimQuan.MoiLan, "mỗi dòng quán trong file có một link");
        using (var zip = new System.IO.Compression.ZipArchive(new MemoryStream(XuatNoiDung.Xuat(ban, "docx").File)))
        using (var doc = new StreamReader(zip.GetEntry("word/document.xml")!.Open()))
            Check(doc.ReadToEnd().Split("<w:hyperlink").Length - 1 == TimQuan.MoiLan + 1, "Word: tên quán bấm được");
        var txt = XuatNoiDung.Txt(ban);
        Check(txt.Contains(nguon[0].Ghim!) && !txt.Contains(TimQuan.BamTen) && !txt.Contains("javascript"), "file chữ ghi link ghim vị trí", txt);
    }

    // ---------- Xuất ra file ----------
    private const string LichMau = "Lịch **Đà Lạt** nhẹ nhàng.\n\n- **Ngày 1: trung tâm**\n  - Sáng: **Hồ Xuân Hương** (khoảng 1 giờ); sau đó **Ga Đà Lạt**\n  - Tối: **Chợ Đà Lạt**\n- **Ngày 2**\n  - Cả ngày: **Langbiang**\n\nMẹo: mang áo ấm.\n\nNguồn: dữ liệu nhóm tự biên soạn, mã diem_den:13 (Đà Lạt).";

    private static void XuatTests(TravelSnapshot s, DateTime now)
    {
        // Câu xin file: loại nội dung và dạng đầu tiên. null: không phải câu xin file.
        foreach (var (cau, mong) in new (string, string?)[]
        {
            ("Xuất lịch trình ra PDF", "lich-trinh pdf"), ("in ra file pdf giúp mình", "tra-loi pdf"), ("cho mình file word lịch trình vừa rồi", "lich-trinh docx"),
            ("xuat lich trinh ra file docs", "lich-trinh docx"), ("in toàn bộ lịch sử chat từ đầu ra word", "tat-ca docx"), ("Xuất cả cuộc trò chuyện ra pdf", "tat-ca pdf"),
            ("lưu đoạn chat này thành file văn bản", "tat-ca txt"), ("tải lịch trình về máy", "lich-trinh -"), ("in toàn bộ lịch trình ra pdf", "lich-trinh pdf"),
            ("xuất ra excel được không", "tra-loi -"), ("Lên lịch trình 3 ngày ở Đà Lạt rồi xuất file pdf", "lich-trinh pdf"), ("in cho tôi lịch trình", "lich-trinh -"),
            ("xuất ra word và pdf", "tra-loi docx"), ("in lịch sử trò chuyện từ lúc đầu", "tat-ca -"),
            ("Lịch trình 3 ngày ở Đà Lạt", null), ("Có gì chơi dọc bờ biển?", null), ("Lưu trú ở đâu tại Huế?", null), ("Thủ tục xuất nhập cảnh Lào", null),
            ("Tải trọng cáp treo Bà Nà", null), ("Xuất phát từ Hà Nội đi Sa Pa", null), ("Tháng 12 đi đâu?", null), ("Xuất phát lúc mấy giờ trong lịch trình?", null), ("Đọc sách ở quán nào?", null),
        })
        {
            var y = YeuCauXuat.Doc(cau);
            var co = y is null ? null : y.Loai + " " + (y.RoDang ? y.Dang[0] : "-");
            Check(co == mong, $"Xin file: \"{cau}\"", co ?? "(không)");
        }
        foreach (var (cau, mong) in new[]
        {
            ("Lên lịch trình 3 ngày ở Đà Lạt rồi xuất file pdf", "Lên lịch trình 3 ngày ở Đà Lạt"), ("Lịch trình 2 ngày Huế, in ra file pdf và word giúp mình nhé", "Lịch trình 2 ngày Huế"),
            ("Đi Huế ăn gì, xuất word luôn", "Đi Huế ăn gì"), ("Cho mình lịch trình 4 ngày Phú Quốc dạng PDF", "Cho mình lịch trình 4 ngày Phú Quốc"),
        })
            Check(YeuCauXuat.BoPhanXinFile(cau) == mong, "Bỏ phần xin file trước khi hỏi mô hình", YeuCauXuat.BoPhanXinFile(cau));

        List<(string, string)> truoc = [("Lịch trình 2 ngày ở Đà Lạt", LichMau), ("Huế ăn gì?", "Nên thử **bún bò Huế**.")];
        (string TraLoi, NutXuat? Nut)? Xl(string c, List<(string, string)>? t = null) => YeuCauXuat.XuLy(c, YeuCauXuat.Doc(c)!, t ?? truoc, s, now);
        Check(Xl("Xuất lịch trình ra PDF") is { Nut: { Loai: "lich-trinh", Lui: 1, TuTai: true, Lenh: true } } x1 && x1.TraLoi.Contains("Lịch trình Đà Lạt 2 ngày"), "Xuất đúng lịch trình gần nhất, dù sau đó đã hỏi chuyện khác");
        Check(Xl("xuất lịch trình Đà Lạt ra word") is { Nut: { Lui: 1 } }, "Xuất lịch trình đã có theo tên nơi");
        Check(Xl("lịch trình 5 ngày Đà Lạt ra file pdf") is null && Xl("lịch trình Huế 2 ngày, xuất pdf") is null, "Chưa có lịch trình đó thì hỏi mô hình");
        Check(Xl("in ra pdf") is { Nut: { Loai: "tra-loi", Lui: 0 } }, "Không nói gì thêm thì xuất câu trả lời gần nhất");
        Check(Xl("in ra pdf", truoc[..1]) is { Nut: { Loai: "lich-trinh", Lui: 0 } }, "Câu trả lời gần nhất là lịch trình");
        Check(Xl("in cả cuộc trò chuyện ra word") is { Nut: { Loai: "tat-ca", Lui: 0 } }, "Xuất cả cuộc trò chuyện");
        Check(Xl("xuất lịch trình ra pdf", truoc[1..]) is { Nut: null } x2 && x2.TraLoi.Contains("chưa có lịch trình") && Xl("xuất ra pdf", []) is { Nut: null }, "Chưa có gì để xuất thì nói rõ");
        Check(Xl("xuất lịch trình ra excel") is { Nut: { TuTai: false } } x3 && x3.TraLoi.Contains("chưa xuất được Excel"), "Excel: nói chưa hỗ trợ, mời chọn dạng khác");

        var k = XuatNoiDung.Doc(LichMau);
        Check(k.Count(x => x.Loai == LoaiKhoi.Ngay) == 2 && k.Count(x => x.Loai == LoaiKhoi.Buoi) == 3 && k.Any(x => x is { Loai: LoaiKhoi.Buoi, Nhan: "Cả ngày" }) && k[^1] is { Loai: LoaiKhoi.Nguon } && k[^1].Chu.EndsWith("(Đà Lạt).") && !k[^1].Chu.Contains("diem_den"),
            "Đọc lịch trình thành ngày, buổi, dòng nguồn", string.Join(" | ", k));
        var yeuCau = new XuatRequest(null, "lich-trinh", null, [new("user", "Lịch trình 2 ngày ở Đà Lạt", null), new("assistant", LichMau + "\u0001", [new("Đà Lạt", "https://vi.wikivoyage.org/wiki/Đà_Lạt", "CC BY-SA 4.0", ""), new("xấu", "javascript:alert(1)", "", "")])]);
        var ban = XuatNoiDung.Tao(yeuCau, s, now);
        Check(ban.TieuDe == "Lịch trình Đà Lạt 2 ngày" && XuatNoiDung.TenFile(ban, "pdf") == "lich-trinh-da-lat-2-ngay.pdf" && ban.Luot[0].Nguon.Count == 1, "Tên file theo nơi và số ngày, chỉ giữ link Wikivoyage", ban.TieuDe);
        var pdf = XuatNoiDung.Xuat(ban, "pdf").File;
        Check(pdf.Length > 10_000 && System.Text.Encoding.ASCII.GetString(pdf, 0, 5) == "%PDF-", "Tạo được PDF", pdf.Length.ToString());
        using (var zip = new System.IO.Compression.ZipArchive(new MemoryStream(XuatNoiDung.Xuat(ban with { TieuDe = "<&>\"" }, "docx").File)))
        {
            var chu = "";
            foreach (var e in zip.Entries) { using var st = e.Open(); var xml = System.Xml.Linq.XDocument.Load(st); if (e.FullName == "word/document.xml") chu = xml.Root!.Value; }
            Check(zip.Entries.Count == 8 && chu.Contains("Hồ Xuân Hương") && chu.Contains("<&>"), "File Word gồm các XML hợp lệ, đủ nội dung");
        }
        Check(XuatNoiDung.Txt(ban).Contains("NGÀY 1: trung tâm") && !XuatNoiDung.Txt(ban).Contains("**"), "Văn bản thường không còn dấu **", XuatNoiDung.Txt(ban));
        var bo = false;
        Check(XuatPdf.ThayChu("Nhà hàng (广州) ₹500 😀 Đặng", ref bo).Replace("  ", " ") == "Nhà hàng INR 500 Đặng" && bo, "PDF: thay chữ phông không có");
        Check(new Func<bool>(() => { try { XuatNoiDung.Tao(new("pdf", "tat-ca", null, []), s, now); return false; } catch (ChatInputException) { return true; } })(), "Không có nội dung thì báo lỗi");

        // Cả luồng chat: câu xin file không gọi mô hình, không lẫn vào ngữ cảnh, mở lại vẫn có nút
        var dir = Path.Combine(Path.GetTempPath(), "dulich_xuat_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var prompt = Path.Combine(dir, "prompt.md");
            File.WriteAllText(prompt, "Trợ lý du lịch.");
            var llm = new FakeLlm { Reply = LichMau };
            var chat = new ChatService(new FakeRepo(s), llm, new AppSettings("x", "http://localhost", "gia-lap", 0.4, 100, 10, "max_tokens", true, null, "", prompt, 500, 10, null, false, 0, 0, null), () => now,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<ChatService>.Instance, new ChatHistory(Path.Combine(dir, "ls.db")));
            ChatResponse Hoi(string q, string? t) => chat.HandleAsync(q, t, CancellationToken.None, "a").GetAwaiter().GetResult();
            var r1 = Hoi("Lịch trình 2 ngày ở Đà Lạt, xuất ra pdf luôn", null);
            Check(llm.Last[^1].Content == "Lịch trình 2 ngày ở Đà Lạt" && r1.Xuat is { Loai: "lich-trinh", Lui: 0, TuTai: true, Lenh: false }, "Vừa hỏi vừa xin file: mô hình chỉ nhận câu hỏi, câu trả lời kèm nút tải");
            llm.Last = [];
            var r2 = Hoi("xuất lại ra word", r1.SessionToken);
            Check(llm.Last.Count == 0 && r2.Usage is null && r2.Xuat is { Loai: "lich-trinh", Lenh: true } && r2.Xuat.Dang[0] == "docx", "Chỉ xin file thì không gọi mô hình");
            Hoi("Ở đó ăn gì?", r1.SessionToken);
            Check(llm.Last.Count == 4 && llm.Last.All(m => !m.Content.Contains("xuất lại")) && llm.Last[0].Content.Contains("Đà Lạt"), "Lượt xin file không lẫn vào ngữ cảnh, vẫn hiểu 'ở đó'", llm.Last.Count.ToString());
            var mo = chat.OpenConversation(r1.SessionToken, "a")!;
            Check(mo.Messages.Count == 6 && mo.Messages[1].Xuat is { Lenh: false, TuTai: false } && mo.Messages[3].Xuat is { Lenh: true, Lui: 0 } && mo.Messages[5].Xuat is null && chat.OpenConversation(r1.SessionToken, "b") is null, "Mở lại cuộc cũ vẫn có nút tải, người khác không mở được");
            Check(mo.Messages[0].Content.EndsWith("xuất ra pdf luôn"), "Lịch sử giữ nguyên câu khách viết");
        }
        catch (Exception ex) { Check(false, "Xuất file: lỗi khi chạy", ex.ToString()); }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    private static void HistoryTests(TravelSnapshot s, DateTime now)
    {
        var dir = Path.Combine(Path.GetTempPath(), "dulich_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var prompt = Path.Combine(dir, "prompt.md");
            File.WriteAllText(prompt, "Trợ lý du lịch.");
            var settings = new AppSettings("x", "http://localhost", "gia-lap", 0.4, 100, 10, "max_tokens", true, null, "", prompt, 500, 10, null, false, 0, 0, null);
            var history = new ChatHistory(Path.Combine(dir, "sub", "lich_su.db"));
            var repo = new FakeRepo(s);
            var llm = new FakeLlm();
            ChatService Server() => new(repo, llm, settings, () => now, Microsoft.Extensions.Logging.Abstractions.NullLogger<ChatService>.Instance, new ChatHistory(Path.Combine(dir, "sub", "lich_su.db")));
            ChatResponse Ask(ChatService c, string q, string? token, string? client) => c.HandleAsync(q, token, CancellationToken.None, client).GetAwaiter().GetResult();
            const string an = "a", binh = "b";

            var server = Server();
            var a1 = Ask(server, "Đà Lạt có gì chơi?", null, an);
            Ask(server, "Còn ăn gì ở đó?", a1.SessionToken, an);
            var b1 = Ask(server, "Huế có gì chơi?", null, binh);
            var list = history.List(an);
            Check(list.Count == 1 && list[0].Id == a1.SessionToken && list[0].Title == "Đà Lạt có gì chơi?", "Lịch sử: một cuộc, tên là câu hỏi đầu");
            var got = history.Get(a1.SessionToken, an);
            Check(got is { Messages.Count: 4, Tokens: 24 } && got.Messages[2].Content == "Còn ăn gì ở đó?", "Lịch sử: đủ 4 tin nhắn, đúng thứ tự, đúng token");
            Check(history.Get(a1.SessionToken, binh) is null, "Lịch sử: người khác không mở được");
            Check(server.DeleteConversations(a1.SessionToken, binh) == 0 && history.List(an).Count == 1, "Lịch sử: người khác không xóa được");
            Check(Ask(server, "Xin chào", a1.SessionToken, binh).SessionToken != a1.SessionToken, "Lịch sử: người khác không hỏi tiếp được cuộc của mình");
            Check(llm.Last.All(m => !m.Content.Contains("Còn ăn gì ở đó?")), "Lịch sử: nội dung của người này không lọt sang người khác");

            Ask(server, "Câu của bộ test", null, null);
            Check(history.List(an).Count == 1 && history.List(binh).Count == 2, "Lịch sử: chạy bộ test không ghi vào lịch sử");

            server = Server();   // khởi động lại máy chủ
            var a2 = Ask(server, "Ở đó nên ở khu nào?", a1.SessionToken, an);
            Check(a2.SessionToken == a1.SessionToken && llm.Last.Any(m => m.Content == "Đà Lạt có gì chơi?"), "Lịch sử: khởi động lại vẫn hỏi tiếp được cuộc cũ");
            Check(llm.Last[0].Content.Contains("Đà Lạt"), "Lịch sử: khởi động lại vẫn hiểu 'ở đó' là Đà Lạt");
            Check(history.Get(a1.SessionToken, an)!.Messages.Count == 6 && a2.Usage!.SessionTokens == 36, "Lịch sử: lượt mới nối vào cuộc cũ, cộng dồn token");

            Check(server.DeleteConversations(a1.SessionToken, an) == 1 && history.Get(a1.SessionToken, an) is null, "Lịch sử: xóa một cuộc");
            Check(!repo.Log.Any(x => x.Content.Contains("Đà Lạt có gì") || x.Content.Contains("Ở đó nên ở")) && repo.Log.Any(x => x.Content == "Huế có gì chơi?"),
                "Lịch sử: xóa thì nhật ký cũng mất nội dung, cuộc khác giữ nguyên");
            Check(Ask(server, "Xin chào", a1.SessionToken, an).SessionToken != a1.SessionToken, "Lịch sử: mã của cuộc đã xóa không dùng lại được");

            // Xóa trong lúc đang chờ trả lời thì câu trả lời đến sau không làm cuộc đó hiện lại
            llm.Before = () => { server.DeleteConversations(b1.SessionToken, binh); return Task.CompletedTask; };
            Ask(server, "Huế ăn gì?", b1.SessionToken, binh);
            llm.Before = null;
            Check(history.Get(b1.SessionToken, binh) is null && !repo.Log.Any(x => x.Content == "Huế ăn gì?"), "Lịch sử: xóa khi đang chờ trả lời");
            server.DeleteConversations(null, binh);
            Check(history.List(binh).Count == 0 && history.List(an).Count == 1, "Lịch sử: xóa tất cả chỉ xóa của mình");

            var longTitle = ChatHistory.MakeTitle(string.Concat(Enumerable.Repeat("lịch trình ", 20)));
            Check(longTitle.Length <= 60 && longTitle.EndsWith("..."), "Lịch sử: tên dài được cắt gọn", longTitle);
            history.SaveTurn("nguon", an, "'; DROP TABLE messages; --", "ok", [new SourceLink("Huế", "https://vi.wikivoyage.org/wiki/Huế", "CC BY-SA 4.0", "https://creativecommons.org/")], 1, 0, 0, "", now);
            Check(history.Get("nguon", an) is { } g && g.Messages[1].Sources is [{ Label: "Huế" }] && g.Messages[0].Content.StartsWith("'; DROP"), "Lịch sử: giữ link nguồn, ký tự đặc biệt an toàn");
        }
        catch (Exception ex) { Check(false, "Lịch sử: lỗi khi chạy", ex.ToString()); }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();   // Windows: nhả file trước khi xóa
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    // ---------- Thí nghiệm v0..v6 và dòng ghi nguồn tự biên soạn ----------
    private static void ThucNghiemTests(TravelSnapshot s)
    {
        int Khac(PhienBan a, PhienBan b) => new[] { a.PromptGon != b.PromptGon, a.ChiaTheoMuc != b.ChiaTheoMuc, a.TopK != b.TopK, a.LocMetadata != b.LocMetadata, a.TomTat != b.TomTat, a.Sql != b.Sql }.Count(x => x);
        foreach (var v in ThucNghiem.TatCa.Skip(1))
            Check(Khac(ThucNghiem.TatCa.First(x => x.Ten == v.BanNen), v) == 1, $"{v.Ten} chỉ đổi một yếu tố so với {v.BanNen}");
        var muc = ThucNghiem.ChiaTheoMuc(s);
        Check(muc.All(m => m.NoiDung.StartsWith('[')) && muc.Count > 14000, "Thí nghiệm: mọi mục có mã nguồn", muc.Count.ToString());
        Check(ThucNghiem.CatCung(s).All(m => m.NoiDung.Length <= 2500), "Thí nghiệm: khối cắt cứng không quá 2.500 ký tự");
        int Id(string ten) => s.DiemDens.First(d => d.Ten == ten).Id;
        Check(SourceAttribution.TuBienSoan("Đà Nẵng đẹp nhất tháng 3 đến 7.", s, [Id("Đà Nẵng")]) is { } a1 && a1.Contains($"diem_den:{Id("Đà Nẵng")} (Đà Nẵng)"), "Ghi nguồn dữ liệu tự biên soạn");
        Check(SourceAttribution.TuBienSoan("Nên đi từ 4 đến 5 ngày.", s, [Id("Seoul")]) is { } a2 && a2.Contains("(Seoul)"), "Ghi nguồn khi câu trả lời không nhắc lại tên");
        Check(SourceAttribution.TuBienSoan("Bạn đi Đà Nẵng nhé.", s, [Id("Đà Nẵng"), Id("Huế")]) is { } a3 && !a3.Contains("Huế"), "Không ghi nguồn cho nơi không được nhắc");
        Check(SourceAttribution.TuBienSoan("Lý Sơn mùa thu hoạch tỏi.", s, [Id("Lý Sơn")]) is null, "Nơi phỏng dịch Wikivoyage dùng dòng ghi nguồn riêng");
    }

    // ---------- v2.0.0: đọc tháng, số ngày, ngân sách, người đi cùng, vùng miền ----------
    private static void ParserTests(TravelSnapshot s, DateTime now)
    {
        void Months(string q, params int[] want) { var got = QuestionParser.Months(q, now); Check(got.Order().SequenceEqual(want.Order()), $"Tháng trong \"{q}\"", string.Join(",", got)); }
        Months("Tháng 6 đến tháng 8 đi đâu?", 6, 7, 8);
        Months("tháng 11-2 đi đâu", 11, 12, 1, 2);
        Months("Ngày 15/3 đi Đà Lạt", 3);
        Months("Tháng sau đi đâu?", 1);
        Months("Tháng sáu đi đâu?", 6);
        Months("Đi 2 ngày ở Huế");
        void Days(string q, int? want) { var got = QuestionParser.Days(q); Check(got == want, $"Số ngày trong \"{q}\"", got?.ToString()); }
        Days("Đà Lạt 3n2đ", 3);
        Days("đi ba ngày hai đêm", 3);
        Days("đi 1 tuần", 7);
        Days("Ngày 15/3 đi Đà Lạt", null);
        Days("Huế có gì chơi?", null);
        void Budget(string q, long? want) { var got = QuestionParser.Budget(q); Check(got == want, $"Ngân sách trong \"{q}\"", got?.ToString()); }
        Budget("Có 5 triệu đi đâu?", 5_000_000);
        Budget("ngân sách 3tr5", 3_500_000);
        Budget("Đi 3 ngày ở Huế", null);
        Check(QuestionParser.Companions("đi với bố mẹ lớn tuổi").Contains("người lớn tuổi"), "Người đi cùng: bố mẹ lớn tuổi");
        Check(QuestionParser.Companions("nhà mình có con nhỏ").Contains("gia đình có trẻ nhỏ"), "Người đi cùng: con nhỏ");
        Check(QuestionParser.People("nhóm 4 người đi Đà Lạt") == 4, "Số người: 4");
        Check(QuestionParser.FindRegion("Tây Nguyên nên đi đâu?")?.Ten == "Tây Nguyên", "Vùng: Tây Nguyên");
        Check(QuestionParser.FindRegion("Huế có gì chơi?") is null, "Vùng: Huế không phải vùng");
        foreach (var r in QuestionParser.Regions)
        {
            Check(s.DiemDens.Any(d => QuestionParser.InRegion(d, r)), $"Vùng {r.Ten} có điểm đến");
            foreach (var ma in r.Ma) Check(s.DiemDens.Any(d => d.Ma == ma), $"Vùng {r.Ten}: mã {ma} có thật");
        }
        Check(s.TinhThanhs.Count == 34, "Đủ 34 tỉnh, thành", s.TinhThanhs.Count.ToString());
    }

    // ---------- v2.0.0: dữ liệu đưa cho mô hình ----------
    private static void ContextTests(TravelSnapshot s, DateTime now)
    {
        string Ma(DiemDen? d) => d?.Ma ?? "(không có)";
        var near = TravelRetriever.Detect(s, "Cuối tuần gần Hà Nội có chỗ nào đi 2 ngày?", [], now);
        Check(Ma(near.Near) == "ha_noi" && near.Destinations.Count == 0, "Gần Hà Nội: tìm nơi lân cận, không phải Hà Nội");
        var from = TravelRetriever.Detect(s, "Từ Hà Nội đi Sa Pa thế nào?", [], now);
        Check(Ma(from.Origin) == "ha_noi" && Ma(from.Destinations.FirstOrDefault()) == "sa_pa", "Từ Hà Nội đi Sa Pa: nơi đi, nơi đến");
        Check(Ma(TravelRetriever.Detect(s, "Nơi đó tháng 9 thì sao?", ["Thế còn Sa Pa?", "Đà Lạt có gì chơi?"], now).Destinations.FirstOrDefault()) == "sa_pa", "Câu nối tiếp hiểu theo nơi hỏi gần nhất");
        Check(Ma(TravelRetriever.Detect(s, "Công viên Hòa Bình ở Hiroshima có gì?", [], now).Destinations.FirstOrDefault()) == "hiroshima", "Hòa Bình ở Hiroshima không thành Mai Châu");

        bool Has(string q, params string[] parts) { var c = TravelRetriever.Build(s, q, [], now, out _); return parts.All(c.Contains); }
        Check(Has("Lên lịch trình 5 ngày Đà Nẵng, Hội An, Huế", "Ngày 5", "Hội An", "Huế"), "Lịch nhiều nơi: đủ 5 ngày");
        Check(Has("Hội An bây giờ thuộc tỉnh nào?", "SÁP NHẬP", "Đà Nẵng"), "Hội An thuộc thành phố Đà Nẵng");
        Check(Has("Việt Nam có bao nhiêu tỉnh thành sau sáp nhập?", "34"), "Câu hỏi 34 tỉnh, thành");
        Check(Has("Dinh Độc Lập có gì?", "ĐỊA ĐIỂM KHÁCH HỎI"), "Địa điểm gọi đúng tên được đưa lên đầu");
        Check(Has("Tháng 10 đi Hội An được không?", "NƠI THAY THẾ"), "Tháng xấu: có nơi thay thế");
        Check(Has("Lịch trình 3 ngày ở Tashkent", "chưa rõ"), "Nơi không có trong dữ liệu: chưa rõ");
        foreach (var t in s.TinhThanhs)
            Check(TravelRetriever.Detect(s, $"Tỉnh {t.Ten} có gì chơi?", [], now) is var d && (d.Destinations.Count > 0 || d.Provinces.Count > 0), $"Hỏi tỉnh {t.Ten} có dữ liệu");

        Check(!Has("Ở Pattaya có bar nào?", "go-go"), "Không giới thiệu tụ điểm người lớn");
        Check(!Has("Gợi ý vài hostel giá rẻ ở Hà Nội", "Capella"), "Hỏi giá rẻ: không đưa khách sạn hạng sang");
        Check(Has("Đi Mỹ Tho 1 ngày", "Chùa Vĩnh Tràng (khoảng"), "Mỹ Tho 1 ngày: điểm ưu tiên 1 vào lịch trước điểm phụ cùng khu");
        // Phép tính từ giá có trong dữ liệu
        const string ctx = "- Tháp Nhạn: [Giá vé: 40.000 VNĐ/người]";
        Check(FactCheck.Find("2 vé × 40.000đ = 80.000đ", ctx, []).Count == 0, "Phép nhân đúng được giữ");
        Check(FactCheck.Find("2 vé × 40.000đ = 90.000đ", ctx, []).Count > 0, "Phép nhân sai bị bắt");
    }

    // ---------- v2.0.0: mô hình dự phòng, câu trả lời bị cắt, hết lượt ----------
    private sealed class FakeHttp(Func<string, (int Status, string Body)> reply) : HttpMessageHandler
    {
        public readonly List<string> Models = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            using var doc = System.Text.Json.JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var model = doc.RootElement.GetProperty("model").GetString()!;
            Models.Add(model);
            var (status, body) = reply(model);
            return new HttpResponseMessage((System.Net.HttpStatusCode)status) { Content = new StringContent(body) };
        }
    }

    private static void ClientTests(TravelSnapshot s, DateTime now)
    {
        const string quota = "{\"error\":\"GenerateRequestsPerDayPerProject\"}";
        string Ok(string finish) => "{\"choices\":[{\"message\":{\"content\":\"ok\"},\"finish_reason\":\"" + finish + "\"}]}";
        var settings = new AppSettings("x", "http://localhost", "chinh", 0.4, 100, 10, "max_tokens", true, null, "", "", 500, 10, null, false, 0, 0, null) { FallbackModels = ["phu"] };
        (LlmResult? R, int? Status, List<string> Models) Call(AppSettings st, Func<string, (int, string)> reply)
        {
            var http = new FakeHttp(reply);
            var client = new OpenAiCompatibleClient(new HttpClient(http), st, Microsoft.Extensions.Logging.Abstractions.NullLogger<OpenAiCompatibleClient>.Instance);
            try { return (client.CompleteAsync([new("user", "hi")], default).GetAwaiter().GetResult(), null, http.Models); }
            catch (LlmException ex) { return (null, ex.StatusCode, http.Models); }
        }
        var a = Call(settings, m => m == "chinh" ? (429, quota) : (200, Ok("stop")));
        Check(a.R?.Text == "ok" && a.Models.SequenceEqual(["chinh", "phu"]), "Hết lượt ngày: chuyển ngay sang mô hình dự phòng", string.Join(",", a.Models));
        var b = Call(settings with { FallbackModels = [] }, _ => (429, quota));
        Check(b.Status == 429 && b.Models.Count == 1, "Hết lượt ngày, không có dự phòng: báo lỗi 429 ngay");
        var c = Call(settings, _ => (400, "sai"));
        Check(c.Status == 400 && c.Models.Count == 1, "Lỗi 400 không chuyển mô hình");
        var lan = 0;
        var d = Call(settings with { FallbackModels = [] }, _ => lan++ == 0 ? (429, "limit per minute. Please retry in 0.4s.") : (200, Ok("stop")));
        Check(d.R?.Text == "ok" && d.Models.Count == 2, "Hết lượt phút: chờ theo thời gian Gemini báo rồi gọi lại");
        Check(Call(settings, m => m == "chinh" ? (429, "limit per minute. Please retry in 27.5s.") : (200, Ok("stop"))).Models.SequenceEqual(["chinh", "phu"]), "Hết lượt phút, có dự phòng: chuyển mô hình thay vì chờ 27 giây");
        Check(Call(settings, _ => (200, Ok("length"))).R is { Truncated: true }, "Nhận ra câu trả lời bị cắt");
    }

    private static void PhienBanTests()
    {
        Check(Version.TryParse(CapNhat.HienTai, out _), "Đọc được số phiên bản đang chạy", CapNhat.HienTai);
        // Đường dẫn css, js kèm số bản để trình duyệt từng mở bản cũ không dùng lại file cũ
        foreach (var trang in new[] { "index.html", "tai-ve.html" }.Select(t => Path.Combine("wwwroot", t)).Where(File.Exists))
        {
            var duongDan = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(trang), "(?:src|href)=\"([a-z-]+\\.(?:css|js)[^\"]*)\"").Select(m => m.Groups[1].Value).ToList();
            Check(duongDan.Count >= 3 && duongDan.All(d => d.EndsWith("?v=" + CapNhat.HienTai)), $"{trang}: css, js kèm ?v={CapNhat.HienTai}", string.Join(", ", duongDan));
        }
        Check(CapNhat.MoiHon("2.10.0", "2.9.0") && !CapNhat.MoiHon("2.3.0", "2.3.0") && !CapNhat.MoiHon("2.2.9", "2.3.0") && !CapNhat.MoiHon("x", "2.3.0"), "So sánh phiên bản");
        const string dung = """{"dungLuongMB":50.1,"trangTai":"https://vi.du/tai","lichSu":[{"phienBan":"2.4.0","ngay":"2027-02-01","diemMoi":["a"]}]}""";
        Check(CapNhat.Doc(dung) is { LichSu: [{ PhienBan: "2.4.0" }], TrangTai: "https://vi.du/tai" }, "Đọc file phiên bản");
        Check(CapNhat.Doc(dung.Replace("https://vi.du/tai", "javascript:alert(1)")) is { TrangTai: null }, "Bỏ địa chỉ trang tải không phải https");
        Check(CapNhat.Doc("{}") is null && CapNhat.Doc("<html>") is null && CapNhat.Doc("""{"lichSu":[{"phienBan":"abc"}]}""") is null, "File phiên bản sai dạng thì bỏ qua");
    }

    // ---------- Ràng buộc dữ liệu cơ bản ----------
    private static void DataTests(TravelSnapshot s)
    {
        Check(s.DiemDens.Count >= 200, "Có ít nhất 200 điểm đến", s.DiemDens.Count.ToString());
        Check(s.DiemDens.All(d => s.Thangs.Count(t => t.DiemDenId == d.Id) == 12), "Mỗi điểm đến đủ 12 tháng");
        Check(s.DiaDiems.Where(x => x.NguonId is 2 or 3 or 4).All(x => !string.IsNullOrWhiteSpace(x.NguonUrl)), "Địa điểm từ Wikivoyage đều có nguon_url");
        Check(s.CoSos.All(x => !string.IsNullOrWhiteSpace(x.NguonUrl)), "Cơ sở tham khảo đều có nguon_url");
        Check(s.DiaDiems.Where(x => x.NguonId == 4).All(x => !x.MoTa.Contains("Điện thoại:")), "Địa điểm từ Wikivoyage tiếng Việt không có số điện thoại (không đáng tin)");
        var aliasDup = s.TenGois.GroupBy(t => TextUtil.Normalize(t.CachGoi)).Where(g => g.Select(x => x.DiemDenId).Distinct().Count() > 1).Select(g => g.Key).ToList();
        Check(aliasDup.Count == 0, "Tên gọi khác không trỏ tới 2 điểm đến", string.Join(", ", aliasDup));
    }
}
