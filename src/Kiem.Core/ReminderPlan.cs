namespace Kiem.Core;

/// <summary>Decides when to wake up and what to remind of. All times are local clock times.</summary>
public static class ReminderPlan
{
    static bool IsOpen(HabitData h, DateOnly day) => Growth.IsShownOn(h, day) && !h.IsDone(day) && !h.IsSkipped(day);

    /// <summary>The next moment something happens: a reminder, a snooze that ends, or a new day.</summary>
    public static DateTime NextWake(IEnumerable<HabitData> habits, IEnumerable<Snooze> snoozes, DateTime now)
    {
        var today = Days.LogicalDay(now);
        var next = Days.StartOf(today.AddDays(1));
        foreach (var s in snoozes) if (s.Until > now && s.Until < next) next = s.Until;
        foreach (var h in habits.Where(h => IsOpen(h, today)))
            foreach (var r in h.Reminders)
                if (Days.At(today, r.Time) is var at && at > now && at < next) next = at;
        return next;
    }

    /// <summary>Habits to remind of now: reminders and snoozes since the last check, as long as they are still open today.</summary>
    public static IReadOnlyList<HabitData> Due(IEnumerable<HabitData> habits, IReadOnlyCollection<Snooze> snoozes, DateTime lastCheck, DateTime now)
    {
        var today = Days.LogicalDay(now);
        bool InWindow(DateTime t) => t > lastCheck && t <= now && Days.LogicalDay(t) == today;
        return [.. habits.Where(h => IsOpen(h, today) &&
            (h.Reminders.Any(r => InWindow(Days.At(today, r.Time))) || snoozes.Any(s => s.HabitId == h.Habit.Id && InWindow(s.Until))))];
    }

    /// <summary>Snooze choices that still end today.</summary>
    public static IReadOnlyList<(SnoozeChoice Choice, DateTime Until)> SnoozeChoices(DateTime now, TimeOnly evening)
    {
        var today = Days.LogicalDay(now);
        return [.. new[] { (SnoozeChoice.Minutes15, now.AddMinutes(15)), (SnoozeChoice.Hour, now.AddHours(1)), (SnoozeChoice.Evening, Days.At(today, evening)) }
            .Where(c => c.Item2 > now && Days.LogicalDay(c.Item2) == today)];
    }
}

public enum SnoozeChoice { Minutes15, Hour, Evening }
