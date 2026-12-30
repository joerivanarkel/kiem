using Android.App;
using Android.Content;
using Android.Graphics;
using Kiem.Core;

namespace Kiem.App.Droid;

public static class Notifier
{
    const string Channel = "reminders";
    static NotificationManager Manager => (NotificationManager)Garden.Context.GetSystemService(Context.NotificationService)!;
    public static bool Enabled => Manager.AreNotificationsEnabled();

    static Notification.Builder Build(HabitData h, string text, bool silent)
    {
        var c = Garden.Context;
        Manager.CreateNotificationChannel(new NotificationChannel(Channel, Texts.Reminders, NotificationImportance.High));
        var open = new Intent(c, typeof(MainActivity)).SetAction(Intent.ActionView).SetData(Android.Net.Uri.Parse($"kiem://habit/{h.Habit.Id}"))
            .PutExtra(Receiver.HabitKey, h.Habit.Id).AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop);
        var b = new Notification.Builder(c, Channel).SetSmallIcon(Resource.Drawable.ic_notify)!.SetColor(c.GetColor(Resource.Color.k_green))!
            .SetContentTitle(h.Habit.Name)!.SetContentText(text)!.SetCategory(Notification.CategoryReminder)!.SetOnlyAlertOnce(silent)!
            .SetContentIntent(PendingIntent.GetActivity(c, 0, open, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable))!;
        // A seed is too small to show.
        if (Growth.Calculate(h, Garden.Today).Stage > 0 && Garden.Drawable(Plants.Image(h, Garden.Today)) is > 0 and var id) b.SetLargeIcon(BitmapFactory.DecodeResource(c.Resources, id));
        return b;
    }
    static void Button(Notification.Builder b, string text, PendingIntent intent) => b.AddAction(new Notification.Action.Builder((Android.Graphics.Drawables.Icon?)null, text, intent).Build());

    public static void Remind(HabitData h, DateOnly today)
    {
        var id = h.Habit.Id;
        var counts = h.Habit.Kind == HabitKind.Count;
        var b = Build(h, counts ? Texts.Amount(h, today) : Texts.TimeFor, silent: false);
        Button(b, counts ? "+1" : Texts.Done, Receiver.Broadcast(Receiver.Advance, id));
        Button(b, Texts.Snooze, Receiver.Broadcast(Receiver.AskSnooze, id));
        Button(b, Texts.SkipToday, Receiver.Broadcast(Receiver.Skip, id));
        Manager.Notify((int)id, b.Build());
    }

    /// <summary>Swaps the three buttons for the snooze choices, in place.</summary>
    public static void AskSnooze(HabitData h)
    {
        var b = Build(h, Texts.RemindIn, silent: true);
        foreach (var (choice, _) in ReminderPlan.SnoozeChoices(DateTime.Now, Garden.Store.Evening))
            Button(b, Texts.Choice(choice), Receiver.Broadcast(Receiver.Snooze, h.Habit.Id, (int)choice));
        Manager.Notify((int)h.Habit.Id, b.Build());
    }

    public static void Remove(long habit) => Manager.Cancel((int)habit);

    public static void RemoveClosed(List<HabitData> habits, DateOnly today, bool newDay)
    {
        foreach (var n in Manager.GetActiveNotifications() ?? [])
            if (newDay || habits.Find(h => h.Habit.Id == n.Id) is not { } h || !Growth.IsShownOn(h, today) || h.IsDone(today) || h.IsSkipped(today))
                Manager.Cancel(n.Id);
    }
}
