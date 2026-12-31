using Microsoft.JSInterop;

namespace BloodBankLIS.Web.Services;

/// <summary>Offers to take back a small, non-clinical change for a few seconds, such as a removed saved filter. Records are never changed this way.</summary>
public sealed class UndoService
{
    public event Action? Changed;

    public string? Text { get; private set; }

    /// <summary>Tells one offer from the next, so an old timer does not close a new offer.</summary>
    public int Number { get; private set; }

    private Func<Task>? _undo;

    public void Offer(string text, Func<Task> undo)
    {
        (Text, _undo) = (text, undo);
        Number++;
        Changed?.Invoke();
    }

    public async Task TakeAsync()
    {
        var undo = _undo;
        Close();
        if (undo is not null) await undo();
    }

    public void Close()
    {
        (Text, _undo) = (null, null);
        Changed?.Invoke();
    }
}

public static class JsConfirmExtensions
{
    /// <summary>The one confirmation window every page uses. The answer is no when the window cannot be shown.</summary>
    public static async Task<bool> ConfirmAsync(this IJSRuntime js, string question, string yes, string no = "Cancel", string? detail = null, bool danger = true)
    {
        try
        {
            return await js.InvokeAsync<bool>("bbConfirm.ask", new { question, yes, no, detail, danger });
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            return false;
        }
    }
}
