using System.Text.Json;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using Xunit;

namespace BloodBankLIS.Domain.Tests;

public sealed class HeldChangeRuleTests
{
    private static JsonElement? Json(string? text) => text is null ? null : JsonDocument.Parse(text).RootElement;

    [Theory]
    [InlineData(null, """{"isActive":false}""", false)]
    [InlineData("""{"isActive":false}""", """{"isActive":false}""", false)]
    [InlineData("""{"isActive":false}""", """{"isActive":true}""", true)]
    [InlineData("""{"isActive":true}""", """{"isActive":false}""", true)]
    [InlineData("""{"value":"1"}""", """{"value":"2"}""", true)]
    [InlineData(null, null, true)]
    public void OnlyARecordInUse_NeedsApproval(string? before, string? after, bool expected) => Assert.Equal(expected, HeldChangeRule.TakesEffect(Json(before), Json(after)));

    [Fact]
    public void Compare_LeavesOutBookkeeping_AndIgnoresTheOrderOfLists()
    {
        var found = HeldChangeRule.Compare("""{"id":1,"version":1,"name":"A","choices":["x","y"],"on":false}""", """{"id":1,"version":2,"changeReason":"r","name":"B","choices":["y","x"],"on":true}""");
        Assert.Equal([new FieldDifference("name", "A", "B"), new FieldDifference("on", "No", "Yes")], found);
        Assert.False(HeldChangeRule.HasMoved("""{"id":1,"version":1,"a":null}""", """{"id":1,"version":3}"""));
    }

    [Fact]
    public void TheRequester_CannotApprove()
    {
        var change = new HeldChange { RequestedBy = "Chief" };
        Assert.NotNull(HeldChangeRule.DecideProblem(change, "chief"));
        Assert.Null(HeldChangeRule.DecideProblem(change, "other"));
        change.State = HeldChangeState.Rejected;
        Assert.NotNull(HeldChangeRule.DecideProblem(change, "other"));
    }

    [Fact]
    public void Label_ReadsAsWords() => Assert.Equal("Default shelf life hours", HeldChangeRule.Label("defaultShelfLifeHours"));
}
