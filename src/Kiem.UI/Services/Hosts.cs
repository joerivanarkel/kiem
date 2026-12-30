using Kiem.Core;

namespace Kiem.UI.Services;

/// <summary>The data, and the one way to change it. The Android app also updates its widgets and alarms here.</summary>
public interface IGarden
{
    Store Store { get; }
    DateOnly Today { get; }
    /// <summary>Raised after data, the day or the language changed. May come from any thread.</summary>
    event Action? Changed;
    void Do(Action<Store> change);
}

/// <summary>What the phone or browser can do besides showing pages.</summary>
public interface IDevice
{
    /// <summary>A browser has no reminders and lets Kiem choose the language; Android does both itself.</summary>
    bool IsBrowser { get; }
    string Version { get; }
    bool NotificationsOn { get; }
    Task AskNotifications();
    void OpenNotificationSettings();
    void OpenLanguageSettings();
    /// <summary>Saves a text where the user wants it. False when cancelled.</summary>
    Task<bool> SaveText(string name, string text);
    /// <summary>A tapped notification wants a habit opened. <see cref="TakeHabit"/> tells which, once.</summary>
    event Action? OpenRequested;
    long TakeHabit();
}
