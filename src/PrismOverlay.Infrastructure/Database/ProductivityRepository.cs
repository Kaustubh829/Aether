using System.IO;
using Microsoft.Data.Sqlite;
using PrismOverlay.Core.Models;

namespace PrismOverlay.Infrastructure.Database;

/// <summary>
/// Manages the local SQLite database in %LocalAppData%\PrismOverlay\prism_data.db.
/// Uses parameterized queries and WAL mode for reliable local-first persistence.
/// </summary>
public sealed class ProductivityRepository
{
    private readonly string _connectionString;

    public string DatabasePath { get; }

    public ProductivityRepository()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string appData = Path.Combine(localAppData, "Aether");
        Directory.CreateDirectory(appData);
        DatabasePath = Path.Combine(appData, "aether_data.db");

        // Preserve existing user data from the temporary PrismOverlay name
        string legacyDb = Path.Combine(localAppData, "PrismOverlay", "prism_data.db");
        if (!File.Exists(DatabasePath) && File.Exists(legacyDb))
        {
            File.Copy(legacyDb, DatabasePath, overwrite: false);
        }

        _connectionString = $"Data Source={DatabasePath};Mode=ReadWriteCreate;";
        InitializeSchema();
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    private void InitializeSchema()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS Tasks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                IsCompleted INTEGER NOT NULL DEFAULT 0,
                Priority INTEGER NOT NULL DEFAULT 1,
                DueDate TEXT NULL,
                Category TEXT NOT NULL DEFAULT 'General',
                SortOrder INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                CompletedAt TEXT NULL
            );
            CREATE TABLE IF NOT EXISTS Notes (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Content TEXT NOT NULL,
                ColorHex TEXT NOT NULL DEFAULT '#38BDF8',
                IsPinned INTEGER NOT NULL DEFAULT 0,
                UpdatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS WaterRecords (
                DateKey TEXT PRIMARY KEY,
                Glasses INTEGER NOT NULL DEFAULT 0,
                GoalGlasses INTEGER NOT NULL DEFAULT 8,
                GlassMl INTEGER NOT NULL DEFAULT 250
            );
            CREATE TABLE IF NOT EXISTS Links (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Url TEXT NOT NULL,
                Category TEXT NOT NULL DEFAULT 'Web',
                IconGlyph TEXT NOT NULL DEFAULT '🌐'
            );
            CREATE TABLE IF NOT EXISTS Countdowns (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                TargetDate TEXT NOT NULL,
                ColorHex TEXT NOT NULL DEFAULT '#A855F7'
            );
            CREATE TABLE IF NOT EXISTS Settings (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();

        SeedDefaultsIfEmpty(conn);
    }

    private static void SeedDefaultsIfEmpty(SqliteConnection conn)
    {
        using var checkCmd = conn.CreateCommand();
        checkCmd.CommandText = "SELECT COUNT(*) FROM Links;";
        long linkCount = (long)(checkCmd.ExecuteScalar() ?? 0L);
        if (linkCount == 0)
        {
            using var insert = conn.CreateCommand();
            insert.CommandText = """
                INSERT INTO Links (Name, Url, Category, IconGlyph) VALUES
                ('YouTube', 'https://www.youtube.com', 'Media', '▶'),
                ('GitHub', 'https://github.com', 'Dev', '⌘'),
                ('Gmail', 'https://mail.google.com', 'Mail', '✉'),
                ('Calendar', 'https://calendar.google.com', 'Plan', '📅');
                """;
            insert.ExecuteNonQuery();
        }
    }

    public List<TaskItemModel> GetTasks()
    {
        var list = new List<TaskItemModel>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Title, IsCompleted, Priority, DueDate, Category, SortOrder, CreatedAt, CompletedAt FROM Tasks ORDER BY IsCompleted ASC, SortOrder ASC, Id DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new TaskItemModel
            {
                Id = r.GetInt64(0),
                Title = r.GetString(1),
                IsCompleted = r.GetInt32(2) != 0,
                Priority = (TaskPriority)r.GetInt32(3),
                DueDate = r.IsDBNull(4) ? null : DateTime.Parse(r.GetString(4)),
                Category = r.GetString(5),
                SortOrder = r.GetInt32(6),
                CreatedAt = DateTime.Parse(r.GetString(7)),
                CompletedAt = r.IsDBNull(8) ? null : DateTime.Parse(r.GetString(8))
            });
        }
        return list;
    }

    public TaskItemModel AddTask(string title, TaskPriority priority = TaskPriority.Medium, DateTime? dueDate = null)
    {
        var item = new TaskItemModel
        {
            Title = title.Trim(),
            Priority = priority,
            DueDate = dueDate,
            CreatedAt = DateTime.Now
        };
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Tasks (Title, IsCompleted, Priority, DueDate, Category, SortOrder, CreatedAt)
            VALUES ($title, 0, $prio, $due, 'General', 0, $created);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$title", item.Title);
        cmd.Parameters.AddWithValue("$prio", (int)item.Priority);
        cmd.Parameters.AddWithValue("$due", (object?)item.DueDate?.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$created", item.CreatedAt.ToString("O"));
        item.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return item;
    }

    public void SetTaskCompleted(long id, bool completed)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET IsCompleted = $done, CompletedAt = $at WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$done", completed ? 1 : 0);
        cmd.Parameters.AddWithValue("$at", completed ? DateTime.Now.ToString("O") : DBNull.Value);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void UpdateTaskDueDate(long id, DateTime? dueDate)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Tasks SET DueDate = $due WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$due", (object?)dueDate?.ToString("O") ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void DeleteTask(long id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Tasks WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<NoteItemModel> GetNotes()
    {
        var list = new List<NoteItemModel>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Title, Content, ColorHex, IsPinned, UpdatedAt FROM Notes ORDER BY IsPinned DESC, UpdatedAt DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new NoteItemModel
            {
                Id = r.GetInt64(0),
                Title = r.GetString(1),
                Content = r.GetString(2),
                ColorHex = r.GetString(3),
                IsPinned = r.GetInt32(4) != 0,
                UpdatedAt = DateTime.Parse(r.GetString(5))
            });
        }
        return list;
    }

    public NoteItemModel SaveNote(NoteItemModel note)
    {
        note.UpdatedAt = DateTime.Now;
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        if (note.Id == 0)
        {
            cmd.CommandText = """
                INSERT INTO Notes (Title, Content, ColorHex, IsPinned, UpdatedAt)
                VALUES ($t, $c, $col, $pin, $upd);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$t", note.Title);
            cmd.Parameters.AddWithValue("$c", note.Content);
            cmd.Parameters.AddWithValue("$col", note.ColorHex);
            cmd.Parameters.AddWithValue("$pin", note.IsPinned ? 1 : 0);
            cmd.Parameters.AddWithValue("$upd", note.UpdatedAt.ToString("O"));
            note.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        }
        else
        {
            cmd.CommandText = "UPDATE Notes SET Title=$t, Content=$c, ColorHex=$col, IsPinned=$pin, UpdatedAt=$upd WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$t", note.Title);
            cmd.Parameters.AddWithValue("$c", note.Content);
            cmd.Parameters.AddWithValue("$col", note.ColorHex);
            cmd.Parameters.AddWithValue("$pin", note.IsPinned ? 1 : 0);
            cmd.Parameters.AddWithValue("$upd", note.UpdatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("$id", note.Id);
            cmd.ExecuteNonQuery();
        }
        return note;
    }

    public void DeleteNote(long id)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Notes WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public WaterDayModel GetTodayWater()
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Glasses, GoalGlasses, GlassMl FROM WaterRecords WHERE DateKey = $k;";
        cmd.Parameters.AddWithValue("$k", today);
        using var r = cmd.ExecuteReader();
        if (r.Read())
        {
            return new WaterDayModel
            {
                DateKey = today,
                Glasses = r.GetInt32(0),
                GoalGlasses = r.GetInt32(1),
                GlassMl = r.GetInt32(2)
            };
        }
        return new WaterDayModel { DateKey = today };
    }

    public void SaveWater(WaterDayModel water)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO WaterRecords (DateKey, Glasses, GoalGlasses, GlassMl)
            VALUES ($k, $g, $goal, $ml)
            ON CONFLICT(DateKey) DO UPDATE SET Glasses=$g, GoalGlasses=$goal, GlassMl=$ml;
            """;
        cmd.Parameters.AddWithValue("$k", water.DateKey);
        cmd.Parameters.AddWithValue("$g", water.Glasses);
        cmd.Parameters.AddWithValue("$goal", water.GoalGlasses);
        cmd.Parameters.AddWithValue("$ml", water.GlassMl);
        cmd.ExecuteNonQuery();
    }

    public List<FavouriteLinkModel> GetLinks()
    {
        var list = new List<FavouriteLinkModel>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Url, Category, IconGlyph FROM Links ORDER BY Id ASC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new FavouriteLinkModel
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                Url = r.GetString(2),
                Category = r.GetString(3),
                IconGlyph = r.GetString(4)
            });
        }
        return list;
    }

    public FavouriteLinkModel AddLink(string name, string url, string glyph = "🌐")
    {
        var link = new FavouriteLinkModel { Name = name.Trim(), Url = url.Trim(), IconGlyph = glyph };
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Links (Name, Url, Category, IconGlyph) VALUES ($n, $u, 'Web', $g); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", link.Name);
        cmd.Parameters.AddWithValue("$u", link.Url);
        cmd.Parameters.AddWithValue("$g", link.IconGlyph);
        link.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return link;
    }

    public string? GetSetting(string key)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Value FROM Settings WHERE Key = $k;";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() as string;
    }

    public void SetSetting(string key, string value)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Settings (Key, Value) VALUES ($k, $v)
            ON CONFLICT(Key) DO UPDATE SET Value = $v;
            """;
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }
}
