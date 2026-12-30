using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kiem.Core;

public sealed record SavedGarden(List<BackupHabit> Habits, List<Snooze> Snoozes, Dictionary<string, string> Settings, long LastId);

[JsonSourceGenerationOptions(UseStringEnumConverter = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SavedGarden))]
partial class SavedJson : JsonSerializerContext;

/// <summary>
/// Keeps everything as one JSON text in a place the host provides, such as the browser's localStorage.
/// The text is read again before every use, so two open tabs don't overwrite each other's changes.
/// </summary>
public sealed class JsonStore(Func<string?> load, Action<string> save, Action<string>? damaged = null) : Store
{
    static readonly SavedGarden Nothing = new([], [], [], 0);
    string? _text;
    SavedGarden _saved = Nothing;
    List<HabitData> _all = [];

    SavedGarden Read()
    {
        var text = load();
        if (text == _text) return _saved;
        var saved = Nothing;
        if (text is not null)
            try
            {
                saved = JsonSerializer.Deserialize(text, SavedJson.Default.SavedGarden) is { Habits: not null, Snoozes: not null, Settings: not null } s ? s : throw new JsonException();
                _all = Build(saved);
            }
            catch (Exception e) when (e is JsonException or ArgumentException or NullReferenceException or InvalidOperationException)
            {
                // Hand the unreadable text over before anything can be written over it.
                damaged?.Invoke(text);
                saved = Nothing;
            }
        if (ReferenceEquals(saved, Nothing)) _all = [];
        _text = text;
        return _saved = saved;
    }

    static List<HabitData> Build(SavedGarden s) => [.. s.Habits.OrderBy(h => h.Habit.Order).ThenBy(h => h.Habit.Id).Select(h =>
        h.Schedules.Count == 0 ? throw new JsonException() : new HabitData(h.Habit, h.Schedules, h.Reminders.Select(t => new Reminder { HabitId = h.Habit.Id, Time = t }), h.Entries))];

    void Write(SavedGarden next)
    {
        var all = Build(next);
        var text = JsonSerializer.Serialize(next, SavedJson.Default.SavedGarden);
        save(text); // may fail when storage is full; then nothing has changed here either
        (_text, _saved, _all) = (text, next, all);
    }

    void Update(long id, Func<BackupHabit, BackupHabit> change)
    {
        var s = Read();
        if (s.Habits.Exists(h => h.Habit.Id == id)) Write(s with { Habits = s.Habits.ConvertAll(h => h.Habit.Id == id ? change(h) : h) });
    }

    public override List<HabitData> All() { Read(); return [.. _all]; }
    public override HabitData? Get(long id) { Read(); return _all.Find(h => h.Habit.Id == id); }

    public override long Save(Habit habit, Schedule schedule, IEnumerable<TimeOnly> reminders, DateOnly today)
    {
        var s = Read();
        List<TimeOnly> times = [.. reminders.Distinct()];
        if (habit.Id == 0)
        {
            var id = s.LastId + 1;
            var added = habit with { Id = id, Archived = false, Created = today, Order = s.Habits.Select(h => h.Habit.Order).DefaultIfEmpty(0).Max() + 1 };
            Write(s with { LastId = id, Habits = [.. s.Habits, new(added, [schedule with { HabitId = id, ValidFrom = today }], times, [])] });
            return id;
        }
        var current = Get(habit.Id)!.ScheduleOn(today);
        var wanted = schedule with { HabitId = habit.Id, ValidFrom = current.ValidFrom };
        Update(habit.Id, h => h with
        {
            Habit = h.Habit with { Name = habit.Name, Plant = habit.Plant, Kind = habit.Kind, Unit = habit.Unit },
            Schedules = wanted == current ? h.Schedules : [.. h.Schedules.Where(x => x.ValidFrom != today), wanted with { ValidFrom = today }],
            Reminders = times,
        });
        return habit.Id;
    }

    public override void Archive(long id, bool archived) => Update(id, h => h with { Habit = h.Habit with { Archived = archived } });
    public override void Delete(long id) { var s = Read(); Write(s with { Habits = s.Habits.FindAll(h => h.Habit.Id != id), Snoozes = s.Snoozes.FindAll(x => x.HabitId != id) }); }
    public override void Reorder(IEnumerable<long> ids)
    {
        var s = Read();
        var order = ids.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i + 1);
        Write(s with { Habits = s.Habits.ConvertAll(h => order.TryGetValue(h.Habit.Id, out var n) ? h with { Habit = h.Habit with { Order = n } } : h) });
    }

    protected override void Edit(long id, DateOnly day, Func<HabitData, Entry, Entry> edit)
    {
        if (Get(id) is not { } h) return;
        var e = edit(h, h.EntryOn(day) ?? new Entry { HabitId = id, Day = day });
        var entries = h.Entries.Values.Where(x => x.Day != day);
        if (e is not { Amount: <= 0, Skipped: false }) entries = entries.Append(e with { Amount = Math.Max(0, e.Amount) });
        List<Entry> kept = [.. entries.OrderBy(x => x.Day)];
        var s = Read();
        Write(s with
        {
            Habits = s.Habits.ConvertAll(x => x.Habit.Id == id ? x with { Entries = kept } : x),
            Snoozes = e.Skipped || e.Amount >= h.ScheduleOn(day).Goal ? s.Snoozes.FindAll(x => x.HabitId != id) : s.Snoozes,
        });
    }

    public override List<Snooze> Snoozes() => [.. Read().Snoozes];
    public override void SetSnooze(long id, DateTime until)
    {
        if (Get(id) is null) return;
        var s = Read();
        Write(s with { Snoozes = [.. s.Snoozes.Where(x => x.HabitId != id), new(id, until)] });
    }
    public override void ClearSnoozesUntil(DateTime now) { var s = Read(); if (s.Snoozes.Exists(x => x.Until <= now)) Write(s with { Snoozes = s.Snoozes.FindAll(x => x.Until > now) }); }

    public override string? Setting(string key) => Read().Settings.GetValueOrDefault(key);
    public override void Setting(string key, string value) { var s = Read(); Write(s with { Settings = new(s.Settings) { [key] = value } }); }

    public override void Replace(IEnumerable<HabitData> habits, TimeOnly evening)
    {
        var s = Read();
        List<BackupHabit> all = [.. habits.Select(h => new BackupHabit(h.Habit,
            [.. h.Schedules.Select(x => x with { HabitId = h.Habit.Id })], [.. h.Reminders.Select(r => r.Time)], [.. h.Entries.Values.OrderBy(e => e.Day).Select(e => e with { HabitId = h.Habit.Id })]))];
        Write(new(all, [], new(s.Settings) { ["evening"] = evening.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) }, all.Select(h => h.Habit.Id).Append(s.LastId).Max()));
    }
}
