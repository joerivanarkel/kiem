using Kiem.Core;
using Kiem.UI.Services;
using Microsoft.JSInterop;

namespace Kiem.Web;

/// <summary>Keeps the data in localStorage: it stays in this browser, no server or account needed.</summary>
public sealed class BrowserGarden : IGarden
{
    const string Key = "kiem:garden";
    readonly IJSInProcessRuntime _js;
    DateOnly _day;

    public BrowserGarden(IJSInProcessRuntime js)
    {
        _js = js;
        Store = new JsonStore(() => js.Invoke<string?>("localStorage.getItem", Key), text => js.InvokeVoid("localStorage.setItem", Key, text), Damage);
    }

    public Store Store { get; }
    public DateOnly Today => Days.LogicalDay(DateTime.Now);
    public event Action? Changed;
    /// <summary>The saved data could not be read. A copy is in localStorage under "kiem:garden:damaged".</summary>
    public bool Damaged { get; private set; }

    void Damage(string text) { Damaged = true; _js.InvokeVoid("localStorage.setItem", Key + ":damaged", text); }

    public void Start()
    {
        var browser = Texts.IsDutch;
        Texts.IsDutch = () => Store.Setting("language") is { } chosen ? chosen == "nl" : browser();
        _day = Today;
        Store.All();
        _js.InvokeVoid("kiem.onWake", DotNetObjectReference.Create(this));
        _ = WatchDay();
    }

    async Task WatchDay()
    {
        using var minute = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await minute.WaitForNextTickAsync()) if (_day != Today) Wake();
    }

    [JSInvokable] public void Wake() { _day = Today; Changed?.Invoke(); }
    public void Do(Action<Store> change) { change(Store); Changed?.Invoke(); }
}

public sealed class Browser(IJSInProcessRuntime js) : IDevice
{
    public bool IsBrowser => true;
    public string Version => typeof(Browser).Assembly.GetName().Version!.ToString(3);
    public bool NotificationsOn => false;
    public Task AskNotifications() => Task.CompletedTask;
    public void OpenNotificationSettings() { }
    public void OpenLanguageSettings() { }
    public Task<bool> SaveText(string name, string text) { js.InvokeVoid("kiem.download", name, text); return Task.FromResult(true); }
    public event Action? OpenRequested { add { } remove { } }
    public long TakeHabit() => 0;
}
