using BloodBankLIS.Application.Billing;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Pages;

namespace BloodBankLIS.Help.Tests;

/// <summary>Billing says once why the DFTs are not sent when every row waits for the same reason (end-user testing loop 3 tick 131).</summary>
public class BillingSharedDftReasonTests
{
    private static BillingEventDto Charge(long id, string? note, BillingEventStatus status = BillingEventStatus.Pending) =>
        new(id, null, "BB-SCREEN", BillingTriggerType.TestVerified, "TestResult", id, 1, DateTime.UtcNow, 55m,
            BillingChargeSourceKind.TestService, id, null, $"k{id}", status, null, null, null, null)
        { DftWaitingNote = note };

    private const string NoInterface = "No enabled outbound interface is set up to send it. It sends once one is.";

    // TEST-BB-1482: two or more unsent DFTs sharing one reason give that reason once and each row only "Not sent, queued N d";
    // one unsent DFT, different reasons, or cancelled rows keep the full note on the row.
    [Fact]
    public void SharedWaitingReason_OnlyWhenEveryUnsentDftWaitsForTheSameReason()
    {
        var same = new[] { Charge(1, $"Not sent, queued 46 d: {NoInterface}"), Charge(2, $"Not sent, queued 3 d: {NoInterface}"), Charge(3, null) };
        Assert.Equal(NoInterface, Billing.SharedWaitingReason(same));
        Assert.Equal("Not sent, queued 46 d", Billing.WaitingNoteHead(same[0].DftWaitingNote));

        Assert.Null(Billing.SharedWaitingReason([same[0]]));
        Assert.Null(Billing.SharedWaitingReason([same[0], Charge(4, "Not sent, queued 1 d: The receiver rejected it.")]));
        Assert.Null(Billing.SharedWaitingReason([same[0], Charge(5, $"Not sent, queued 2 d: {NoInterface}", BillingEventStatus.Cancelled)]));
    }
}
