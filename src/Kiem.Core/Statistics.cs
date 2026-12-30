namespace Kiem.Core;

public readonly record struct Rate(int Done, int Planned)
{
    public int? Percent => Planned == 0 ? null : (int)Math.Round(100.0 * Done / Planned);
    public static Rate operator +(Rate a, Rate b) => new(a.Done + b.Done, a.Planned + b.Planned);
}

public static class Statistics
{
    /// <summary>
    /// Done versus planned. Skipped days don't count, and today only counts once it is done.
    /// A weekly habit counts its target in the week that ends inside the period.
    /// </summary>
    public static Rate Of(HabitData data, DateOnly from, DateOnly to, DateOnly today, int? weekday = null)
    {
        int done = 0, planned = 0;
        if (from < data.Habit.Created) from = data.Entries.Keys.Append(data.Habit.Created).Min() is var f && f > from ? f : from;
        if (to > today) to = today;
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var plan = data.ScheduleOn(day);
            if (plan.Kind == ScheduleKind.PerWeek)
            {
                if (weekday is not null) continue;
                var ended = day.WeekIndex() == 6 && day < today;
                if (!ended && day != today) continue;
                var n = Math.Min(data.DoneInWeek(day), plan.TimesPerWeek);
                done += n;
                planned += ended && day.Monday() >= data.Habit.Created ? plan.TimesPerWeek : n;
                continue;
            }
            if (weekday is { } w && w != day.WeekIndex() || !plan.IsPlannedOn(day)) continue;
            if (data.IsDone(day)) { done++; planned++; }
            else if (!data.IsSkipped(day) && day < today && day >= data.Habit.Created) planned++;
        }
        return new(done, planned);
    }

    public static Rate Of(IEnumerable<HabitData> all, DateOnly from, DateOnly to, DateOnly today, int? weekday = null) =>
        all.Aggregate(new Rate(), (sum, h) => sum + Of(h, from, to, today, weekday));

    /// <summary>Average amount per day with something logged, for count habits.</summary>
    public static double? AverageAmount(HabitData data, DateOnly from)
    {
        var amounts = data.Entries.Values.Where(e => e.Day >= from && e.Amount > 0).Select(e => e.Amount).ToList();
        return amounts.Count == 0 ? null : amounts.Average();
    }
}
