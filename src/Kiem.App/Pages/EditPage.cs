using Kiem.App.Droid;
using Kiem.Core;
using Entry = Microsoft.Maui.Controls.Entry;

namespace Kiem.App.Pages;

public sealed class EditPage : ContentPage
{
    readonly bool _new;
    readonly VerticalStackLayout _body = new() { Padding = new(20, 8, 20, 28), Spacing = 10 };
    readonly Entry _name, _unit;
    readonly List<TimeSpan> _times;
    Habit _habit;
    Schedule _plan;
    int _goal;

    public EditPage(long? id)
    {
        this.Paint(BackgroundColorProperty, Ui.Bg);
        SafeAreaEdges = SafeAreaEdges.All;
        Shell.SetTabBarIsVisible(this, false);
        var all = Garden.Store.All();
        var old = all.Find(h => h.Habit.Id == id);
        _new = old is null;
        // A new habit starts with a plant that isn't in the garden yet.
        _habit = old?.Habit ?? new Habit { Plant = Plants.All.FirstOrDefault(p => all.TrueForAll(h => h.Habit.Plant != p)) ?? Plants.All[all.Count % Plants.All.Length] };
        _plan = old?.ScheduleOn(Garden.Today) ?? new Schedule();
        _goal = Math.Max(_habit.Kind == HabitKind.Count ? _plan.Goal : 8, 1);
        _times = old?.Reminders.Select(r => r.Time.ToTimeSpan()).ToList() ?? [];
        Title = _new ? Texts.NewHabit : Texts.EditHabit;
        _name = Field(_habit.Name, Texts.NameHint, Texts.Name);
        _unit = Field(_habit.Unit, Texts.UnitHint, Texts.UnitHint);
        Content = new ScrollView { Content = _body };
        Draw();
    }

    static Entry Field(string text, string hint, string says) => new Entry { Text = text, Placeholder = hint, FontFamily = Ui.Body, FontSize = 18, MaxLength = 40 }
        .Paint(Entry.TextColorProperty, Ui.Ink).Paint(Entry.PlaceholderColorProperty, Ui.Mute).Says(says);

    static Grid Stepper(string label, int value, int min, int max, Action<int> set)
    {
        var n = Ui.Text(value.ToString(), 20, Ui.Strong);
        n.HorizontalTextAlignment = TextAlignment.Center; n.WidthRequest = 40;
        void Step(int d) { value = Math.Clamp(value + d, min, max); n.Text = value.ToString(); set(value); }
        return Ui.Columns("*,Auto,Auto,Auto", Ui.Text(label), Ui.Chip("−", false, () => Step(-1)).Says($"{label}: {Texts.Less}"), n, Ui.Chip("+", false, () => Step(1)).Says($"{label}: {Texts.More}"));
    }

