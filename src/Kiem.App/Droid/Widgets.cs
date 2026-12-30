using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.OS;
using Android.Views;
using Android.Widget;
using Kiem.Core;
using SizeF = Android.Util.SizeF;

namespace Kiem.App.Droid;

public abstract class KiemWidget : AppWidgetProvider
{
    public override void OnUpdate(Context? context, AppWidgetManager? manager, int[]? ids) => Receiver.InBackground(this, Garden.Refresh);
}

[BroadcastReceiver(Exported = true, Name = "app.kiem.TodayWidget", Label = "@string/w_today")]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate]), MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/w_today")]
public sealed class TodayWidget : KiemWidget;

[BroadcastReceiver(Exported = true, Name = "app.kiem.SingleWidget", Label = "@string/w_single")]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate]), MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/w_single")]
public sealed class SingleWidget : KiemWidget;

[BroadcastReceiver(Exported = true, Name = "app.kiem.GridWidget", Label = "@string/w_grid")]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate]), MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/w_grid")]
public sealed class GridWidget : KiemWidget;

public static class Widgets
{
    static Context C => Garden.Context;
    public static string SettingKey(int widget) => $"widget:{widget}";

    public static void UpdateAll(List<HabitData> habits, DateOnly today)
    {
        if (AppWidgetManager.GetInstance(C) is not { } m) return;
        int[] Ids<T>() => m.GetAppWidgetIds(new ComponentName(C, Java.Lang.Class.FromType(typeof(T)))) ?? [];
        var shown = habits.FindAll(h => Growth.IsShownOn(h, today));
        if (Ids<TodayWidget>() is { Length: > 0 } a) m.UpdateAppWidget(a, TodayInSizes(shown, habits, today));
        if (Ids<GridWidget>() is { Length: > 0 } b) m.UpdateAppWidget(b, Grid(shown, today));
        foreach (var id in Ids<SingleWidget>()) m.UpdateAppWidget(id, Single(id, habits, today));
    }

