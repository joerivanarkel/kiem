namespace Kiem.Core;

/// <summary>Streak and plant of a habit. Always calculated from the history, never stored.</summary>
public sealed record Progress(double Points, bool Wilted, int Streak, int LongestStreak, int TimesDone, bool StreakInWeeks)
{
    public int Stage => Growth.StageOf(Points);
    public int? PointsToNextStage => Stage == Growth.Stages.Length - 1 ? null : (int)Math.Ceiling(Growth.Stages[Stage + 1] - Points - Growth.Epsilon);
}

public static class Growth
{
    internal const double Epsilon = 1e-6;
    /// <summary>Points at which each stage begins: a seed, sprouts from 1, a young plant from 7, buds from 21, bloom from 45, a tree from 90 and a grand old one at 180.</summary>
    public static readonly int[] Stages = [0, 1, 2, 3, 5, 7, 10, 14, 17, 21, 28, 36, 45, 55, 66, 78, 90, 115, 145, 180];
    /// <summary>The stages at which a plant blooms and becomes a tree.</summary>
    public const int Bloom = 12, Tree = 16;

    public static int StageOf(double points) => Array.FindLastIndex(Stages, s => points + Epsilon >= s);

    public static Progress Calculate(HabitData data, DateOnly today)
    {
        double points = 0;
        int misses = 0, streak = 0, longest = 0, times = 0;
        var weekly = false;
        var created = data.Habit.Created;
        var first = data.Entries.Keys.Append(created).Min();
        DateOnly weeklySince = default;

        void Hit() => longest = Math.Max(longest, ++streak);
        void Miss()
        {
            streak = 0;
            if (++misses >= 2) points = Stages[Math.Max(0, StageOf(points) - 1)];
        }

        for (var day = first; day <= today; day = day.AddDays(1))
        {
            var plan = data.ScheduleOn(day);
            var done = data.IsDone(day);
            if (done) times++;

            var isWeekly = plan.Kind == ScheduleKind.PerWeek;
            if (day == first || isWeekly != weekly)
            {
                if (day != first) streak = isWeekly ? streak / 7 : streak * 7;
                longest = day == first ? 0 : isWeekly ? longest / 7 : longest * 7;
                weekly = isWeekly;
                weeklySince = day;
            }

            if (!isWeekly)
            {
                if (!plan.IsPlannedOn(day)) continue;
                if (done) { points += plan.PointsPerDone; misses = 0; Hit(); }
                else if (!data.IsSkipped(day) && day < today && day >= created) Miss();
                continue;
            }

            if (done)
            {
                misses = 0;
                var nth = data.DoneInWeek(day, before: true) + 1;
                if (nth <= plan.TimesPerWeek) points += plan.PointsPerDone;
                if (nth == plan.TimesPerWeek) Hit();
            }
            // Only a full week can be missed, so a habit started on Thursday is not punished on Sunday.
            var monday = day.Monday();
            if (day.WeekIndex() == 6 && day < today && monday >= created && monday >= weeklySince && data.DoneInWeek(day) < plan.TimesPerWeek) Miss();
        }
        return new(points, misses > 0, streak, longest, times, weekly);
    }

    public static DayState StateOf(HabitData data, DateOnly day, DateOnly today)
    {
        if (data.IsDone(day)) return DayState.Done;
        if (data.IsSkipped(day)) return DayState.Skipped;
        if (data.EntryOn(day)?.Amount > 0) return DayState.Partial;
        var plan = data.ScheduleOn(day);
        return day < today && day >= data.Habit.Created && plan.Kind != ScheduleKind.PerWeek && plan.IsPlannedOn(day) ? DayState.Missed : DayState.None;
    }

    /// <summary>Whether a habit belongs in the list of a day. A weekly habit leaves once its target was met on earlier days.</summary>
    public static bool IsShownOn(HabitData data, DateOnly day)
    {
        if (data.Habit.Archived) return false;
        var plan = data.ScheduleOn(day);
        return plan.Kind == ScheduleKind.PerWeek
            ? data.EntryOn(day) is not null || data.DoneInWeek(day, before: true) < plan.TimesPerWeek
            : plan.IsPlannedOn(day) || data.EntryOn(day)?.Amount > 0;
    }
}
