namespace Kiem.UI.Services;

/// <summary>Questions on top of the page. One at a time; leaving the page counts as cancelling.</summary>
public sealed class Dialogs
{
    public sealed record Question(string Title, string? Text, IReadOnlyList<string> Choices, string Ok, string? Cancel, int? Number)
    {
        internal TaskCompletionSource<int?> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public Question? Current { get; private set; }
    public event Action? Changed;

    Task<int?> Show(Question q)
    {
        Close(null);
        Current = q;
        Changed?.Invoke();
        return q.Answer.Task;
    }
    public void Close(int? answer)
    {
        if (Current is not { } q) return;
        Current = null;
        Changed?.Invoke();
        q.Answer.TrySetResult(answer);
    }

    public Task Tell(string title, string? text = null) => Show(new(title, text, [], Core.Texts.Ok, null, null));
    public async Task<bool> Ask(string title, string text, string ok) => await Show(new(title, text, [], ok, Core.Texts.Cancel, null)) is not null;
    /// <summary>The index of the chosen option.</summary>
    public Task<int?> Choose(string title, params string[] choices) => Show(new(title, null, choices, "", Core.Texts.Cancel, null));
    public Task<int?> AskNumber(string title, string text, int value) => Show(new(title, text, [], Core.Texts.Save, Core.Texts.Cancel, value));
}
