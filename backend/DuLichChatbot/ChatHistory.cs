using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace DuLichChatbot;

public record ConversationInfo(string Id, string Title, string UpdatedAt);
public record HistoryMessage(string Role, string Content, IReadOnlyList<SourceLink>? Sources, NutXuat? Xuat = null);
public record ConversationDetail(string Id, string Title, IReadOnlyList<HistoryMessage> Messages, int Tokens, decimal CostUsd);

/// <summary>
/// Lịch sử trò chuyện để khách xem lại và hỏi tiếp. Lưu ở file riêng (data/lich_su.db) vì build_db.py xóa và dựng lại du_lich.db.
/// Mỗi trình duyệt có một mã ngẫu nhiên trong cookie; mọi truy vấn đều lọc theo mã đó nên không đọc được lịch sử của người khác.
/// </summary>
public sealed class ChatHistory
{
    private const int MaxListed = 200;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly string _connectionString;

    public ChatHistory(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        _connectionString = $"Data Source={path};Mode=ReadWriteCreate";
        using var conn = Open();
        Run(conn, "CREATE TABLE IF NOT EXISTS conversations (id TEXT PRIMARY KEY, client_id TEXT NOT NULL, title TEXT NOT NULL, " +
                  "created_at TEXT NOT NULL, updated_at TEXT NOT NULL, tokens INTEGER NOT NULL DEFAULT 0, cost_usd REAL NOT NULL DEFAULT 0)");
        Run(conn, "CREATE TABLE IF NOT EXISTS messages (message_id INTEGER PRIMARY KEY, conversation_id TEXT NOT NULL REFERENCES conversations(id) ON DELETE CASCADE, " +
                  "role TEXT NOT NULL CHECK (role IN ('user','assistant')), content TEXT NOT NULL, sources TEXT NOT NULL DEFAULT '', created_at TEXT NOT NULL)");
        // Phiên tương ứng trong nhật ký của du_lich.db, để khi khách xóa cuộc trò chuyện thì nội dung ở nhật ký cũng bị xóa
        Run(conn, "CREATE TABLE IF NOT EXISTS log_sessions (conversation_id TEXT NOT NULL REFERENCES conversations(id) ON DELETE CASCADE, " +
                  "session_id INTEGER NOT NULL, started_at TEXT NOT NULL, PRIMARY KEY (conversation_id, session_id, started_at))");
        Run(conn, "CREATE INDEX IF NOT EXISTS ix_conv_client ON conversations(client_id, updated_at)");
        Run(conn, "CREATE INDEX IF NOT EXISTS ix_msg_conv ON messages(conversation_id)");
    }

    /// <summary>Ghi một lượt hỏi đáp; lượt đầu tạo cuộc trò chuyện, tên lấy từ câu hỏi đầu tiên.</summary>
    public void SaveTurn(string id, string clientId, string question, string answer, IReadOnlyList<SourceLink> sources,
        int tokens, decimal costUsd, long logSessionId, string logStartedAt, DateTime now)
    {
        var t = Stamp(now);
        using var conn = Open();
        Run(conn, "BEGIN IMMEDIATE");
        try
        {
            Run(conn, "INSERT INTO conversations(id, client_id, title, created_at, updated_at) VALUES ($id, $c, $title, $t, $t) ON CONFLICT(id) DO NOTHING",
                ("$id", id), ("$c", clientId), ("$title", MakeTitle(question)), ("$t", t));
            Run(conn, "UPDATE conversations SET updated_at = $t, tokens = $k, cost_usd = $usd WHERE id = $id AND client_id = $c",
                ("$t", t), ("$k", (long)tokens), ("$usd", (double)costUsd), ("$id", id), ("$c", clientId));
            const string insert = "INSERT INTO messages(conversation_id, role, content, sources, created_at) VALUES ($id, $r, $x, $s, $t)";
            Run(conn, insert, ("$id", id), ("$r", "user"), ("$x", question), ("$s", ""), ("$t", t));
            Run(conn, insert, ("$id", id), ("$r", "assistant"), ("$x", answer),
                ("$s", sources.Count == 0 ? "" : JsonSerializer.Serialize(sources, Json)), ("$t", t));
            if (logSessionId > 0)
                Run(conn, "INSERT OR IGNORE INTO log_sessions(conversation_id, session_id, started_at) VALUES ($id, $n, $st)",
                    ("$id", id), ("$n", logSessionId), ("$st", logStartedAt));
            Run(conn, "COMMIT");
        }
        catch
        {
            Run(conn, "ROLLBACK");
            throw;
        }
    }

    public List<ConversationInfo> List(string clientId) =>
        Query("SELECT id, title, updated_at FROM conversations WHERE client_id = $c ORDER BY updated_at DESC, rowid DESC LIMIT " + MaxListed,
            r => new ConversationInfo(r.GetString(0), r.GetString(1), r.GetString(2)), ("$c", clientId));

    public ConversationDetail? Get(string id, string clientId)
    {
        var head = Query("SELECT title, tokens, cost_usd FROM conversations WHERE id = $id AND client_id = $c",
            r => (Title: r.GetString(0), Tokens: r.GetInt32(1), Cost: (decimal)r.GetDouble(2)), ("$id", id), ("$c", clientId));
        if (head.Count == 0) return null;
        var messages = Query("SELECT role, content, sources FROM messages WHERE conversation_id = $id ORDER BY message_id",
            r => new HistoryMessage(r.GetString(0), r.GetString(1),
                r.GetString(2) is { Length: > 0 } s ? JsonSerializer.Deserialize<List<SourceLink>>(s, Json) : null), ("$id", id));
        return new ConversationDetail(id, head[0].Title, messages, head[0].Tokens, head[0].Cost);
    }

    /// <summary>Xóa một cuộc (hoặc tất cả khi id là null) của đúng trình duyệt này. Trả về các cuộc đã xóa và phiên nhật ký tương ứng.</summary>
    public (List<string> Ids, List<(long SessionId, string StartedAt)> LogSessions) Delete(string? id, string clientId)
    {
        var ids = Query("SELECT id FROM conversations WHERE client_id = $c", r => r.GetString(0), ("$c", clientId))
            .Where(x => id is null || x == id).ToList();
        var logs = new List<(long, string)>();
        foreach (var x in ids)
        {
            logs.AddRange(Query("SELECT session_id, started_at FROM log_sessions WHERE conversation_id = $id", r => (r.GetInt64(0), r.GetString(1)), ("$id", x)));
            using var conn = Open();
            Run(conn, "DELETE FROM conversations WHERE id = $id AND client_id = $c", ("$id", x), ("$c", clientId));
        }
        return (ids, logs);
    }

    internal static string MakeTitle(string question)
    {
        var t = string.Join(' ', question.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (t.Length <= 60) return t;
        var cut = t.LastIndexOf(' ', 57);
        return t[..(cut > 30 ? cut : 57)] + "...";
    }

    public static string Stamp(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        Run(conn, "PRAGMA foreign_keys = ON");
        return conn;
    }

    private static void Run(SqliteConnection conn, string sql, params (string Name, object Value)[] args)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        cmd.ExecuteNonQuery();
    }

    private List<T> Query<T>(string sql, Func<SqliteDataReader, T> map, params (string Name, object Value)[] args)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }
}
