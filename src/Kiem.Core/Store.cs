using System.Globalization;

namespace Kiem.Core;

/// <summary>The only way to read or change data. How it is kept differs per host; what a tap or skip means does not.</summary>
public abstract class Store
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    const string Moment = "yyyy-MM-dd'T'HH:mm:ss";

    public abstract List<HabitData> All();
    public abstract HabitData? Get(long id);

    /// <summary>Adds or changes a habit. A changed schedule or goal applies from today.</summary>
    public abstract long Save(Habit habit, Schedule schedule, IEnumerable<TimeOnly> reminders, DateOnly today);
    public abstract void Archive(long id, bool archived);
    public abstract void Delete(long id);
    public abstract void Reorder(IEnumerable<long> ids);

    /// <summary>Changes one day. An entry that says nothing is removed, and finishing or skipping ends a snooze.</summary>
    protected abstract void Edit(long id, DateOnly day, Func<HabitData, Entry, Entry> edit);

    /// <summary>The check button: one step up, or one step back when the goal was already reached.</summary>
    public void Tap(long id, DateOnly day) => Edit(id, day, (h, e) => e with { Amount = h.IsDone(day) ? e.Amount - 1 : e.Amount + 1, Skipped = false });
    /// <summary>The notification button. Never undoes, so a double tap is harmless.</summary>
    public void Advance(long id, DateOnly day) => Edit(id, day, (h, e) => h.IsDone(day) ? e : e with { Amount = e.Amount + 1, Skipped = false });
    public void SetAmount(long id, DateOnly day, int amount) => Edit(id, day, (_, e) => e with { Amount = amount, Skipped = false });
    public void Skip(long id, DateOnly day, bool skip = true) => Edit(id, day, (h, e) => h.IsDone(day) && skip ? e : e with { Skipped = skip });

    public abstract List<Snooze> Snoozes();
    public abstract void SetSnooze(long id, DateTime until);
    public abstract void ClearSnoozesUntil(DateTime now);

    public abstract string? Setting(string key);
    public abstract void Setting(string key, string value);

    public TimeOnly Evening
    {
        get => Setting("evening") is { } s ? TimeOnly.ParseExact(s, "HH:mm", Inv) : new(20, 0);
        set => Setting("evening", value.ToString("HH:mm", Inv));
    }
    public DateTime? LastCheck
    {
        get => Setting("last_check") is { } s ? DateTime.ParseExact(s, Moment, Inv) : null;
        set => Setting("last_check", value!.Value.ToString(Moment, Inv));
    }
    public DateOnly? LastExport
    {
        get => Setting("last_export") is { } s ? DateOnly.ParseExact(s, "yyyy-MM-dd", Inv) : null;
        set => Setting("last_export", value!.Value.ToString("yyyy-MM-dd", Inv));
    }

    /// <summary>Replaces all habits in one go, so a failed import changes nothing.</summary>
    public abstract void Replace(IEnumerable<HabitData> habits, TimeOnly evening);
}
