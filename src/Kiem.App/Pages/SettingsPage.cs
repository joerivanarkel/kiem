using Android.Content;
using Kiem.App.Droid;
using Kiem.Core;

namespace Kiem.App.Pages;

public sealed class SettingsPage : LivePage
{
    readonly VerticalStackLayout _body = new() { Padding = new(20, 14, 20, 28), Spacing = 0 };
    public SettingsPage() : base(tab: true) => Content = new ScrollView { Content = _body };

    static Grid Row(string label, View value) { var g = Ui.Columns("*,Auto", Ui.Text(label, 16, Ui.Strong), value); g.MinimumHeightRequest = 56; return g; }
    static void OpenSystem(string action, bool data) 
    {
        var intent = new Intent(action).AddFlags(ActivityFlags.NewTask);
        if (data) intent.SetData(Android.Net.Uri.Parse("package:" + Garden.Context.PackageName)); else intent.PutExtra(Android.Provider.Settings.ExtraAppPackage, Garden.Context.PackageName);
        Garden.Context.StartActivity(intent);
    }

    protected override void Draw()
    {
        var store = Garden.Store;
        var evening = new TimePicker { Time = store.Evening.ToTimeSpan(), Format = "HH:mm", FontFamily = Ui.Body, FontSize = 16 }.Paint(TimePicker.TextColorProperty, Ui.Ink).Says(Texts.EveningSnooze);
        evening.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(TimePicker.Time) && evening.Time is { } t) store.Evening = TimeOnly.FromTimeSpan(t); };
        var last = Ui.Text(Texts.LastExport(store.LastExport)); last.Margin = new(0, 6, 0, 14);
        var backup = Ui.Head(Texts.BackupTitle, 20); backup.Margin = new(0, 28, 0, 0);
        var import = Ui.Button(Texts.Import, Import, primary: false); import.Margin = new(0, 10, 0, 0);
        var version = Ui.Small($"Kiem {AppInfo.VersionString}"); version.Margin = new(0, 28, 0, 0);
        Refill(_body,
        [
            Ui.Head(Texts.Settings),
            Row(Texts.Language, Ui.Small(Texts.LanguageNow)).OnTap(() => OpenSystem(Android.Provider.Settings.ActionAppLocaleSettings, true)), Ui.Rule(),
            Row(Texts.Notifications, Ui.Small(Notifier.Enabled ? Texts.On : Texts.Off)).OnTap(() => OpenSystem(Android.Provider.Settings.ActionAppNotificationSettings, false)), Ui.Rule(),
            Row(Texts.EveningSnooze, evening), Ui.Rule(),
            Row(Texts.Manage, Ui.Text("›", 22, Ui.Body, Ui.Mute)).OnTap(() => Navigation.PushAsync(new ManagePage())), Ui.Rule(),
            backup, last, Ui.Button(Texts.Export, Export), import, version,
        ]);
    }

    async void Export()
    {
        try
        {
            var json = await Task.Run(() => Backup.Export(Garden.Store, DateTime.Now));
            if (!await MainActivity.SaveText($"kiem-{DateTime.Now:yyyy-MM-dd}.json", json)) return;
            Garden.Store.LastExport = DateOnly.FromDateTime(DateTime.Now);
            Draw();
            await DisplayAlertAsync(Texts.Exported, null, "OK");
        }
        catch (Exception e) { Android.Util.Log.Error("Kiem", e.ToString()); await DisplayAlertAsync(Texts.ExportBad, null, "OK"); }
    }

    async void Import()
    {
        try
        {
            if (await FilePicker.Default.PickAsync() is not { } picked) return;
            await using var stream = await picked.OpenReadAsync();
            using var reader = new StreamReader(stream);
            var file = Backup.Read(await reader.ReadToEndAsync());
            if (!await DisplayAlertAsync(Texts.ImportAsk, Texts.ImportWhat(file), Texts.Replace, Texts.Cancel)) return;
            await Task.Run(() => Garden.Do(s => Backup.Import(s, file)));
            await DisplayAlertAsync(Texts.Imported, null, "OK");
        }
        catch (Exception e) { Android.Util.Log.Error("Kiem", e.ToString()); await DisplayAlertAsync(Texts.Import, Texts.ImportBad, "OK"); }
    }
}

public sealed class ManagePage : LivePage
{
    readonly VerticalStackLayout _body = new() { Padding = new(20, 8, 20, 28), Spacing = 4 };
    public ManagePage() : base(tab: false) { Title = Texts.Manage; Content = new ScrollView { Content = _body }; }

    protected override void Draw()
    {
        var all = Garden.Store.All().ConvertAll(h => h.Habit);
        var active = all.FindAll(h => !h.Archived);
        var archived = all.FindAll(h => h.Archived);
        var views = new List<View>();
        for (var i = 0; i < active.Count; i++)
        {
            var n = i;
            Button Move(string text, int d, string says)
            {
                var b = Ui.Chip(text, false, () => { (active[n], active[n + d]) = (active[n + d], active[n]); Change(s => s.Reorder([.. active.Concat(archived).Select(h => h.Id)])); }).Says($"{active[n].Name}: {says}");
                b.IsEnabled = n + d >= 0 && n + d < active.Count; b.Opacity = b.IsEnabled ? 1 : .3;
                return b;
            }
            var row = Ui.Columns("42,*,Auto,Auto", Ui.Plant(Garden.Image(active[i].Plant, 4), 44), Ui.Text(active[i].Name, 16, Ui.Strong), Move("↑", -1, "↑"), Move("↓", 1, "↓"));
            row.MinimumHeightRequest = 58;
            views.Add(row);
        }
        if (archived.Count > 0) { var s = Ui.Section(Texts.Archived); s.Margin = new(0, 20, 0, 0); views.Add(s); }
        foreach (var h in archived)
            views.Add(Ui.Columns("*,Auto", Ui.Text(h.Name), Ui.Chip(Texts.Restore, false, () => Change(s => s.Archive(h.Id, false)))));
        Refill(_body, views);
    }
}