    void Draw()
    {
        void Set(Action change) { change(); Draw(); }
        // Detach the fields first; they keep their text across redraws.
        _body.Clear();
        _body.Add(Ui.Section(Texts.Name)); _body.Add(_name);

        _body.Add(Ui.Section(Texts.Plant));
        _body.Add(Ui.Columns("*,*,*,*,*", [.. Plants.All.Select(p => Ui.Box(new Image { Source = Garden.Image(p, 4) + ".png", HeightRequest = 64, Aspect = Aspect.AspectFit, Margin = 3 }, Ui.Soft, 12, p == _habit.Plant ? Ui.Green : Ui.Soft, 3)
            .OnTap(() => Set(() => _habit = _habit with { Plant = p })).Says(Texts.PlantName(p)))]));

        _body.Add(Ui.Section(Texts.Type));
        _body.Add(Ui.Wrap([Ui.Chip(Texts.Check, _habit.Kind == HabitKind.Check, () => Set(() => _habit = _habit with { Kind = HabitKind.Check })), Ui.Chip(Texts.Count, _habit.Kind == HabitKind.Count, () => Set(() => _habit = _habit with { Kind = HabitKind.Count }))]));
        if (_habit.Kind == HabitKind.Count) { _body.Add(Stepper(Texts.Goal, _goal, 1, 999, v => _goal = v)); _body.Add(_unit); }

        _body.Add(Ui.Section(Texts.When));
        Button Kind(ScheduleKind k, string text) => Ui.Chip(text, _plan.Kind == k, () => Set(() => _plan = _plan with { Kind = k }));
        _body.Add(Ui.Wrap([Kind(ScheduleKind.Daily, Texts.Daily), Kind(ScheduleKind.Weekdays, Texts.Weekdays), Kind(ScheduleKind.PerWeek, Texts.PerWeek)]));
        if (_plan.Kind == ScheduleKind.Weekdays)
        {
            var days = Ui.Columns("*,*,*,*,*,*,*", [.. Enumerable.Range(0, 7).Select(i =>
            {
                var c = Ui.Chip(Texts.WeekdayLetter(i), (_plan.Days & 1 << i) != 0, () => Set(() => _plan = _plan with { Days = _plan.Days ^ 1 << i })).Says(Texts.Weekday(i));
                c.Padding = 0; c.MinimumWidthRequest = 0;
                return c;
            })]);
            days.ColumnSpacing = 5;
            _body.Add(days);
        }
        if (_plan.Kind == ScheduleKind.PerWeek) _body.Add(Stepper(Texts.TimesAWeek, _plan.TimesPerWeek, 1, 7, v => _plan = _plan with { TimesPerWeek = v }));

        _body.Add(Ui.Section(Texts.Reminders));
        for (var i = 0; i < _times.Count; i++)
        {
            var n = i;
            var time = new TimePicker { Time = _times[i], Format = "HH:mm", FontFamily = Ui.Body, FontSize = 18 }.Paint(TimePicker.TextColorProperty, Ui.Ink);
            time.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(TimePicker.Time) && time.Time is { } t && n < _times.Count) _times[n] = t; };
            _body.Add(Ui.Columns("*,Auto", time, Ui.Chip(Texts.Remove, false, () => Set(() => _times.RemoveAt(n)))));
        }
        _body.Add(Ui.Wrap([Ui.Chip(Texts.AddReminder, false, () => Set(() => _times.Add(_times.Count == 0 ? new(9, 0, 0) : TimeSpan.FromHours((_times[^1].Hours + 4) % 24))))]));

        if (!_new) _body.Add(Ui.Small(Texts.FromToday));
        _body.Add(Ui.Button(_new ? Texts.PlantIt : Texts.Save, Save));
        if (_new) return;
        _body.Add(Ui.Button(_habit.Archived ? Texts.Restore : Texts.Archive, () => Leave(s => s.Archive(_habit.Id, !_habit.Archived)), primary: false));
        _body.Add(Ui.Button(Texts.Delete, Delete, primary: false).Paint(Button.TextColorProperty, Ui.OnMiss));
    }

    bool _saving;
    async void Save()
    {
        var name = _name.Text?.Trim() ?? "";
        if (name == "") { await DisplayAlertAsync(Title, Texts.NeedsName, "OK"); return; }
        if (_plan.Kind == ScheduleKind.Weekdays && (_plan.Days & 127) == 0) { await DisplayAlertAsync(Title, Texts.NeedsDay, "OK"); return; }
        if (_saving) return; // a second tap must not plant it twice
        _saving = true;
        var habit = _habit with { Name = name, Unit = _habit.Kind == HabitKind.Count ? _unit.Text?.Trim() ?? "" : "" };
        var plan = _plan with { Goal = _habit.Kind == HabitKind.Count ? _goal : 1 };
        var times = _times.ConvertAll(TimeOnly.FromTimeSpan);
        await Task.Run(() => Garden.Do(s => s.Save(habit, plan, times, Garden.Today)));
        if (_times.Count > 0 && !Notifier.Enabled) await Permissions.RequestAsync<Permissions.PostNotifications>();
        await Navigation.PopAsync();
    }
    async void Delete()
    {
        if (await DisplayAlertAsync(Texts.DeleteAsk(_habit.Name), Texts.DeleteWarn, Texts.Delete, Texts.Cancel)) Leave(s => s.Delete(_habit.Id));
    }
    async void Leave(Action<Store> change)
    {
        await Task.Run(() => Garden.Do(change));
        await Navigation.PopToRootAsync();
    }
}
