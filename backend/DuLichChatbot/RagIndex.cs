namespace DuLichChatbot;

/// <summary>
/// RAG theo từ khóa (thuật toán BM25) trên bảng tai_lieu: tìm các đoạn mô tả, kinh nghiệm liên quan nhất tới câu hỏi
/// để đưa nguyên văn vào prompt. Chỉ mục gồm từ đơn và cặp từ liền nhau trên văn bản đã bỏ dấu.
/// Không cần dịch vụ bên ngoài, không tốn chi phí API.
/// </summary>
public sealed class RagIndex
{
    private const double K1 = 1.2, B = 0.75;

    private static readonly HashSet<string> Stop = new()
    {
        "va", "cua", "cac", "nhung", "duoc", "theo", "trong", "voi", "cho", "khi", "la", "co", "khong", "nay", "do",
        "mot", "tai", "tu", "den", "hoac", "thi", "sau", "day", "nhu", "bi", "phai", "ve", "ra", "vao", "tren", "duoi",
        "minh", "toi", "ban", "sao", "gi", "nao", "the", "a", "oi", "vay", "nhieu", "bao", "di", "nen", "o",
    };

    private readonly List<(TaiLieu Doc, Dictionary<string, int> Tf, int Len)> _docs = new();
    private readonly Dictionary<string, int> _df = new();
    private readonly double _avgLen;

    public int Count => _docs.Count;

    public RagIndex(IEnumerable<TaiLieu> docs)
    {
        foreach (var d in docs)
        {
            var terms = Terms(TextUtil.Normalize(d.TieuDe + " " + d.NoiDung));
            var tf = new Dictionary<string, int>();
            foreach (var t in terms) tf[t] = tf.GetValueOrDefault(t) + 1;
            foreach (var t in tf.Keys) _df[t] = _df.GetValueOrDefault(t) + 1;
            _docs.Add((d, tf, terms.Count));
        }
        _avgLen = _docs.Count == 0 ? 1 : _docs.Average(x => x.Len);
    }

    public static List<string> Terms(string normalized)
    {
        var tokens = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var list = tokens.Where(t => !Stop.Contains(t)).ToList();
        for (var i = 0; i + 1 < tokens.Length; i++) list.Add(tokens[i] + "_" + tokens[i + 1]);
        return list;
    }

    /// <summary>Tìm k đoạn có điểm cao nhất; nếu biết điểm đến thì chỉ tìm trong tài liệu của các điểm đến đó.</summary>
    public List<(TaiLieu Doc, double Score)> Search(string normalizedQuery, IReadOnlyCollection<int> destinationIds,
        int k = 4, double minScore = 2.0)
    {
        if (_docs.Count == 0) return new();
        var q = Terms(normalizedQuery).Distinct().ToList();
        var n = _docs.Count;
        var results = new List<(TaiLieu, double)>();
        foreach (var (doc, tf, len) in _docs)
        {
            if (destinationIds.Count > 0 && (doc.DiemDenId is null || !destinationIds.Contains(doc.DiemDenId.Value))) continue;
            double score = 0;
            foreach (var t in q)
            {
                if (!tf.TryGetValue(t, out var f)) continue;
                var df = _df[t];
                score += Math.Log(1 + (n - df + 0.5) / (df + 0.5)) * f * (K1 + 1) / (f + K1 * (1 - B + B * len / _avgLen));
            }
            if (score >= minScore) results.Add((doc, score));
        }
        return results.OrderByDescending(r => r.Item2).Take(k).ToList();
    }
}
