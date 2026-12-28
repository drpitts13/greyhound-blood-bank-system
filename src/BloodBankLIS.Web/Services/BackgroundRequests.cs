namespace BloodBankLIS.Web.Services;

/// <summary>
/// Marks API calls a screen makes on a timer. The API does not count them as activity,
/// so an unattended screen still reaches the idle sign-out.
/// </summary>
public static class BackgroundRequests
{
    public const string Header = "X-Background-Refresh";

    private static readonly AsyncLocal<bool> Current = new();

    public static bool Active => Current.Value;

    public static async Task RunAsync(Func<Task> work)
    {
        var before = Current.Value;
        Current.Value = true;
        try
        {
            await work();
        }
        finally
        {
            Current.Value = before;
        }
    }
}
