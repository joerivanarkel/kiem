using Kiem.App.Droid;
using Kiem.Core;

namespace Kiem.App.Pages;

public sealed class StatsPage : LivePage
{
    readonly VerticalStackLayout _body = new() { Padding = new(20, 14, 20, 28), Spacing = 18 };
    int _days = 30;

    public StatsPage() : base(tab: true) => Content = new ScrollView { Content = _body };

    protected override void Draw()
    {
        var today = Garden.Today;
        var habits = Garden.Store.All().FindAll(h => !h.Habit.Archived);
        var first = habits.SelectMany(h => h.Entries.Keys.Append(h.Habit.Created)).DefaultIfEmpty(today).Min();
        var from = _days == 0 ? first : today.AddDays(1 - _days);
        var total = Statistics.Of(habits, from, today, today);
        Button Period(int days, string text) => Ui.Chip(text, _days == days, () => { _days = days; Draw(); });
        var views = new List<View> { Ui.Head(Texts.Statistics), Ui.Wrap([Period(7, Texts.Days7), Period(30, Texts.Days30), Period(365, Texts.Year), Period(0, Texts.All)]) };

        if (total.Percent is not { } percent) { views.Add(Ui.Small(Texts.NoStats)); Refill(_body, views); return; }

        var words = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { Ui.Text(Texts.OfPlanned) } };
        if (_days > 0 && Statistics.Of(habits, from.AddDays(-_days), from.AddDays(-1), today).Percent is { } before) words.Add(Ui.Small(Texts.Before(percent, before)));
        views.Add(Ui.Columns("Auto,*", Ui.Text($"{percent}%", 52, Ui.Title), words));

        var perHabit = new VerticalStackLayout { Spacing = 10, Children = { Ui.Section(Texts.PerHabit) } };
        foreach (var (h, rate) in habits.Select(h => (h, Statistics.Of(h, from, today, today))).OrderByDescending(x => x.Item2.Percent ?? -1))
        {
            var id = h.Habit.Id;
            var name = Ui.Text(h.Habit.Name, 15); name.LineBreakMode = LineBreakMode.TailTruncation;
            var share = (rate.Percent ?? 0) / 100.0;
            var bar = new Grid { ColumnSpacing = 0, ColumnDefinitions = { new(new(Math.Max(share, .001), GridUnitType.Star)), new(new(Math.Max(1 - share, .001), GridUnitType.Star)) } };
            if (share > 0) bar.Add(new BoxView { CornerRadius = 8 }.Paint(BoxView.ColorProperty, Ui.Green));
            var track = Ui.Box(bar, Ui.Soft, 8); track.HeightRequest = 16; track.VerticalOptions = LayoutOptions.Center;
            var row = Ui.Columns("96,*,46", name, track, Ui.Text(rate.Percent is { } n ? $"{n}%" : "–", 15)).OnTap(() => Navigation.PushAsync(new HabitPage(id)));
            row.MinimumHeightRequest = 32;
            perHabit.Add(row);
        }
        views.Add(perHabit);

        var week = Enumerable.Range(0, 7).Select(i => (Day: i, Statistics.Of(habits, from, today, today, i).Percent)).ToList();
        if (week.Exists(d => d.Percent is not null))
        {
            var box = new VerticalStackLayout { Spacing = 8, Children = { Ui.Section(Texts.PerWeekday), Ui.Bars(week.ConvertAll(d => (Texts.WeekdayLetter(d.Day), d.Percent, $"{Texts.Weekday(d.Day)}: {d.Percent ?? 0}%"))) } };
            // Only name a hardest day when there is one, after at least two full weeks.
            var known = week.FindAll(d => d.Percent is not null).OrderBy(d => d.Percent).ToList();
            if (known.Count > 1 && known[0].Percent < known[1].Percent && today.DayNumber - Math.Max(first.DayNumber, from.DayNumber) >= 13) box.Add(Ui.Small(Texts.Hardest(known[0].Day)));
            views.Add(box);
        }
        Refill(_body, views);
    }
}
