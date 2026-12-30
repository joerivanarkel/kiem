using Kiem.Core;
namespace Kiem.Core.Tests;

public class RulesTests
{
    static readonly DateOnly Mon = new(2026, 11, 2); // a Monday
    static HabitData H(Schedule plan, int[] done, int[]? skipped = null, DateOnly? created = null, params string[] reminders) => new(
        new Habit { Id = 1, Name = "x", Created = created ?? Mon }, [plan with { ValidFrom = created ?? Mon }],
        reminders.Select(r => new Reminder { Time = TimeOnly.Parse(r) }),
        done.Select(d => new Entry { Day = Mon.AddDays(d), Amount = plan.Goal }).Concat((skipped ?? []).Select(d => new Entry { Day = Mon.AddDays(d), Skipped = true })));
    static Progress P(HabitData h, int today) => Growth.Calculate(h, Mon.AddDays(today));
    static int[] R(int from, int to) => [.. Enumerable.Range(from, to - from + 1)];
    static readonly Schedule Daily = new(), Thrice = new() { Kind = ScheduleKind.PerWeek, TimesPerWeek = 3 };

    [Theory, InlineData("2026-12-27 02:59", "2026-12-26"), InlineData("2026-12-27 03:00", "2026-12-27"), InlineData("2026-12-27 23:59", "2026-12-27")]
    public void Day_starts_at_three(string now, string day) => Assert.Equal(DateOnly.Parse(day), Days.LogicalDay(DateTime.Parse(now)));

    [Fact] public void Open_today_is_not_a_miss() { var p = P(H(Daily, R(0, 4)), 5); Assert.Equal((5, false), (p.Streak, p.Wilted)); }
    [Fact] public void First_miss_wilts_and_resets_the_streak_but_keeps_growth() { var p = P(H(Daily, R(0, 7)), 9); Assert.Equal((0, true, 5, 8.0), (p.Streak, p.Wilted, p.Stage, p.Points)); }
    [Fact] public void Second_and_third_miss_drop_a_stage_each()
    {
        var h = H(Daily, R(0, 24));
        Assert.Equal(9, P(h, 26).Stage); Assert.Equal((8, 17.0), (P(h, 27).Stage, P(h, 27).Points)); Assert.Equal(7, P(h, 28).Stage); Assert.Equal(6, P(h, 29).Stage); Assert.Equal(0, P(h, 60).Stage);
    }
    [Theory, InlineData(89, 15, 1), InlineData(90, 16, 25), InlineData(179, 18, 1), InlineData(180, 19, null), InlineData(400, 19, null)]
    public void Long_ones_grow_into_trees(int days, int stage, int? next) { var p = P(H(Daily, R(0, days - 1)), days - 1); Assert.Equal((stage, next), (p.Stage, p.PointsToNextStage)); }
    [Fact] public void Twenty_stages_that_only_go_up() { Assert.Equal(20, Growth.Stages.Length); Assert.Equal(Growth.Stages.Distinct().Order(), Growth.Stages); Assert.Equal((45, 90), (Growth.Stages[Growth.Bloom], Growth.Stages[Growth.Tree])); }
    [Fact] public void All_seeds_look_alike() { Assert.Single(Plants.All.Select(p => Plants.Image(p, 0)).Distinct()); Assert.Equal(Plants.All.Length, Plants.All.Select(p => Plants.Image(p, 1)).Distinct().Count()); }
    static string[] Plant(int n, params Habit[] first)
    {
        List<Habit> all = [.. first];
        for (var i = 0; i < n; i++) all.Add(new() { Plant = Plants.Seed(all) });
        return [.. all.Skip(first.Length).Select(h => h.Plant)];
    }
    [Fact] public void No_plant_comes_twice_while_another_is_missing()
    {
        for (var i = 0; i < 50; i++)
        {
            var kinds = Plant(Plants.All.Length * 2);
            Assert.Equal(Plants.All.Order(), kinds.Take(Plants.All.Length).Order());
            Assert.Equal(Plants.All.Order(), kinds.Skip(Plants.All.Length).Order());
        }
        Assert.True(Enumerable.Range(0, 200).Select(_ => Plant(1)[0]).Distinct().Count() > 5); // and still a surprise
    }
    [Fact] public void A_double_is_rather_of_an_archived_plant() => Assert.Equal(["cactus"], Plant(1, [.. Plants.All.Select(p => new Habit { Plant = p, Archived = p == "cactus" })]));
    [Fact] public void One_check_off_revives() { var p = P(H(Daily, [.. R(0, 7), 9]), 9); Assert.Equal((1, false), (p.Streak, p.Wilted)); }
    [Fact] public void Separate_misses_do_not_drop_a_stage() => Assert.Equal(8, P(H(Daily, [.. R(0, 6), 8]), 10).Points);
    [Fact] public void Skip_is_neutral() { var p = P(H(Daily, [0, 1, 3], [2]), 3); Assert.Equal((3, 3.0, false), (p.Streak, p.Points, p.Wilted)); }
    [Fact] public void Matches_the_mockup()
    {   // 1 Nov to 26 Dec, missed 4 Nov and 8-9 Dec, skipped 19 Dec
        int[] off = [2, 36, 37, 47];
        var p = P(H(Daily, [.. R(-1, 54).Except(off)], [47], new(2026, 11, 1)), 55);
        Assert.Equal((16, 33, 52, 11, 1), (p.Streak, p.LongestStreak, p.TimesDone, p.Stage, p.PointsToNextStage!.Value));
    }
    [Fact] public void Partial_count_is_a_miss()
    {
        var h = new HabitData(new Habit { Created = Mon }, [new Schedule { ValidFrom = Mon, Goal = 8 }], [], [new Entry { Day = Mon, Amount = 5 }]);
        Assert.True(P(h, 1).Wilted); Assert.Equal(DayState.Partial, Growth.StateOf(h, Mon, Mon.AddDays(1)));
    }
    [Fact] public void Unplanned_weekdays_are_neutral() { var p = P(H(new() { Kind = ScheduleKind.Weekdays, Days = 0b0010101 }, [0, 2, 4]), 7); Assert.Equal((3, 7.0, false), (p.Streak, Math.Round(p.Points, 6), p.Wilted)); }

