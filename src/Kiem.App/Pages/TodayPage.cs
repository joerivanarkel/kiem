using Kiem.App.Droid;
using Kiem.Core;

namespace Kiem.App.Pages;

public sealed class TodayPage : LivePage
{
    readonly Label _date = Ui.Head(""), _left = Ui.Small("");
    readonly Grid _bed = new() { ColumnSpacing = 0, Padding = new(8, 0, 8, 14), VerticalOptions = LayoutOptions.End, HeightRequest = 150 };
    readonly VerticalStackLayout _list = new() { Padding = new(20, 6, 20, 20) };
    long _tapped;

    public TodayPage() : base(tab: true)
    {
        var add = Ui.Button("+", Add).Says(Texts.Add);
        add.WidthRequest = 48; add.HeightRequest = 48; add.CornerRadius = 24; add.Padding = 0; add.FontSize = 24;
        var header = Ui.Columns("*,Auto", new VerticalStackLayout { Children = { _date, _left } }, add);
        header.Padding = new(20, 14, 20, 12);
        var sky = new Image { Aspect = Aspect.Fill };
        sky.SetAppTheme(Image.SourceProperty, (ImageSource)"scene_day.png", (ImageSource)"scene_night.png");
        var scene = new Grid { HeightRequest = 180, IsClippedToBounds = true, Children = { sky, _bed } };
        AutomationProperties.SetIsInAccessibleTree(scene, false);
        Content = new Grid
        {
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star) },
            Children = { header, scene.In(0, 1), new ScrollView { Content = _list }.In(0, 2) },
        };
        MainActivity.OpenRequested += () => MainThread.BeginInvokeOnMainThread(OpenRequested);
    }

    void Add() => Navigation.PushAsync(new EditPage(null));
    async void OpenRequested()
    {
        if (MainActivity.OpenHabit is not (> 0 and var id)) return;
        MainActivity.OpenHabit = 0;
        if (Garden.Store.Get(id) is null) return;
        await Shell.Current.Navigation.PopToRootAsync(false);
        await Shell.Current.Navigation.PushAsync(new HabitPage(id));
    }
    protected override void OnAppearing() { base.OnAppearing(); Dispatcher.Dispatch(OpenRequested); }

    protected override void Draw()
    {
        var today = Garden.Today;
        var all = Garden.Store.All().FindAll(h => !h.Habit.Archived);
        var shown = all.FindAll(h => Growth.IsShownOn(h, today));
        _date.Text = Texts.LongDate(today);
        _left.Text = shown.Count == 0 ? "" : Texts.ToGo(shown.Count(h => !h.IsDone(today) && !h.IsSkipped(today)));

        _bed.Clear();
        _bed.ColumnDefinitions.Clear();
        foreach (var h in all)
        {
            var plant = new Image { Source = Garden.Image(h, today) + ".png", Aspect = Aspect.AspectFit, HeightRequest = 136, VerticalOptions = LayoutOptions.End, AnchorY = 1, Margin = new(all.Count > 3 ? -10 : 0, 0) };
            _bed.ColumnDefinitions.Add(new(GridLength.Star));
            _bed.Add(plant, _bed.ColumnDefinitions.Count - 1);
            if (h.Habit.Id == _tapped) _ = Spring(plant);
        }
        _tapped = 0;

        if (all.Count == 0)
        {
            var hint = Ui.Text(Texts.EmptyGardenHint, 16, Ui.Body, Ui.Mute);
            Refill(_list, [new VerticalStackLayout { Spacing = 12, Padding = new(0, 24), Children = { Ui.Head(Texts.EmptyGarden, 22), hint, Ui.Button(Texts.PlantFirst, Add) } }]);
        }
        else if (shown.Count == 0) Refill(_list, [Ui.Small(Texts.NothingToday)]);
        else Refill(_list, shown.SelectMany((h, i) => i == 0 ? new View[] { Row(h, today) } : [Ui.Rule(), Row(h, today)]));
    }

    static async Task Spring(Image plant)
    {
        plant.ScaleY = .9;
        await plant.ScaleYToAsync(1.06, 160, Easing.CubicOut);
        await plant.ScaleYToAsync(1, 160, Easing.CubicIn);
    }

    Grid Row(HabitData h, DateOnly today)
    {
        var id = h.Habit.Id;
        var done = h.IsDone(today);
        var name = Ui.Text(h.Habit.Name, 17, Ui.Strong);
        name.LineBreakMode = LineBreakMode.TailTruncation;
        if (done) name.Opacity = .65;
        var words = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { name, Ui.Small(Texts.Subtitle(h, today)) } };
        var open = Ui.Columns("42,*", Ui.Plant(Garden.Image(h, today), 48), words).OnTap(() => Navigation.PushAsync(new HabitPage(id)));
        var check = Ui.Chip(done ? "✓" : h.ScheduleOn(today).Goal > 1 ? "+1" : "", done, () => { _tapped = id; Change(s => s.Tap(id, today)); })
            .Paint(Button.BorderColorProperty, Ui.Green).Says($"{h.Habit.Name}, {Texts.Subtitle(h, today)}. {(done ? Texts.Undo : h.ScheduleOn(today).Goal > 1 ? Texts.AddOne : Texts.Done)}");
        if (!done) check.Paint(Button.TextColorProperty, Ui.Green);
        check.WidthRequest = 46; check.HeightRequest = 46; check.CornerRadius = 23; check.Padding = 0; check.BorderWidth = 2; check.VerticalOptions = LayoutOptions.Center;
        var row = Ui.Columns("*,Auto", open, check);
        row.MinimumHeightRequest = 64;
        return row;
    }
}
