namespace Kiem.Core;

public enum HabitKind { Check, Count }
public enum ScheduleKind { Daily, Weekdays, PerWeek }
public enum DayState { None, Done, Partial, Skipped, Missed }

public static class Plants
{
    public static readonly string[] All = ["fern", "lavender", "tulip", "sunflower", "poppy", "daisy", "star", "lollipop", "pinwheel", "cloud", "lantern", "cactus", "mushroom", "flytrap", "strawberry"];

    /// <summary>
    /// What a new seed will turn out to be: a surprise, but never a kind that is already there while another isn't.
    /// With more habits than kinds it is one of the rarest, and rather a double of an archived plant than of one in the garden.
    /// </summary>
    public static string Seed(IEnumerable<Habit> habits)
    {
        var all = habits.ToLookup(h => h.Plant);
        var rarest = All.GroupBy(p => (all[p].Count(h => !h.Archived), all[p].Count())).MinBy(g => g.Key)!;
        return Random.Shared.GetItems(rarest.ToArray(), 1)[0];
    }

    /// <summary>The name of the drawing that shows how a habit is doing.</summary>
    public static string Image(HabitData h, DateOnly today) { var p = Growth.Calculate(h, today); return Image(h.Habit.Plant, p.Stage, p.Wilted); }
    /// <summary>All seeds look alike, so nobody knows yet what it will be.</summary>
    public static string Image(string plant, int stage, bool wilted = false) => $"plant_{(stage == 0 ? "seed" : plant)}_{stage}{(wilted && stage > 0 ? "_wilted" : "")}";
}

public sealed record Habit
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    public string Plant { get; init; } = Plants.All[0];
    public HabitKind Kind { get; init; }
    public string Unit { get; init; } = "";
    public int Order { get; init; }
    public bool Archived { get; init; }
    public DateOnly Created { get; init; }
}

/// <summary>What was planned from <see cref="ValidFrom"/> on. Older versions are kept, so history is judged by its own rules.</summary>
public sealed record Schedule
{
    public long HabitId { get; init; }
    public DateOnly ValidFrom { get; init; }
    public ScheduleKind Kind { get; init; }
    /// <summary>Bit 0 is Monday, bit 6 is Sunday. Only used by <see cref="ScheduleKind.Weekdays"/>.</summary>
    public int Days { get; init; } = 127;
    public int TimesPerWeek { get; init; } = 3;
    public int Goal { get; init; } = 1;

    public bool IsPlannedOn(DateOnly day) => Kind != ScheduleKind.Weekdays || (Days & 1 << day.WeekIndex()) != 0;

    /// <summary>A perfect week is worth 7 points on every schedule.</summary>
    public double PointsPerDone => Kind switch
    {
        ScheduleKind.Weekdays => 7.0 / Math.Max(1, System.Numerics.BitOperations.PopCount((uint)Days & 127)),
        ScheduleKind.PerWeek => 7.0 / Math.Max(1, TimesPerWeek),
        _ => 1,
    };
}

public sealed record Reminder
{
    public long Id { get; init; }
    public long HabitId { get; init; }
    public TimeOnly Time { get; init; }
}

public sealed record Entry
{
    public long HabitId { get; init; }
    public DateOnly Day { get; init; }
    public int Amount { get; init; }
    public bool Skipped { get; init; }
}

public sealed record Snooze(long HabitId, DateTime Until);

/// <summary>A habit with everything needed to judge it.</summary>
public sealed class HabitData(Habit habit, IEnumerable<Schedule> schedules, IEnumerable<Reminder> reminders, IEnumerable<Entry> entries)
{
    public Habit Habit { get; } = habit;
    public IReadOnlyList<Schedule> Schedules { get; } = [.. schedules.OrderBy(s => s.ValidFrom)];
    public IReadOnlyList<Reminder> Reminders { get; } = [.. reminders.OrderBy(r => r.Time)];
    public IReadOnlyDictionary<DateOnly, Entry> Entries { get; } = entries.ToDictionary(e => e.Day);

    public Schedule ScheduleOn(DateOnly day) => Schedules.LastOrDefault(s => s.ValidFrom <= day) ?? Schedules[0];
    public Entry? EntryOn(DateOnly day) => Entries.GetValueOrDefault(day);
    public bool IsDone(DateOnly day) => EntryOn(day) is { } e && e.Amount >= ScheduleOn(day).Goal;
    public bool IsSkipped(DateOnly day) => EntryOn(day)?.Skipped == true && !IsDone(day);
    public int DoneInWeek(DateOnly day, bool before = false) =>
        Enumerable.Range(0, before ? day.WeekIndex() : 7).Count(i => IsDone(day.Monday().AddDays(i)));
}

public static class Days
{
    /// <summary>A new day starts at 03:00.</summary>
    public const int StartHour = 3;

    public static DateOnly LogicalDay(DateTime local) => DateOnly.FromDateTime(local.AddHours(-StartHour));
    public static DateTime StartOf(DateOnly day) => day.ToDateTime(new TimeOnly(StartHour, 0));
    public static int WeekIndex(this DateOnly day) => ((int)day.DayOfWeek + 6) % 7;
    public static DateOnly Monday(this DateOnly day) => day.AddDays(-day.WeekIndex());

    /// <summary>The moment a clock time falls on a logical day: 01:30 belongs to the night after.</summary>
    public static DateTime At(DateOnly day, TimeOnly time) => (time.Hour < StartHour ? day.AddDays(1) : day).ToDateTime(time);

    /// <summary>Converts to UTC, moving times that a clock change skips one hour ahead.</summary>
    public static DateTime ToUtc(DateTime local, TimeZoneInfo zone)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(zone.IsInvalidTime(local) ? local.AddHours(1) : local, zone);
    }
}