    [Fact] public void Weekly_streak_counts_weeks() { var p = P(H(Thrice, [0, 2, 4, 7, 8, 9]), 10); Assert.Equal((2, 14.0, true), (p.Streak, Math.Round(p.Points, 6), p.StreakInWeeks)); Assert.Equal(7, p.Stage); }
    [Fact] public void Weekly_miss_is_decided_after_sunday() { var h = H(Thrice, [0, 2]); Assert.False(P(h, 6).Wilted); Assert.True(P(h, 7).Wilted); }
    [Fact] public void Weekly_extra_times_give_no_extra_points() => Assert.Equal(7, P(H(Thrice, R(0, 6)), 6).Points, 6);
    [Fact] public void Weekly_first_partial_week_is_not_punished() => Assert.False(P(H(Thrice, [], null, Mon.AddDays(3)), 7).Wilted);
    [Fact] public void Weekly_hides_after_target_but_stays_visible_the_day_itself()
    {
        var h = H(Thrice, [0, 1, 2]);
        Assert.True(Growth.IsShownOn(h, Mon.AddDays(2))); Assert.False(Growth.IsShownOn(h, Mon.AddDays(3))); Assert.True(Growth.IsShownOn(h, Mon.AddDays(7)));
    }
    [Fact] public void Old_days_keep_their_own_goal()
    {
        var h = new HabitData(new Habit { Created = Mon }, [new Schedule { ValidFrom = Mon, Goal = 2 }, new Schedule { ValidFrom = Mon.AddDays(1), Goal = 8 }], [], [new Entry { Day = Mon, Amount = 2 }, new Entry { Day = Mon.AddDays(1), Amount = 2 }]);
        Assert.True(h.IsDone(Mon)); Assert.False(h.IsDone(Mon.AddDays(1)));
    }
    [Fact] public void Entry_before_creation_adds_no_misses() { var p = P(H(Daily, [0, 10], null, Mon.AddDays(10)), 10); Assert.Equal((2, false), (p.Streak, p.Wilted)); }

