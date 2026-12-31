using BloodBankLIS.Web.Components.Shared;
using BloodBankLIS.Web.Security;
using BloodBankLIS.Web.Services;
using Bunit;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;

namespace BloodBankLIS.Help.Tests;

public class SignInKeeperTests : BunitContext
{
    private static SignInKeeper Keeper() => new(new EphemeralDataProtectionProvider(), new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public void Ticket_WorksOnce()
    {
        var keeper = Keeper();
        var ticket = keeper.Issue(new("session-1", "BENCH-1"));
        Assert.DoesNotContain("session-1", ticket);
        Assert.Equal("session-1", keeper.Take(ticket)?.SessionToken);
        Assert.Null(keeper.Take(ticket));
        Assert.Null(keeper.Take("made-up"));
    }

    [Fact]
    public void Cookie_HidesTheSession_AndAChangedOrForeignOneIsRefused()
    {
        var keeper = Keeper();
        var cookie = keeper.Protect(new("session-1", "BENCH-1"));
        Assert.DoesNotContain("session-1", cookie);
        Assert.Equal(new KeptSignIn("session-1", "BENCH-1"), keeper.Read(cookie));
        Assert.Null(keeper.Read(cookie[..^4] + "AAAA"));
        Assert.Null(Keeper().Read(cookie));
        Assert.Null(keeper.Read(null));
    }

    [Fact]
    public void RestoredWhileLocked_HoldsThePageUntilUnlocked()
    {
        var session = new UserSession(new DevModeState());
        session.SignIn("tech1", "Tech One", null, [], 0, "session-1");
        session.RestoreLocked();
        Assert.True(session is { IsLocked: true, HoldPage: true });
        session.SetLocked(false);
        Assert.False(session.HoldPage);
    }

    [Fact]
    public void NextSteps_ShowAfterSuccessOnly()
    {
        var ok = Render<Outcome>(p => p.Add(o => o.Value, Feedback.Succeed("Unit issued.").Then(("Record ward receipt", "/issuing?desk=receipt"), (null, "/printing"))));
        Assert.Equal("/issuing?desk=receipt", Assert.Single(ok.FindAll(".bb-next a")).GetAttribute("href"));
        Assert.Equal("status", ok.Find(".alert-success").GetAttribute("role"));
        var bad = Render<Outcome>(p => p.Add(o => o.Value, Feedback.Fail("No.").Then(("Go on", "/"))));
        Assert.Empty(bad.FindAll("a"));
        Assert.Equal("alert", bad.Find(".alert-danger").GetAttribute("role"));
    }

    [Fact]
    public void ListMemory_KeepsTheNewestLists()
    {
        var memory = new ListMemory();
        for (var i = 0; i < 45; i++) memory.Keep($"list {i}", new Dictionary<string, string?> { ["n"] = i.ToString() });
        Assert.Null(memory.Find("list 0"));
        Assert.Equal("44", memory.Find("list 44")!["n"]);
    }
}
