using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;
using PrismOverlay.Core.Models;

namespace PrismOverlay.Infrastructure.Database;

/// <summary>
/// Persists unified millilitre hydration intake history and local medicine schedules/logs
/// in %LocalAppData%\Aether\aether_data.db.
/// </summary>
public sealed class WellnessRepository
{
    private readonly string _connectionString;

    public WellnessRepository(ProductivityRepository baseRepo)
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
            CREATE TABLE IF NOT EXISTS HydrationEntries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DateKey TEXT NOT NULL,
                AmountMl INTEGER NOT NULL,
                Mode TEXT NOT NULL,
                LoggedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Medicines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Dosage TEXT NOT NULL DEFAULT '',
                Form INTEGER NOT NULL DEFAULT 0,
                ReminderTime TEXT NOT NULL DEFAULT '09:00',
                Schedule TEXT NOT NULL DEFAULT 'Daily',
                Instructions TEXT NOT NULL DEFAULT '',
                ColorHex TEXT NOT NULL DEFAULT '#38BDF8',
                SecondaryColorHex TEXT NOT NULL DEFAULT '#F43F5E',
                IsActive INTEGER NOT NULL DEFAULT 1
            );
            CREATE TABLE IF NOT EXISTS MedicineLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                MedicineId INTEGER NOT NULL,
                DateKey TEXT NOT NULL,
                Status TEXT NOT NULL,
                LoggedAt TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    // --- UNIFIED HYDRATION (ML) ---
    public int GetTodayTotalMl()
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(SUM(AmountMl), 0) FROM HydrationEntries WHERE DateKey = $d;";
        cmd.Parameters.AddWithValue("$d", today);
        return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
    }

    public List<HydrationEntryModel> GetTodayHydrationEntries()
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        var list = new List<HydrationEntryModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, DateKey, AmountMl, Mode, LoggedAt FROM HydrationEntries WHERE DateKey = $d ORDER BY Id DESC;";
        cmd.Parameters.AddWithValue("$d", today);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new HydrationEntryModel
            {
                Id = r.GetInt64(0),
                DateKey = r.GetString(1),
                AmountMl = r.GetInt32(2),
                Mode = r.GetString(3),
                LoggedAt = DateTime.Parse(r.GetString(4))
            });
        }
        return list;
    }

    public HydrationEntryModel AddHydrationMl(int amountMl, string mode)
    {
        var entry = new HydrationEntryModel
        {
            DateKey = DateTime.Today.ToString("yyyy-MM-dd"),
            AmountMl = Math.Max(1, amountMl),
            Mode = mode,
            LoggedAt = DateTime.Now
        };
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO HydrationEntries (DateKey, AmountMl, Mode, LoggedAt) VALUES ($d, $ml, $m, $at); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$d", entry.DateKey);
        cmd.Parameters.AddWithValue("$ml", entry.AmountMl);
        cmd.Parameters.AddWithValue("$m", entry.Mode);
        cmd.Parameters.AddWithValue("$at", entry.LoggedAt.ToString("O"));
        entry.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return entry;
    }

    public bool UndoLastTodayHydration()
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            DELETE FROM HydrationEntries
            WHERE Id = (SELECT Id FROM HydrationEntries WHERE DateKey = $d ORDER BY Id DESC LIMIT 1);
            """;
        cmd.Parameters.AddWithValue("$d", today);
        return cmd.ExecuteNonQuery() > 0;
    }

    // --- MEDICINE REMINDERS ---
    public List<MedicineItemModel> GetMedicines()
    {
        var list = new List<MedicineItemModel>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Dosage, Form, ReminderTime, Schedule, Instructions, ColorHex, SecondaryColorHex, IsActive FROM Medicines WHERE IsActive = 1 ORDER BY ReminderTime ASC, Id ASC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new MedicineItemModel
            {
                Id = r.GetInt64(0),
                Name = r.GetString(1),
                Dosage = r.GetString(2),
                Form = (MedicineForm)r.GetInt32(3),
                ReminderTime = r.GetString(4),
                Schedule = r.GetString(5),
                Instructions = r.GetString(6),
                ColorHex = r.GetString(7),
                SecondaryColorHex = r.GetString(8),
                IsActive = r.GetInt32(9) != 0
            });
        }
        return list;
    }

    public MedicineItemModel AddMedicine(MedicineItemModel med)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Medicines (Name, Dosage, Form, ReminderTime, Schedule, Instructions, ColorHex, SecondaryColorHex, IsActive)
            VALUES ($n, $d, $f, $t, $s, $i, $c1, $c2, 1);
            SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$n", med.Name.Trim());
        cmd.Parameters.AddWithValue("$d", med.Dosage.Trim());
        cmd.Parameters.AddWithValue("$f", (int)med.Form);
        cmd.Parameters.AddWithValue("$t", med.ReminderTime.Trim());
        cmd.Parameters.AddWithValue("$s", med.Schedule.Trim());
        cmd.Parameters.AddWithValue("$i", med.Instructions.Trim());
        cmd.Parameters.AddWithValue("$c1", med.ColorHex);
        cmd.Parameters.AddWithValue("$c2", med.SecondaryColorHex);
        med.Id = (long)(cmd.ExecuteScalar() ?? 0L);
        return med;
    }

    public void DeleteMedicine(long id)
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Medicines WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public Dictionary<long, MedicineIntakeLog> GetTodayMedicineLogs()
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        var dict = new Dictionary<long, MedicineIntakeLog>();
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, MedicineId, DateKey, Status, LoggedAt FROM MedicineLogs WHERE DateKey = $d ORDER BY Id ASC;";
        cmd.Parameters.AddWithValue("$d", today);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var log = new MedicineIntakeLog
            {
                Id = r.GetInt64(0),
                MedicineId = r.GetInt64(1),
                DateKey = r.GetString(2),
                Status = r.GetString(3),
                LoggedAt = DateTime.Parse(r.GetString(4))
            };
            dict[log.MedicineId] = log;
        }
        return dict;
    }

    public void LogMedicineStatus(long medicineId, string status)
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        using var conn = Open();
        using var del = conn.CreateCommand();
        del.CommandText = "DELETE FROM MedicineLogs WHERE MedicineId = $mid AND DateKey = $d;";
        del.Parameters.AddWithValue("$mid", medicineId);
        del.Parameters.AddWithValue("$d", today);
        del.ExecuteNonQuery();

        using var ins = conn.CreateCommand();
        ins.CommandText = "INSERT INTO MedicineLogs (MedicineId, DateKey, Status, LoggedAt) VALUES ($mid, $d, $s, $at);";
        ins.Parameters.AddWithValue("$mid", medicineId);
        ins.Parameters.AddWithValue("$d", today);
        ins.Parameters.AddWithValue("$s", status);
        ins.Parameters.AddWithValue("$at", DateTime.Now.ToString("O"));
        ins.ExecuteNonQuery();
    }

    public void UndoMedicineLog(long medicineId)
    {
        string today = DateTime.Today.ToString("yyyy-MM-dd");
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM MedicineLogs WHERE MedicineId = $mid AND DateKey = $d;";
        cmd.Parameters.AddWithValue("$mid", medicineId);
        cmd.Parameters.AddWithValue("$d", today);
        cmd.ExecuteNonQuery();
    }

    public void ClearMedicineHistory()
    {
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM MedicineLogs;";
        cmd.ExecuteNonQuery();
    }

    public void ExportMedicineHistoryCsv(string filePath)
    {
        var sb = new StringBuilder("Date,Medicine,Status,LoggedAt\n");
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT l.DateKey, m.Name, l.Status, l.LoggedAt
            FROM MedicineLogs l
            LEFT JOIN Medicines m ON m.Id = l.MedicineId
            ORDER BY l.LoggedAt DESC;
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            sb.AppendLine($"{r.GetString(0)},\"{(r.IsDBNull(1) ? "Deleted" : r.GetString(1)).Replace("\"", "\"\"")}\",{r.GetString(2)},{r.GetString(3)}");
        }
        File.WriteAllText(filePath, sb.ToString());
    }
}
