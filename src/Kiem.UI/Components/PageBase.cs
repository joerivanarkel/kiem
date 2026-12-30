using Kiem.Core;
using Kiem.UI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Kiem.UI.Components;

public abstract class PageBase : ComponentBase
{
    [Inject] protected IGarden Garden { get; set; } = null!;
    [Inject] protected IDevice Device { get; set; } = null!;
    [Inject] protected Dialogs Dialogs { get; set; } = null!;
    [Inject] protected NavigationManager Nav { get; set; } = null!;
    [Inject] protected IJSRuntime Js { get; set; } = null!;

    protected static string Pic(string name) => $"_content/Kiem.UI/plants/{name}.svg";

    /// <summary>Changes data off the UI thread. False, with a message, when it could not be saved.</summary>
    protected async Task<bool> Change(Action<Store> change)
    {
        try { await Task.Run(() => Garden.Do(change)); return true; }
        catch (Exception e) { Console.Error.WriteLine(e); await Dialogs.Tell(Texts.NoSpace); return false; }
    }

    /// <summary>One step back in the history, or to the given page when Kiem was opened right here.</summary>
    protected async Task Back(string otherwise) { if (!await Js.InvokeAsync<bool>("kiem.back")) Nav.NavigateTo(otherwise, replace: true); }
}

/// <summary>A page that redraws itself whenever a habit changes, wherever that happened.</summary>
public abstract class LivePage : PageBase, IDisposable
{
    protected DateOnly Today { get; private set; }
    /// <summary>Reads what the page shows.</summary>
    protected abstract void Load();

    void Reload() { Today = Garden.Today; Load(); }
    void OnChanged() => _ = InvokeAsync(() => { Reload(); StateHasChanged(); });
    protected override void OnInitialized() => Garden.Changed += OnChanged;
    protected override void OnParametersSet() => Reload();
    public void Dispose() => Garden.Changed -= OnChanged;
}
