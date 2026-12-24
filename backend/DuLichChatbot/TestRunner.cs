using System.Text.RegularExpressions;

namespace DuLichChatbot;

/// <summary>
/// Chạy bộ test câu hỏi (tests/test_cases_v1.csv) qua đúng ChatService của ứng dụng, ghi câu trả lời ra CSV.
/// Cột kiểm tra tự động: must_contain_all (nhóm cách nhau ';', phương án thay thế cách nhau '|'),
/// must_not_contain (cách nhau '|'), expected_answered (true/false). Câu nhiều lượt: nối các lượt bằng '|||'.
/// Kết quả tự động chỉ là gợi ý; cột manual_check do nhóm tự chấm sau khi đọc câu trả lời.
/// </summary>
public static class TestRunner
{
    public static async Task<int> RunAsync(ChatService chat, string inputPath, string outputPath, IReadOnlySet<string>? onlyIds = null)
    {
        var rows = Csv.Read(inputPath);
        if (rows.Count < 2) { Console.Error.WriteLine("File test rỗng."); return 1; }

        var header = rows[0].Select(h => h.Trim()).ToList();
        int Col(string name) => header.IndexOf(name);
        string Get(string[] r, string name) { var i = Col(name); return i >= 0 && i < r.Length ? r[i].Trim() : ""; }

        var output = new List<string[]>
        {
            new[] { "id", "group", "question", "expected_behavior", "answer", "answered", "auto_check", "auto_detail", "manual_check", "note", "time_ms" }
        };
        int pass = 0, fail = 0, manual = 0, conn = 0;
        var delayMs = int.TryParse(Environment.GetEnvironmentVariable("TEST_DELAY_MS"), out var d) ? d : 300;
        Console.WriteLine($"Nghỉ {delayMs} ms giữa các lần gọi (đặt TEST_DELAY_MS trong .env để thay đổi).");

        foreach (var r in rows.Skip(1))
        {
            if (onlyIds is not null && !onlyIds.Contains(Get(r, "id"))) continue;
            var turns = Get(r, "question").Split("|||", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string answer = "";
            var answered = true;
            string? token = null;
            long ms = 0;
            try
            {
                foreach (var turn in turns)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var res = await chat.HandleAsync(turn, token, CancellationToken.None);
                    ms = sw.ElapsedMilliseconds;   // thời gian trả lời của lượt cuối
                    token = res.SessionToken;
                    answer = res.Reply;
                    answered = res.Answered;
                    await Task.Delay(delayMs); // tránh bị giới hạn tốc độ của nhà cung cấp
                }
            }
            catch (Exception ex)
            {
                answer = "ERROR: " + ex.Message;
            }

            var (status, detail) = AutoCheck(answer, answered, Get(r, "must_contain_all"),
                Get(r, "must_not_contain"), Get(r, "expected_answered"));
            if (answer.StartsWith("ERROR:")) status = "AUTO_FAIL";
            if (answer.StartsWith("Xin lỗi, mình đang gặp sự cố kết nối")) { status = "LOI_KET_NOI"; detail = "LLM không trả lời được (quá tải, giới hạn tốc độ hoặc mạng); chạy lại câu này"; }
            switch (status) { case "AUTO_PASS": pass++; break; case "AUTO_FAIL": fail++; break; case "LOI_KET_NOI": conn++; break; default: manual++; break; }

            output.Add(new[]
            {
                Get(r, "id"), Get(r, "group"), Get(r, "question"), Get(r, "expected_behavior"),
                answer, answered ? "true" : "false", status, detail, "", "", ms.ToString()
            });
            Console.WriteLine($"[{status,-9}] #{Get(r, "id"),-3} {Truncate(Get(r, "question"), 60)}");
        }

        Csv.Write(outputPath, output);
        var times = output.Skip(1).Where(r => r[6] != "LOI_KET_NOI").Select(r => long.Parse(r[^1])).Where(t => t > 0).Order().ToList();
        if (times.Count > 0) Console.WriteLine($"\nThời gian trả lời: trung bình {times.Average() / 1000:0.0} giây, trung vị {times[times.Count / 2] / 1000.0:0.0} giây, lâu nhất {times[^1] / 1000.0:0.0} giây.");
        Console.WriteLine($"\nKết quả tự động: {pass} đạt, {fail} chưa đạt, {manual} cần chấm tay, {conn} lỗi kết nối. Đã ghi: {outputPath}");
        if (conn > 0) Console.WriteLine("Có câu lỗi kết nối: chờ vài phút rồi chạy lại riêng các câu đó bằng --only (ví dụ --only 3,7,12).");
        Console.WriteLine("Mở file kết quả, đọc từng câu trả lời và điền cột manual_check (PASS/FAIL) và note.");
        return 0;
    }

    private static (string Status, string Detail) AutoCheck(string answer, bool answered,
        string mustAll, string mustNot, string expectedAnswered)
    {
        var a = Norm(answer);
        var problems = new List<string>();
        var hasRule = false;

        foreach (var group in mustAll.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            hasRule = true;
            var alternatives = group.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (!alternatives.Any(x => a.Contains(Norm(x), StringComparison.Ordinal))) problems.Add($"thiếu: {group}");
        }
        foreach (var bad in mustNot.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            hasRule = true;
            if (a.Contains(Norm(bad), StringComparison.Ordinal)) problems.Add($"không được có: {bad}");
        }
        if (bool.TryParse(expectedAnswered, out var expected))
        {
            hasRule = true;
            if (answered != expected) problems.Add($"answered={answered}, mong đợi {expected}");
        }

        if (!hasRule) return ("MANUAL", "");
        return problems.Count == 0 ? ("AUTO_PASS", "") : ("AUTO_FAIL", string.Join("; ", problems));
    }

    /// <summary>Chuẩn hóa để so khớp: chữ thường, bỏ dấu chấm/phẩy ngăn cách hàng nghìn ("45.000đ" → "45000đ").</summary>
    private static string Norm(string s) =>
        Regex.Replace(s, @"(?<=\d)[.,](?=\d{3}(\D|$))", "").ToLowerInvariant();

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "…";
}