    [Fact] public void Rate_ignores_skips_and_open_today() => Assert.Equal(new Rate(3, 4), Statistics.Of(H(Daily, [0, 1, 3], [4]), Mon, Mon.AddDays(5), Mon.AddDays(5)));
    [Fact] public void Rate_of_weekly_habit() => Assert.Equal(new Rate(3, 4), Statistics.Of(H(Thrice, [0, 2, 7]), Mon, Mon.AddDays(8), Mon.AddDays(8)));
    [Fact] public void Rate_per_weekday() => Assert.Equal(new Rate(1, 2), Statistics.Of(H(Daily, [0, 1, 3]), Mon, Mon.AddDays(9), Mon.AddDays(9), 1));

    static DateTime At(int day, string t) => Mon.AddDays(day).ToDateTime(TimeOnly.Parse(t));
    [Fact] public void Wakes_for_the_next_open_reminder()
    {
        var h = H(Daily, [0], null, null, "10:00", "18:00");
        Assert.Equal(At(1, "03:00"), ReminderPlan.NextWake([h], [], At(0, "09:00")));
        Assert.Equal(At(1, "10:00"), ReminderPlan.NextWake([h], [], At(1, "03:00")));
        Assert.Equal(At(1, "18:00"), ReminderPlan.NextWake([h], [], At(1, "10:00")));
        Assert.Equal(At(1, "10:40"), ReminderPlan.NextWake([h], [new(1, At(1, "10:40"))], At(1, "10:10")));
    }
    [Fact] public void Late_wake_up_still_reminds_once_unless_done()
    {
        var h = H(Daily, [0], null, null, "10:00", "14:00");
        Assert.Single(ReminderPlan.Due([h], [], At(1, "09:00"), At(1, "15:00")));
        Assert.Empty(ReminderPlan.Due([h], [], At(0, "09:00"), At(0, "15:00")));
        Assert.Empty(ReminderPlan.Due([h], [], At(1, "15:00"), At(1, "16:00")));
        Assert.Empty(ReminderPlan.Due([h], [], At(1, "13:00"), At(2, "04:00")));
    }
    [Fact] public void Reminder_after_midnight_belongs_to_the_evening()
    {
        var h = H(Daily, [0], null, null, "00:30");
        Assert.Equal(At(2, "00:30"), ReminderPlan.NextWake([h], [], At(1, "20:00")));
        Assert.Empty(ReminderPlan.Due([h], [], At(1, "00:00"), At(1, "00:31")));
        Assert.Single(ReminderPlan.Due([h], [], At(2, "00:00"), At(2, "00:31")));
    }
    [Fact] public void Snooze_never_passes_the_end_of_the_day()
    {
        var evening = new TimeOnly(20, 0);
        Assert.Equal(3, ReminderPlan.SnoozeChoices(At(0, "14:00"), evening).Count);
        Assert.Equal([SnoozeChoice.Minutes15, SnoozeChoice.Hour], ReminderPlan.SnoozeChoices(At(0, "21:00"), evening).Select(c => c.Choice));
        Assert.Equal([SnoozeChoice.Minutes15], ReminderPlan.SnoozeChoices(At(1, "02:30"), evening).Select(c => c.Choice));
    }
    [Fact] public void Skipped_clock_time_moves_an_hour()
    {
        var ams = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");
        Assert.Equal(new DateTime(2026, 3, 29, 1, 30, 0), Days.ToUtc(new(2026, 3, 29, 2, 30, 0), ams));
        Assert.Equal(new DateTime(2026, 7, 1, 8, 0, 0), Days.ToUtc(new(2026, 7, 1, 10, 0, 0), ams));
    }
}
