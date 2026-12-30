using Android.App;
using Android.Content;
using Kiem.Core;

namespace Kiem.App.Droid;

/// <summary>Handles taps on widgets and notifications, and the alarm. Works while the app is closed.</summary>
[BroadcastReceiver(Exported = false, Name = "app.kiem.Receiver")]
public sealed class Receiver : BroadcastReceiver
{
    public const string Wake = "app.kiem.WAKE", Tap = "app.kiem.TAP", Advance = "app.kiem.ADVANCE", Skip = "app.kiem.SKIP", AskSnooze = "app.kiem.ASK_SNOOZE", Snooze = "app.kiem.SNOOZE";
    public const string HabitKey = "habit", ChoiceKey = "choice";

    public static Intent For(string action, long habit, int choice = 0) => new Intent(Garden.Context, typeof(Receiver)).SetAction(action)
        .SetData(Android.Net.Uri.Parse($"kiem://{action}/{habit}/{choice}")).PutExtra(HabitKey, habit).PutExtra(ChoiceKey, choice);
    public static PendingIntent Broadcast(string action, long habit, int choice = 0) =>
        PendingIntent.GetBroadcast(Garden.Context, 0, For(action, habit, choice), PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent?.Action is not { } action) return;
        var id = intent.GetLongExtra(HabitKey, 0);
        var choice = (SnoozeChoice)intent.GetIntExtra(ChoiceKey, 0);
        InBackground(this, () =>
        {
            var today = Garden.Today;
            switch (action)
            {
                case Tap: Garden.Do(s => s.Tap(id, today)); break;
                case Advance: Notifier.Remove(id); Garden.Do(s => s.Advance(id, today)); break;
                case Skip: Notifier.Remove(id); Garden.Do(s => s.Skip(id, today)); break;
                case AskSnooze: if (Garden.Store.Get(id) is { } h) Notifier.AskSnooze(h); break;
                case Snooze:
                    Notifier.Remove(id);
                    Garden.Do(s =>
                    {
                        var now = DateTime.Now;
                        // The notification may be older than the choice; fall back to the shortest one that still fits today.
                        var options = ReminderPlan.SnoozeChoices(now, s.Evening);
                        if (options.Count > 0) s.SetSnooze(id, options.FirstOrDefault(o => o.Choice == choice, options[0]).Until);
                    });
                    break;
                default: Garden.Refresh(); break;
            }
        });
    }

    internal static void InBackground(BroadcastReceiver receiver, Action work)
    {
        var pending = receiver.GoAsync();
        Task.Run(() =>
        {
            try { work(); }
            catch (Exception e) { Android.Util.Log.Error("Kiem", e.ToString()); }
            finally { pending?.Finish(); }
        });
    }
}

/// <summary>Android forgets alarms after a restart or update, and clock changes move them.</summary>
[BroadcastReceiver(Exported = true, Name = "app.kiem.SystemReceiver")]
[IntentFilter([Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced, Intent.ActionTimezoneChanged, Intent.ActionTimeChanged, Intent.ActionLocaleChanged])]
public sealed class SystemReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        TimeZoneInfo.ClearCachedData();
        Receiver.InBackground(this, Garden.Refresh);
    }
}
