using Kiem.App.Droid;
using Kiem.Core;

namespace Kiem.App.Pages;

public sealed class HabitPage : LivePage
{
    readonly long _id;
    readonly VerticalStackLayout _body = new() { Padding = new(20, 4, 20, 28), Spacing = 18 };
    DateOnly _month = Garden.Today;

    public HabitPage(long id) : base(tab: false)
    {
        _id = id;
        ToolbarItems.Add(new ToolbarItem { Text = Texts.Edit, Command = new Command(() => Navigation.PushAsync(new EditPage(_id))) });
        Content = new ScrollView { Content = _body };
    }

    protected override void Draw()
    {
        if (Garden.Store.Get(_id) is not { } h) { Navigation.PopAsync(); return; }
        var today = Garden.Today;
        var p = Growth.Calculate(h, today);
        var plan = h.ScheduleOn(today);
        var times = string.Join(", ", h.Reminders.Select(r => r.Time.ToString("HH:mm")));
        var weeks = Enumerable.Range(0, 8).Select(i => today.Monday().AddDays(7 * (i - 7))).Select(m =>
        {
            var percent = Statistics.Of(h, m, m.AddDays(6), today).Percent;
            var week = System.Globalization.ISOWeek.GetWeekOfYear(m.ToDateTime(default)).ToString();
            return (week, percent, $"{week}: {percent ?? 0}%");
        }).ToList();

        var views = new List<View>
        {
            Ui.Columns("*,Auto", new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 3, Children = { Ui.Head(h.Habit.Name), Ui.Small(times == "" ? Texts.Plan(plan) : $"{Texts.Plan(plan)}, {times}"), Ui.Small(Texts.Stage(p)) } }, Ui.Plant(Garden.Image(h, today), 124)),
            Ui.Columns("*,*,*", Number(p.Streak, Texts.StreakUnit(p)), Number(p.LongestStreak, Texts.Longest), Number(p.TimesDone, Texts.TimesDone)),
            Calendar(h, today),
            new VerticalStackLayout { Spacing = 8, Children = { Ui.Section(Texts.DonePerWeek), Ui.Bars(weeks) } },
        };
        if (h.Habit.Kind == HabitKind.Count && Statistics.AverageAmount(h, today.AddDays(-29)) is { } average) views.Add(Ui.Small(Texts.Average(average, h.Habit.Unit)));
        if (Growth.IsShownOn(h, today) && !h.IsDone(today)) views.Add(Ui.Button(h.IsSkipped(today) ? Texts.UndoSkip : Texts.SkipToday, () => Change(s => s.Skip(_id, today, !h.IsSkipped(today))), primary: false));
        Refill(_body, views);
    }

    static VerticalStackLayout Number(int n, string label) => new() { Children = { Ui.Text(n.ToString(), 30, Ui.Title), Ui.Small(label) } };

    VerticalStackLayout Calendar(HabitData h, DateOnly today)
    {
        var first = new DateOnly(_month.Year, _month.Month, 1);
        Button Arrow(string text, int step, bool on)
        {
            var b = Ui.Chip(text, false, () => { _month = first.AddMonths(step); Draw(); }).Says(Texts.Month(first.AddMonths(step)));
            b.BorderWidth = 0; b.FontSize = 22; b.IsEnabled = on; b.Opacity = on ? 1 : .3; b.WidthRequest = 44; b.Padding = 0;
            return b;
        }
        var grid = new Grid { ColumnSpacing = 4, RowSpacing = 4 };
        for (var i = 0; i < 7; i++)
        {
            grid.ColumnDefinitions.Add(new(GridLength.Star));
            var l = Ui.Small(Texts.WeekdayLetter(i)); l.HorizontalOptions = LayoutOptions.Center;
            grid.Add(l, i);
        }
        grid.RowDefinitions.Add(new(GridLength.Auto));
        for (var day = first; day.Month == first.Month; day = day.AddDays(1))
        {
            var row = (day.Day - 1 + first.WeekIndex()) / 7 + 1;
            if (grid.RowDefinitions.Count <= row) grid.RowDefinitions.Add(new(GridLength.Auto));
            var (d, state) = (day, Growth.StateOf(h, day, today));
            var ringed = state is DayState.Skipped or DayState.Partial;
            var b = new Button { Text = day.Day.ToString(), FontFamily = Ui.Body, FontSize = 14, HeightRequest = 40, WidthRequest = 40, CornerRadius = 20, Padding = 0, MinimumHeightRequest = 0, MinimumWidthRequest = 0, HorizontalOptions = LayoutOptions.Center, IsEnabled = day <= today }
                .Paint(BackgroundColorProperty, state switch { DayState.Done => Ui.Green, DayState.Missed => Ui.Miss, DayState.Partial => Ui.Soft, _ => Ui.Clear })
                .Paint(Button.TextColorProperty, state switch { DayState.Done => Ui.OnGreen, DayState.Missed => Ui.OnMiss, _ => day > today ? Ui.Mute : day == today && ringed ? Ui.Accent : Ui.Ink })
                .Paint(Button.BorderColorProperty, day == today && !ringed ? Ui.Accent : Ui.Green).Says($"{Texts.LongDate(day)} {Texts.State(state)}");
            b.BorderWidth = day == today || ringed ? 2 : 0;
            b.Clicked += (_, _) => Correct(h, d);
            grid.Add(b, day.WeekIndex(), row);
        }
        return new() { Spacing = 6, Children = { Ui.Columns("*,Auto,Auto", Ui.Section(Texts.Month(first)), Arrow("‹", -1, true), Arrow("›", 1, first.AddMonths(1) <= today)), grid, Ui.Small(Texts.TapDay) } };
    }

    async void Correct(HabitData h, DateOnly day)
    {
        var counts = h.ScheduleOn(day).Goal > 1;
        var pick = await DisplayActionSheetAsync(Texts.LongDate(day), Texts.Cancel, null, counts ? [Texts.ChangeAmount, Texts.NotDone, Texts.Skipped] : [Texts.Done, Texts.NotDone, Texts.Skipped]);
        if (pick == Texts.Done) Change(s => s.SetAmount(_id, day, 1));
        else if (pick == Texts.NotDone) Change(s => s.SetAmount(_id, day, 0));
        else if (pick == Texts.Skipped) Change(s => { s.SetAmount(_id, day, 0); s.Skip(_id, day); });
        else if (pick == Texts.ChangeAmount && int.TryParse(await DisplayPromptAsync(h.Habit.Name, Texts.HowMany, Texts.Save, Texts.Cancel, keyboard: Keyboard.Numeric, maxLength: 4, initialValue: (h.EntryOn(day)?.Amount ?? 0).ToString()), out var n))
            Change(s => s.SetAmount(_id, day, n));
    }
}
