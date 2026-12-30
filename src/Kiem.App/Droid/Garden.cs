using Android.App;
using Android.Content;
using Kiem.Core;

namespace Kiem.App.Droid;

/// <summary>Keeps app, widgets, notifications and the alarm in step. Every change goes through here.</summary>
public static class Garden
{
    static readonly Lock Gate = new();
    static readonly Lazy<Store> Lazy = new(() => new Store(Path.Combine(Context.FilesDir!.AbsolutePath, "kiem.db")));
    public static Context Context => Android.App.Application.Context;
    public static Store Store => Lazy.Value;
    public static DateOnly Today => Days.LogicalDay(DateTime.Now);

    /// <summary>Raised on a background thread after data or the day changed.</summary>
    public static event Action? Changed;

    public static void Do(Action<Store> change)
    {
        lock (Gate) { change(Store); Sync(); }
        Changed?.Invoke();
    }

    public static void Refresh() => Do(_ => { });

    static void Sync()
    {
        var now = DateTime.Now;
        var last = Store.LastCheck is { } l && l < now ? l : now;
        var habits = Store.All();
        var snoozes = Store.Snoozes();
        var today = Days.LogicalDay(now);

        Notifier.RemoveClosed(habits, today, newDay: Days.LogicalDay(last) != today);
        foreach (var h in ReminderPlan.Due(habits, snoozes, last, now)) Notifier.Remind(h, today);
        Store.LastCheck = now;
        Store.ClearSnoozesUntil(now);

        var next = Days.ToUtc(ReminderPlan.NextWake(habits, Store.Snoozes(), now), TimeZoneInfo.Local);
        var alarms = (AlarmManager)Context.GetSystemService(Context.AlarmService)!;
        var wake = Receiver.Broadcast(Receiver.Wake, 0);
        var millis = new DateTimeOffset(DateTime.SpecifyKind(next, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
        if (alarms.CanScheduleExactAlarms()) alarms.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, millis, wake);
        else alarms.SetAndAllowWhileIdle(AlarmType.RtcWakeup, millis, wake);

        Widgets.UpdateAll(habits, today);
    }

    public static string Image(HabitData h, DateOnly today) { var p = Growth.Calculate(h, today); return Image(h.Habit.Plant, p.Stage, p.Wilted); }
    public static string Image(string plant, int stage, bool wilted = false) => $"plant_{plant}_{stage}{(wilted && stage > 0 ? "_wilted" : "")}";
    public static int Drawable(string name) => Context.Resources!.GetIdentifier(name, "drawable", Context.PackageName);
}
