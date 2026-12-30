using Android.Content;
using Kiem.Core;
using Kiem.UI.Services;

namespace Kiem.App.Droid;

/// <summary>Gives the shared pages the same data as the widgets and notifications.</summary>
public sealed class PhoneGarden : IGarden
{
    public Store Store => Garden.Store;
    public DateOnly Today => Garden.Today;
    public event Action? Changed { add => Garden.Changed += value; remove => Garden.Changed -= value; }
    public void Do(Action<Store> change) => Garden.Do(change);
}

public sealed class Phone : IDevice
{
    public bool IsBrowser => false;
    public string Version => AppInfo.VersionString;
    public bool NotificationsOn => Notifier.Enabled;
    public Task AskNotifications() => MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.PostNotifications>);
    public void OpenNotificationSettings() => Open(new Intent(Android.Provider.Settings.ActionAppNotificationSettings).PutExtra(Android.Provider.Settings.ExtraAppPackage, Garden.Context.PackageName));
    public void OpenLanguageSettings() => Open(new Intent(Android.Provider.Settings.ActionAppLocaleSettings).SetData(Android.Net.Uri.Parse("package:" + Garden.Context.PackageName))!);
    static void Open(Intent intent) => Garden.Context.StartActivity(intent.AddFlags(ActivityFlags.NewTask));

    public Task<bool> SaveText(string name, string text) => MainThread.InvokeOnMainThreadAsync(() => MainActivity.SaveText(name, text));

    public event Action? OpenRequested { add => MainActivity.OpenRequested += value; remove => MainActivity.OpenRequested -= value; }
    public long TakeHabit() { var id = MainActivity.OpenHabit; MainActivity.OpenHabit = 0; return id; }
}