    static RemoteViews New(int layout) => new(C.PackageName, layout);
    static PendingIntent OpenApp => PendingIntent.GetActivity(C, 1, new Intent(C, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop), PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    static string Describe(HabitData h, DateOnly today) => $"{h.Habit.Name}, {Texts.Subtitle(h, today)}. {(h.IsDone(today) ? Texts.Undo : h.ScheduleOn(today).Goal > 1 ? Texts.AddOne : Texts.Done)}";

    static void Fill(RemoteViews v, List<HabitData> shown, Func<HabitData, RemoteViews> row)
    {
        var items = new RemoteViews.RemoteCollectionItems.Builder().SetHasStableIds(true)!.SetViewTypeCount(1)!;
        foreach (var h in shown)
        {
            var r = row(h);
            r.SetOnClickFillInIntent(Resource.Id.r_root, new Intent().PutExtra(Receiver.HabitKey, h.Habit.Id));
            items.AddItem(h.Habit.Id, r);
        }
        v.SetRemoteAdapter(Resource.Id.w_list, items.Build()!);
        // A list needs one shared, mutable intent that each row completes. It names its receiver, so no other app can redirect it.
        v.SetPendingIntentTemplate(Resource.Id.w_list, PendingIntent.GetBroadcast(C, 2, new Intent(C, typeof(Receiver)).SetAction(Receiver.Tap), PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Mutable));
        v.SetTextViewText(Resource.Id.w_empty, Texts.NothingToday);
        v.SetViewVisibility(Resource.Id.w_empty, shown.Count == 0 ? ViewStates.Visible : ViewStates.Gone);
        v.SetOnClickPendingIntent(Resource.Id.w_empty, OpenApp);
    }

    /// <summary>Android picks the largest one that fits, so the garden appears once the widget is tall enough for it.</summary>
    static RemoteViews TodayInSizes(List<HabitData> shown, List<HabitData> habits, DateOnly today)
    {
        var tall = Today(shown, today);
        tall.SetViewVisibility(Resource.Id.w_garden, ViewStates.Visible);
        tall.SetOnClickPendingIntent(Resource.Id.w_garden, OpenApp);
        tall.RemoveAllViews(Resource.Id.w_bed);
        var garden = habits.Where(h => !h.Habit.Archived).Take(12).ToList();
        foreach (var h in garden)
        {
            var plant = New(Resource.Layout.w_plant);
            plant.SetImageViewResource(Resource.Id.b_plant, Garden.Drawable(Plants.Image(h, today)));
            // A widget can't scroll sideways, and with more plants than this the names no longer fit.
            plant.SetTextViewText(Resource.Id.b_name, garden.Count > 6 ? "" : Texts.PlantName(h, today));
            tall.AddView(Resource.Id.w_bed, plant);
        }
        return new(new Dictionary<SizeF, RemoteViews> { [new(180, 110)] = Today(shown, today), [new(180, 240)] = tall });
    }

    static RemoteViews Today(List<HabitData> shown, DateOnly today)
    {
        var v = New(Resource.Layout.w_today);
        v.SetTextViewText(Resource.Id.w_title, Texts.Today);
        v.SetTextViewText(Resource.Id.w_left, shown.Count == 0 ? "" : Texts.ToGo(shown.Count(h => !h.IsDone(today) && !h.IsSkipped(today))));
        v.SetOnClickPendingIntent(Resource.Id.w_head, OpenApp);
        Fill(v, shown, h =>
        {
            var r = New(Resource.Layout.w_row);
            var done = h.IsDone(today);
            r.SetImageViewResource(Resource.Id.r_plant, Garden.Drawable(Plants.Image(h, today)));
            r.SetTextViewText(Resource.Id.r_name, h.Habit.Name);
            r.SetTextViewText(Resource.Id.r_sub, Texts.Subtitle(h, today));
            r.SetImageViewResource(Resource.Id.r_ring, done ? Resource.Drawable.w_done : Resource.Drawable.w_open);
            r.SetViewVisibility(Resource.Id.r_tick, done ? ViewStates.Visible : ViewStates.Gone);
            r.SetViewVisibility(Resource.Id.r_plus, !done && h.ScheduleOn(today).Goal > 1 ? ViewStates.Visible : ViewStates.Gone);
            r.SetContentDescription(Resource.Id.r_root, Describe(h, today));
            return r;
        });
        return v;
    }

    static RemoteViews Grid(List<HabitData> shown, DateOnly today)
    {
        var v = New(Resource.Layout.w_grid);
        Fill(v, shown, h =>
        {
            var r = New(Resource.Layout.w_cell);
            var goal = h.ScheduleOn(today).Goal;
            r.SetImageViewResource(Resource.Id.r_plant, Garden.Drawable(Plants.Image(h, today)));
            r.SetImageViewResource(Resource.Id.r_ring, h.IsDone(today) ? Resource.Drawable.w_cell_done : Resource.Drawable.w_cell);
            r.SetTextViewText(Resource.Id.r_plus, $"{h.EntryOn(today)?.Amount ?? 0}/{goal}");
            r.SetViewVisibility(Resource.Id.r_plus, goal > 1 ? ViewStates.Visible : ViewStates.Gone);
            r.SetContentDescription(Resource.Id.r_root, Describe(h, today));
            return r;
        });
        return v;
    }

    static RemoteViews Single(int widget, List<HabitData> habits, DateOnly today)
    {
        var v = New(Resource.Layout.w_single);
        var chosen = long.TryParse(Garden.Store.Setting(SettingKey(widget)), out var id) ? id : 0;
        if (habits.Find(h => h.Habit.Id == chosen && !h.Habit.Archived) is not { } h)
        {
            v.SetImageViewResource(Resource.Id.s_plant, Garden.Drawable(Plants.Image(Plants.All[0], 0)));
            v.SetTextViewText(Resource.Id.s_name, Texts.ChooseHabit);
            v.SetTextViewText(Resource.Id.s_sub, "");
            var setup = new Intent(C, typeof(WidgetSetupActivity)).SetData(Android.Net.Uri.Parse($"kiem://widget/{widget}")).PutExtra(AppWidgetManager.ExtraAppwidgetId, widget).AddFlags(ActivityFlags.NewTask);
            v.SetOnClickPendingIntent(Resource.Id.w_root, PendingIntent.GetActivity(C, 3, setup, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable));
            return v;
        }
        v.SetImageViewResource(Resource.Id.s_plant, Garden.Drawable(Plants.Image(h, today)));
        v.SetTextViewText(Resource.Id.s_name, h.Habit.Name);
        v.SetTextViewText(Resource.Id.s_sub, h.IsDone(today) ? "✓ " + Texts.Done : Texts.Subtitle(h, today));
        v.SetColor(Resource.Id.s_name, "setTextColor", h.IsDone(today) ? Resource.Color.k_on_done : Resource.Color.k_ink);
        v.SetColor(Resource.Id.s_sub, "setTextColor", h.IsDone(today) ? Resource.Color.k_on_done : Resource.Color.k_mute);
        v.SetInt(Resource.Id.w_root, "setBackgroundResource", h.IsDone(today) ? Resource.Drawable.w_cell_done : Resource.Drawable.w_bg);
        v.SetContentDescription(Resource.Id.w_root, Describe(h, today));
        v.SetOnClickPendingIntent(Resource.Id.w_root, Receiver.Broadcast(Receiver.Tap, h.Habit.Id));
        return v;
    }
}

/// <summary>Asks which habit a single widget should show.</summary>
[Activity(Exported = true, Name = "app.kiem.WidgetSetupActivity", Theme = "@style/KiemDialog", ExcludeFromRecents = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetConfigure])]
public sealed class WidgetSetupActivity : Activity
{
    protected override void OnCreate(Bundle? state)
    {
        RequestWindowFeature(WindowFeatures.NoTitle);
        base.OnCreate(state);
        var widget = Intent?.GetIntExtra(AppWidgetManager.ExtraAppwidgetId, 0) ?? 0;
        var result = new Intent().PutExtra(AppWidgetManager.ExtraAppwidgetId, widget);
        SetResult(Result.Canceled, result);
        var habits = Garden.Store.All().FindAll(h => !h.Habit.Archived);
        if (widget == 0 || habits.Count == 0) { StartActivity(new Intent(this, typeof(MainActivity))); Finish(); return; }

        var pad = (int)(20 * Resources!.DisplayMetrics!.Density);
        var layout = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var title = new TextView(this) { Text = Texts.ChooseHabit, TextSize = 20 };
        title.SetPadding(pad, pad, pad, pad / 2);
        var list = new Android.Widget.ListView(this) { Adapter = new ArrayAdapter<string>(this, Android.Resource.Layout.SimpleListItem1, habits.ConvertAll(h => h.Habit.Name)) };
        list.ItemClick += (_, e) =>
        {
            Garden.Do(s => s.Setting(Widgets.SettingKey(widget), habits[e.Position].Habit.Id.ToString()));
            SetResult(Result.Ok, result);
            Finish();
        };
        layout.AddView(title);
        layout.AddView(list);
        SetContentView(layout);
    }
}
