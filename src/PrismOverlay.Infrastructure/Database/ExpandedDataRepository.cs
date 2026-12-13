using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;
using PrismOverlay.Core.Models;

namespace PrismOverlay.Infrastructure.Database;

/// <summary>
/// Persists Habits, Daily Journal, Expenses, Daily Goals, Countdowns, Reminders,
/// and Clipboard History (opt-in) in the local SQLite database.
/// </summary>
public sealed class ExpandedDataRepository
{
    private readonly string _connectionString;

    public ExpandedDataRepository(ProductivityRepository baseRepo)
    {
        _connectionString = $"Data Source={baseRepo.DatabasePath};Mode=ReadWriteCreate;";
        InitializeSchema();
    }

    private SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    private void InitializeSchema()
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS Habits (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Icon TEXT NOT NULL DEFAULT '✦',
                ColorHex TEXT NOT NULL DEFAULT '#38BDF8',
                Streak INTEGER NOT NULL DEFAULT 0,
                LastCompletedDateKey TEXT NULL
            );
            CREATE TABLE IF NOT EXISTS JournalEntries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DateKey TEXT NOT NULL,
                Title TEXT NOT NULL,
                Content TEXT NOT NULL,
                MoodTag TEXT NOT NULL DEFAULT 'Calm',
                IsPinned INTEGER NOT NULL DEFAULT 0,
                UpdatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Expenses (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Amount TEXT NOT NULL,
                IsIncome INTEGER NOT NULL DEFAULT 0,
                Category TEXT NOT NULL DEFAULT 'General',
                Timestamp TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS DailyGoals (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                CurrentValue REAL NOT NULL DEFAULT 0,
                TargetValue REAL NOT NULL DEFAULT 1,
                Unit TEXT NOT NULL DEFAULT 'hrs'
            );
            CREATE TABLE IF NOT EXISTS Reminders (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                TriggerAt TEXT NOT NULL,
                IsCompleted INTEGER NOT NULL DEFAULT 0,
                IsFired INTEGER NOT NULL DEFAULT 0
            );
            CREATE TABLE IF NOT EXISTS ClipboardItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TextContent TEXT NOT NULL,
                IsPinned INTEGER NOT NULL DEFAULT 0,
                CapturedAt TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    // --- HABITS ---
    public List<HabitItemModel> GetHabits()
    {
        var list = new List<HabitItemModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Icon, ColorHex, Streak, LastCompletedDateKey FROM Habits ORDER BY Id ASC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new HabitItemModel
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                Icon = r.GetString(2),
                ColorHex = r.GetString(3),
                Streak = r.GetInt32(4),
                LastCompletedDateKey = r.IsDBNull(5) ? null : r.GetString(5)
            });
        }
        return list;
    }

    public HabitItemModel AddHabit(string name, string icon = "✦", string color = "#38BDF8")
    {
        var item = new HabitItemModel { Name = name.Trim(), Icon = icon, ColorHex = color };
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Habits (Name, Icon, ColorHex, Streak) VALUES ($n, $i, $c, 0); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", item.Name);
        cmd.Parameters.AddWithValue("$i", item.Icon);
        cmd.Parameters.AddWithValue("$c", item.ColorHex);
        item.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return item;
    }

    public void ToggleHabitToday(HabitItemModel habit)
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        string yesterday = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd");
        if (habit.CompletedToday)
        {
            habit.Streak = Math.Max(0, habit.Streak - 1);
            habit.LastCompletedDateKey = null;
        }
        else
        {
            habit.Streak = habit.LastCompletedDateKey == yesterday ? habit.Streak + 1 : 1;
            habit.LastCompletedDateKey = today;
        }

        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Habits SET Streak = $s, LastCompletedDateKey = $d WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$s", habit.Streak);
        cmd.Parameters.AddWithValue("$d", (object?)habit.LastCompletedDateKey ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", habit.Id);
        cmd.ExecuteNonQuery();
    }

    public void DeleteHabit(long id)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Habits WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    // --- JOURNAL ---
    public List<JournalEntryModel> GetJournalEntries()
    {
        var list = new List<JournalEntryModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, DateKey, Title, Content, MoodTag, IsPinned, UpdatedAt FROM JournalEntries ORDER BY IsPinned DESC, DateKey DESC, Id DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new JournalEntryModel
            {
                Id = r.GetInt64(0),
                DateKey = r.GetString(1),
                Title = r.GetString(2),
                Content = r.GetString(3),
                MoodTag = r.GetString(4),
                IsPinned = r.GetInt32(5) != 0,
                UpdatedAt = DateTime.Parse(r.GetString(6))
            });
        }
        return list;
    }

    public JournalEntryModel SaveJournalEntry(JournalEntryModel entry)
    {
        entry.UpdatedAt = DateTime.Now;
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        if (entry.Id == 0)
        {
            cmd.CommandText = "INSERT INTO JournalEntries (DateKey, Title, Content, MoodTag, IsPinned, UpdatedAt) VALUES ($d, $t, $c, $m, $p, $u); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$d", entry.DateKey);
            cmd.Parameters.AddWithValue("$t", entry.Title);
            cmd.Parameters.AddWithValue("$c", entry.Content);
            cmd.Parameters.AddWithValue("$m", entry.MoodTag);
            cmd.Parameters.AddWithValue("$p", entry.IsPinned ? 1 : 0);
            cmd.Parameters.AddWithValue("$u", entry.UpdatedAt.ToString("O"));
            entry.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        }
        else
        {
            cmd.CommandText = "UPDATE JournalEntries SET Title=$t, Content=$c, MoodTag=$m, IsPinned=$p, UpdatedAt=$u WHERE Id=$id;";
            cmd.Parameters.AddWithValue("$t", entry.Title);
            cmd.Parameters.AddWithValue("$c", entry.Content);
            cmd.Parameters.AddWithValue("$m", entry.MoodTag);
            cmd.Parameters.AddWithValue("$p", entry.IsPinned ? 1 : 0);
            cmd.Parameters.AddWithValue("$u", entry.UpdatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("$id", entry.Id);
            cmd.ExecuteNonQuery();
        }
        return entry;
    }

    // --- EXPENSES ---
    public List<ExpenseEntryModel> GetExpenses()
    {
        var list = new List<ExpenseEntryModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Title, Amount, IsIncome, Category, Timestamp FROM Expenses ORDER BY Id DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ExpenseEntryModel
            {
                Id = r.GetInt64(0),
                Title = r.GetString(1),
                Amount = decimal.Parse(r.GetString(2), CultureInfo.InvariantCulture),
                IsIncome = r.GetInt32(3) != 0,
                Category = r.GetString(4),
                Timestamp = DateTime.Parse(r.GetString(5))
            });
        }
        return list;
    }

    public ExpenseEntryModel AddExpense(string title, decimal amount, bool isIncome, string category = "General")
    {
        var entry = new ExpenseEntryModel
        {
            Title = title.Trim(),
            Amount = amount,
            IsIncome = isIncome,
            Category = category,
            Timestamp = DateTime.Now
        };
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Expenses (Title, Amount, IsIncome, Category, Timestamp) VALUES ($t, $a, $inc, $cat, $ts); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$t", entry.Title);
        cmd.Parameters.AddWithValue("$a", entry.Amount.ToString(CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$inc", isIncome ? 1 : 0);
        cmd.Parameters.AddWithValue("$cat", entry.Category);
        cmd.Parameters.AddWithValue("$ts", entry.Timestamp.ToString("O"));
        entry.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return entry;
    }

    public void ExportExpensesCsv(string filePath)
    {
        var sb = new StringBuilder("Date,Type,Category,Title,Amount\n");
        foreach (var e in GetExpenses())
        {
            sb.AppendLine($"{e.Timestamp:yyyy-MM-dd HH:mm},{(e.IsIncome ? "Income" : "Expense")},{e.Category},\"{e.Title.Replace("\"", "\"\"")}\",{e.Amount.ToString(CultureInfo.InvariantCulture)}");
        }
        File.WriteAllText(filePath, sb.ToString());
    }

    // --- DAILY GOALS ---
    public List<DailyGoalModel> GetDailyGoals()
    {
        var list = new List<DailyGoalModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Title, CurrentValue, TargetValue, Unit FROM DailyGoals ORDER BY Id ASC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new DailyGoalModel
            {
                Id = r.GetInt64(0),
                Title = r.GetString(1),
                CurrentValue = r.GetDouble(2),
                TargetValue = r.GetDouble(3),
                Unit = r.GetString(4)
            });
        }
        return list;
    }

    public DailyGoalModel AddDailyGoal(string title, double target, string unit)
    {
        var goal = new DailyGoalModel { Title = title.Trim(), TargetValue = Math.Max(1, target), Unit = unit.Trim() };
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO DailyGoals (Title, CurrentValue, TargetValue, Unit) VALUES ($t, 0, $tv, $u); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$t", goal.Title);
        cmd.Parameters.AddWithValue("$tv", goal.TargetValue);
        cmd.Parameters.AddWithValue("$u", goal.Unit);
        goal.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return goal;
    }

    public void UpdateGoalProgress(long id, double currentValue)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE DailyGoals SET CurrentValue = $v WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$v", Math.Max(0, currentValue));
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    // --- COUNTDOWNS & REMINDERS ---
    public List<CountdownItemModel> GetCountdowns()
    {
        var list = new List<CountdownItemModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Title, TargetDate, ColorHex FROM Countdowns ORDER BY TargetDate ASC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new CountdownItemModel
            {
                Id = r.GetInt64(0),
                Title = r.GetString(1),
                TargetDate = DateTime.Parse(r.GetString(2)),
                ColorHex = r.GetString(3)
            });
        }
        return list;
    }

    public CountdownItemModel AddCountdown(string title, DateTime targetDate)
    {
        var item = new CountdownItemModel { Title = title.Trim(), TargetDate = targetDate };
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Countdowns (Title, TargetDate, ColorHex) VALUES ($t, $d, $c); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$t", item.Title);
        cmd.Parameters.AddWithValue("$d", item.TargetDate.ToString("O"));
        cmd.Parameters.AddWithValue("$c", item.ColorHex);
        item.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return item;
    }

    public List<ReminderItemModel> GetReminders()
    {
        var list = new List<ReminderItemModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Title, TriggerAt, IsCompleted, IsFired FROM Reminders ORDER BY TriggerAt ASC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ReminderItemModel
            {
                Id = r.GetInt64(0),
                Title = r.GetString(1),
                TriggerAt = DateTime.Parse(r.GetString(2)),
                IsCompleted = r.GetInt32(3) != 0,
                IsFired = r.GetInt32(4) != 0
            });
        }
        return list;
    }

    public ReminderItemModel AddReminder(string title, DateTime triggerAt)
    {
        var item = new ReminderItemModel { Title = title.Trim(), TriggerAt = triggerAt };
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Reminders (Title, TriggerAt, IsCompleted, IsFired) VALUES ($t, $at, 0, 0); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$t", item.Title);
        cmd.Parameters.AddWithValue("$at", item.TriggerAt.ToString("O"));
        item.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return item;
    }

    public void MarkReminderFired(long id)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Reminders SET IsFired = 1 WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void DeleteReminder(long id)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Reminders WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}
