using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Kiem.Core;

/// <summary>The only way to read or change data. Used by the app, the widgets and the notifications.</summary>
public sealed class Store
{
    readonly string _connection;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public Store(string path)
    {
        _connection = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true, DefaultTimeout = 5 }.ToString();
        using var db = Open();
        Run(db, null, """
            CREATE TABLE IF NOT EXISTS habit(id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, plant TEXT NOT NULL, kind INTEGER NOT NULL, unit TEXT NOT NULL, position INTEGER NOT NULL, archived INTEGER NOT NULL, created TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS schedule(habit INTEGER NOT NULL REFERENCES habit ON DELETE CASCADE, valid_from TEXT NOT NULL, kind INTEGER NOT NULL, days INTEGER NOT NULL, times INTEGER NOT NULL, goal INTEGER NOT NULL, PRIMARY KEY(habit, valid_from));
            CREATE TABLE IF NOT EXISTS reminder(id INTEGER PRIMARY KEY AUTOINCREMENT, habit INTEGER NOT NULL REFERENCES habit ON DELETE CASCADE, time TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS entry(habit INTEGER NOT NULL REFERENCES habit ON DELETE CASCADE, day TEXT NOT NULL, amount INTEGER NOT NULL, skipped INTEGER NOT NULL, changed TEXT NOT NULL, PRIMARY KEY(habit, day));
            CREATE TABLE IF NOT EXISTS snooze(habit INTEGER PRIMARY KEY REFERENCES habit ON DELETE CASCADE, until TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS setting(key TEXT PRIMARY KEY, value TEXT NOT NULL);
            PRAGMA user_version = 1;
            """);
    }

    SqliteConnection Open() { var db = new SqliteConnection(_connection); db.Open(); return db; }

    static SqliteCommand Command(SqliteConnection db, SqliteTransaction? tx, string sql, object?[] args)
    {
        var c = db.CreateCommand();
        c.CommandText = sql;
        c.Transaction = tx;
        for (var i = 0; i < args.Length; i++) c.Parameters.AddWithValue("@" + i, args[i]);
        return c;
    }
    static int Run(SqliteConnection db, SqliteTransaction? tx, string sql, params object?[] args) { using var c = Command(db, tx, sql, args); return c.ExecuteNonQuery(); }
    static List<T> Query<T>(SqliteConnection db, SqliteTransaction? tx, string sql, Func<SqliteDataReader, T> map, params object?[] args)
    {
        using var c = Command(db, tx, sql, args);
        using var r = c.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }
    void Change(Action<SqliteConnection, SqliteTransaction> work)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        work(db, tx);
        tx.Commit();
    }

    static string D(DateOnly d) => d.ToString("yyyy-MM-dd", Inv);
    static DateOnly D(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", Inv);
    static string T(TimeOnly t) => t.ToString("HH:mm", Inv);
    static TimeOnly T(string s) => TimeOnly.ParseExact(s, "HH:mm", Inv);
    static string M(DateTime t) => t.ToString("yyyy-MM-dd'T'HH:mm:ss", Inv);
    static DateTime M(string s) => DateTime.ParseExact(s, "yyyy-MM-dd'T'HH:mm:ss", Inv);

    static List<HabitData> Load(SqliteConnection db, SqliteTransaction? tx, long? id)
    {
        var where = id is null ? "" : " WHERE habit = @0";
        object?[] args = id is null ? [] : [id];
        var schedules = Query(db, tx, "SELECT habit, valid_from, kind, days, times, goal FROM schedule" + where, r => new Schedule { HabitId = r.GetInt64(0), ValidFrom = D(r.GetString(1)), Kind = (ScheduleKind)r.GetInt32(2), Days = r.GetInt32(3), TimesPerWeek = r.GetInt32(4), Goal = r.GetInt32(5) }, args).ToLookup(x => x.HabitId);
        var reminders = Query(db, tx, "SELECT id, habit, time FROM reminder" + where, r => new Reminder { Id = r.GetInt64(0), HabitId = r.GetInt64(1), Time = T(r.GetString(2)) }, args).ToLookup(x => x.HabitId);
        var entries = Query(db, tx, "SELECT habit, day, amount, skipped FROM entry" + where, r => new Entry { HabitId = r.GetInt64(0), Day = D(r.GetString(1)), Amount = r.GetInt32(2), Skipped = r.GetBoolean(3) }, args).ToLookup(x => x.HabitId);
        return Query(db, tx, "SELECT id, name, plant, kind, unit, position, archived, created FROM habit" + where.Replace("habit =", "id =") + " ORDER BY position, id",
            r => new Habit { Id = r.GetInt64(0), Name = r.GetString(1), Plant = r.GetString(2), Kind = (HabitKind)r.GetInt32(3), Unit = r.GetString(4), Order = r.GetInt32(5), Archived = r.GetBoolean(6), Created = D(r.GetString(7)) }, args)
            .ConvertAll(h => new HabitData(h, schedules[h.Id], reminders[h.Id], entries[h.Id]));
    }

    public List<HabitData> All() { using var db = Open(); return Load(db, null, null); }
    public HabitData? Get(long id) { using var db = Open(); return Load(db, null, id).FirstOrDefault(); }

    /// <summary>Adds or changes a habit. A changed schedule or goal applies from today.</summary>
    public long Save(Habit habit, Schedule schedule, IEnumerable<TimeOnly> reminders, DateOnly today)
    {
        var id = habit.Id;
        Change((db, tx) =>
        {
            if (id == 0)
            {
                id = Query(db, tx, "INSERT INTO habit(name, plant, kind, unit, position, archived, created) VALUES(@0,@1,@2,@3,(SELECT COALESCE(MAX(position),0)+1 FROM habit),0,@4) RETURNING id",
                    r => r.GetInt64(0), habit.Name, habit.Plant, (int)habit.Kind, habit.Unit, D(today))[0];
                Put(db, tx, schedule with { HabitId = id, ValidFrom = today });
            }
            else
            {
                Run(db, tx, "UPDATE habit SET name=@1, plant=@2, kind=@3, unit=@4 WHERE id=@0", id, habit.Name, habit.Plant, (int)habit.Kind, habit.Unit);
                var current = Load(db, tx, id)[0].ScheduleOn(today);
                var wanted = schedule with { HabitId = id, ValidFrom = current.ValidFrom };
                if (wanted != current) Put(db, tx, wanted with { ValidFrom = today });
            }
            Run(db, tx, "DELETE FROM reminder WHERE habit=@0", id);
            foreach (var t in reminders.Distinct()) Run(db, tx, "INSERT INTO reminder(habit, time) VALUES(@0,@1)", id, T(t));
        });
        return id;
    }
    static void Put(SqliteConnection db, SqliteTransaction tx, Schedule s) =>
        Run(db, tx, "INSERT OR REPLACE INTO schedule(habit, valid_from, kind, days, times, goal) VALUES(@0,@1,@2,@3,@4,@5)", s.HabitId, D(s.ValidFrom), (int)s.Kind, s.Days, s.TimesPerWeek, s.Goal);

    public void Archive(long id, bool archived) => Change((db, tx) => Run(db, tx, "UPDATE habit SET archived=@1 WHERE id=@0", id, archived ? 1 : 0));
    public void Delete(long id) => Change((db, tx) => Run(db, tx, "DELETE FROM habit WHERE id=@0", id));
    public void Reorder(IEnumerable<long> ids) => Change((db, tx) => { var i = 0; foreach (var id in ids) Run(db, tx, "UPDATE habit SET position=@1 WHERE id=@0", id, ++i); });

    void Edit(long id, DateOnly day, Func<HabitData, Entry, Entry> edit) => Change((db, tx) =>
    {
        if (Load(db, tx, id).FirstOrDefault() is not { } h) return;
        var e = edit(h, h.EntryOn(day) ?? new Entry { HabitId = id, Day = day });
        if (e is { Amount: <= 0, Skipped: false }) Run(db, tx, "DELETE FROM entry WHERE habit=@0 AND day=@1", id, D(day));
        else Run(db, tx, "INSERT OR REPLACE INTO entry(habit, day, amount, skipped, changed) VALUES(@0,@1,@2,@3,@4)", id, D(day), Math.Max(0, e.Amount), e.Skipped ? 1 : 0, M(DateTime.UtcNow));
        if (e.Skipped || e.Amount >= h.ScheduleOn(day).Goal) Run(db, tx, "DELETE FROM snooze WHERE habit=@0", id);
    });

    /// <summary>The check button: one step up, or one step back when the goal was already reached.</summary>
    public void Tap(long id, DateOnly day) => Edit(id, day, (h, e) => e with { Amount = h.IsDone(day) ? e.Amount - 1 : e.Amount + 1, Skipped = false });
    /// <summary>The notification button. Never undoes, so a double tap is harmless.</summary>
    public void Advance(long id, DateOnly day) => Edit(id, day, (h, e) => h.IsDone(day) ? e : e with { Amount = e.Amount + 1, Skipped = false });
    public void SetAmount(long id, DateOnly day, int amount) => Edit(id, day, (_, e) => e with { Amount = amount, Skipped = false });
    public void Skip(long id, DateOnly day, bool skip = true) => Edit(id, day, (h, e) => h.IsDone(day) && skip ? e : e with { Skipped = skip });

    public List<Snooze> Snoozes() { using var db = Open(); return Query(db, null, "SELECT habit, until FROM snooze", r => new Snooze(r.GetInt64(0), M(r.GetString(1)))); }
    public void SetSnooze(long id, DateTime until) => Change((db, tx) => Run(db, tx, "INSERT OR REPLACE INTO snooze(habit, until) SELECT id, @1 FROM habit WHERE id=@0", id, M(until)));
    public void ClearSnoozesUntil(DateTime now) => Change((db, tx) => Run(db, tx, "DELETE FROM snooze WHERE until <= @0", M(now)));

    public string? Setting(string key) { using var db = Open(); return Query(db, null, "SELECT value FROM setting WHERE key=@0", r => r.GetString(0), key).FirstOrDefault(); }
    public void Setting(string key, string value) => Change((db, tx) => Run(db, tx, "INSERT OR REPLACE INTO setting(key, value) VALUES(@0,@1)", key, value));

    public TimeOnly Evening
    {
        get => Setting("evening") is { } s ? T(s) : new(20, 0);
        set => Setting("evening", T(value));
    }
    public DateTime? LastCheck
    {
        get => Setting("last_check") is { } s ? M(s) : null;
        set => Setting("last_check", M(value!.Value));
    }
    public DateOnly? LastExport
    {
        get => Setting("last_export") is { } s ? D(s) : null;
        set => Setting("last_export", D(value!.Value));
    }

    /// <summary>Replaces everything in one transaction, so a failed import changes nothing.</summary>
    public void Replace(IEnumerable<HabitData> habits, TimeOnly evening) => Change((db, tx) =>
    {
        Run(db, tx, "DELETE FROM habit");
        foreach (var h in habits)
        {
            var x = h.Habit;
            Run(db, tx, "INSERT INTO habit(id, name, plant, kind, unit, position, archived, created) VALUES(@0,@1,@2,@3,@4,@5,@6,@7)", x.Id, x.Name, x.Plant, (int)x.Kind, x.Unit, x.Order, x.Archived ? 1 : 0, D(x.Created));
            foreach (var s in h.Schedules) Put(db, tx, s with { HabitId = x.Id });
            foreach (var r in h.Reminders) Run(db, tx, "INSERT INTO reminder(habit, time) VALUES(@0,@1)", x.Id, T(r.Time));
            foreach (var e in h.Entries.Values) Run(db, tx, "INSERT INTO entry(habit, day, amount, skipped, changed) VALUES(@0,@1,@2,@3,@4)", x.Id, D(e.Day), e.Amount, e.Skipped ? 1 : 0, M(DateTime.UtcNow));
        }
        Run(db, tx, "INSERT OR REPLACE INTO setting(key, value) VALUES('evening', @0)", T(evening));
    });
}
