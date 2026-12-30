using Bunit;
using Kiem.Core;
using Kiem.UI.Components;
using Kiem.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

// Texts.IsDutch is shared, so tests that switch language must not overlap.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Kiem.UI.Tests;

public sealed class FakeGarden : IGarden
{
    string? _text;
    public bool Full;
    public FakeGarden() => Store = new JsonStore(() => _text, t => { if (Full) throw new IOException(); _text = t; });
    public Store Store { get; }
    public DateOnly Today { get; set; } = new(2026, 12, 30); // a Wednesday
    public event Action? Changed;
    public void Do(Action<Store> change) { change(Store); Changed?.Invoke(); }
    public long Add(string name, Schedule? plan = null, HabitKind kind = HabitKind.Check, int daysAgo = 0, params TimeOnly[] times) =>
        Store.Save(new() { Name = name, Kind = kind, Unit = kind == HabitKind.Count ? "glasses" : "" }, plan ?? new(), times, Today.AddDays(-daysAgo));
}

public sealed class FakeDevice : IDevice
{
    public bool IsBrowser { get; set; }
    public string Version => "9.9";
    public bool NotificationsOn { get; set; }
    public List<string> Calls { get; } = [];
    public string? Saved;
    public bool CancelSave;
    public long Habit;
    public Task AskNotifications() { Calls.Add("ask"); return Task.CompletedTask; }
    public void OpenNotificationSettings() => Calls.Add("notifications");
    public void OpenLanguageSettings() => Calls.Add("language");
    public Task<bool> SaveText(string name, string text) { if (!CancelSave) Saved = text; return Task.FromResult(!CancelSave); }
    public event Action? OpenRequested;
    public long TakeHabit() { var id = Habit; Habit = 0; return id; }
    public void Tap(long id) { Habit = id; OpenRequested?.Invoke(); }
}

/// <summary>Runs the real pages, router and dialogs against data in memory.</summary>
public abstract class UiTest : BunitContext
{
    protected readonly FakeGarden Garden = new();
    protected readonly FakeDevice Phone = new();
    protected Store Store => Garden.Store;
    protected DateOnly Today => Garden.Today;

    protected UiTest()
    {
        Texts.IsDutch = () => false;
        Services.AddSingleton<IGarden>(Garden).AddSingleton<IDevice>(Phone).AddKiemUi();
        JSInterop.Mode = JSRuntimeMode.Loose; // "kiem.back" answers false, so going back opens the page above
    }

    protected NavigationManager Nav => Services.GetRequiredService<NavigationManager>();
    protected string At => Nav.ToBaseRelativePath(Nav.Uri);
    protected IRenderedComponent<Routes> Open(string page) { Nav.NavigateTo(page); return Render<Routes>(); }
}

public static class Clicks
{
    /// <summary>Clicks the button with this text or spoken label. Finding and clicking is one step, so a change in the background can't come between.</summary>
    public static void Press(this IRenderedComponent<Routes> ui, string text) =>
        // An open dialog comes last in the page and is on top, so it wins.
        ui.Act(() => ui.FindAll("button").LastOrDefault(b => b.TextContent.Trim() == text || b.GetAttribute("aria-label") == text), $"button '{text}'", b => b.Click());
    public static void Tap(this IRenderedComponent<Routes> ui, string selector, int nth = 0) => ui.Act(() => ui.FindAll(selector).ElementAtOrDefault(nth), selector, e => e.Click());
    public static void Type(this IRenderedComponent<Routes> ui, string selector, string text, int nth = 0) => ui.Act(() => ui.FindAll(selector).ElementAtOrDefault(nth), selector, e => e.Input(text));
    /// <summary>Sets a time. Browsers say "07:15" and Blazor's script adds the seconds.</summary>
    public static void Pick(this IRenderedComponent<Routes> ui, string time) => ui.Act(() => ui.FindAll("input[type=time]").FirstOrDefault(), "time field", e => e.Change(time + ":00"));
    /// <summary>Chooses a file. Runs aside, because it only ends once the questions about the file are answered.</summary>
    public static void Upload(this IRenderedComponent<Routes> ui, string text) { var input = ui.FindComponent<InputFile>(); _ = Task.Run(() => input.UploadFiles(InputFileContent.CreateFromText(text, "kiem.json"))); }

    static void Act(this IRenderedComponent<Routes> ui, Func<AngleSharp.Dom.IElement?> find, string what, Action<AngleSharp.Dom.IElement> act)
    {
        var until = DateTime.UtcNow.AddSeconds(5);
        while (!ui.InvokeAsync(() => { if (find() is not { } e) return false; act(e); return true; }).GetAwaiter().GetResult())
        {
            Assert.True(DateTime.UtcNow < until, $"No {what} on the page");
            Thread.Sleep(10);
        }
    }
    static string Text(IRenderedComponent<Routes> ui) => ui.Find(".app").TextContent + ui.Find("dialog").TextContent;
    public static void Shows(this IRenderedComponent<Routes> ui, string text) => Eventually(() => Assert.Contains(text, Text(ui)));
    public static void Hides(this IRenderedComponent<Routes> ui, string text) => Eventually(() => Assert.DoesNotContain(text, Text(ui)));
    /// <summary>Changes are saved in the background, so results may take a moment.</summary>
    public static void Eventually(Action check)
    {
        for (var until = DateTime.UtcNow.AddSeconds(5); ; Thread.Sleep(10))
            try { check(); return; }
            catch (Exception) when (DateTime.UtcNow < until) { }
    }
}
