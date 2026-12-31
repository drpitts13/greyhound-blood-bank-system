using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using static BloodBankLIS.Application.Compliance.DashboardQueueCatalog;

namespace BloodBankLIS.Application.Tests;

// TEST-BB-310: role-focused home. Urgent work leads whatever the focus; a failed load is never shown as clear.
public class DashboardHomeTests
{
    private static readonly IReadOnlyList<Card> AllCards = Select(_ => true);

    private static DashboardCardState State(string key, int? count, string? note = null) =>
        new(AllCards.Single(c => c.Key == key), count, note);

    /// <summary>A person may order and hide queues, but never hide what is overdue or a safety matter.</summary>
    [Fact]
    public void Personal_OrdersAndHidesQueues_ButNeverUrgentWork()
    {
        var layout = DashboardHome.Arrange([State(PendingTests, 7), State(BloodOrders, 2), State(AntibodyWorkups, 1), State(Reactions, 3)], WorkFocus.Everything);
        var (mine, hidden) = DashboardHome.Personal(layout, [AntibodyWorkups, BloodOrders], new HashSet<string> { PendingTests, Reactions });
        Assert.Equal([Reactions], mine.Attention.Select(c => c.Card.Key));
        Assert.Equal(Reactions, mine.StartHere!.Card.Key);
        Assert.Equal([AntibodyWorkups, BloodOrders], mine.Queues.Select(c => c.Card.Key));
        Assert.Equal([PendingTests], hidden.Select(c => c.Card.Key));
        var (same, none) = DashboardHome.Personal(layout, [], new HashSet<string>());
        Assert.Equal(layout.Queues, same.Queues);
        Assert.Empty(none);
    }

    [Fact]
    public void InferFocus_OneDesk_PicksIt_SeveralOrNone_IsEverything()
    {
        Assert.Equal(WorkFocus.Bench, DashboardHome.InferFocus(Has(PermissionCodes.ResultEnter, PermissionCodes.SpecimenAccession)));
        Assert.Equal(WorkFocus.IssueDesk, DashboardHome.InferFocus(Has(PermissionCodes.IssueCreate)));
        Assert.Equal(WorkFocus.Supervisor, DashboardHome.InferFocus(Has(PermissionCodes.ResultVerify)));
        Assert.Equal(WorkFocus.Everything, DashboardHome.InferFocus(Has(PermissionCodes.ResultEnter, PermissionCodes.IssueCreate)));
        Assert.Equal(WorkFocus.Everything, DashboardHome.InferFocus(_ => true));
        Assert.Equal(WorkFocus.Everything, DashboardHome.InferFocus(_ => false));
    }

    [Fact]
    public void UrgentItems_LeadInUrgencyOrder_EvenOutsideTheFocus()
    {
        var layout = DashboardHome.Arrange(
        [
            State(PendingTests, 7),
            State(Retrospective, 2, "1 past due"),
            State(TemperatureExcursions, 1),
            State(Reactions, 3, "1 fatality follow-up")
        ], WorkFocus.Bench);

        Assert.Equal([TemperatureExcursions, Reactions, Retrospective], layout.Attention.Select(c => c.Card.Key));
        Assert.Equal(TemperatureExcursions, layout.StartHere!.Card.Key);
        Assert.Equal([PendingTests], layout.Queues.Select(c => c.Card.Key));
        Assert.Empty(layout.OtherDesks);
    }

    [Fact]
    public void WithoutUrgentItems_StartHere_IsTheFirstFocusQueueWithWork_InWorkflowOrder()
    {
        var layout = DashboardHome.Arrange(
        [
            State(Ready, 4),
            State(PendingSpecimens, 0),
            State(PendingTests, 5),
            State(SecondAbo, 1)
        ], WorkFocus.Bench);

        Assert.Empty(layout.Attention);
        Assert.Equal([PendingTests, SecondAbo], layout.Queues.Select(c => c.Card.Key));
        Assert.Equal(PendingTests, layout.StartHere!.Card.Key);
        Assert.Equal([PendingSpecimens], layout.Clear.Select(c => c.Card.Key));
        Assert.Equal([Ready], layout.OtherDesks.Select(c => c.Card.Key));
    }

    [Fact]
    public void FailedLoad_IsUnavailable_NeverClear_InAnyFocus()
    {
        foreach (var focus in DashboardHome.Choices)
        {
            var layout = DashboardHome.Arrange([State(InTransit, null), State(PendingTests, 0)], focus);

            Assert.Equal([InTransit], layout.Unavailable.Select(c => c.Card.Key));
            Assert.DoesNotContain(layout.Clear, c => c.Card.Key == InTransit);
            Assert.DoesNotContain(layout.OtherDesks, c => c.Card.Key == InTransit);
        }
    }

    // TEST-BB-1323 (end-user testing pass 296): a card counting none whose note names work left (excursions back in range
    // with their deviations open) is shown with its note among the queues, not listed as clear.
    [Fact]
    public void ZeroCount_WithANote_IsNotClear()
    {
        var layout = DashboardHome.Arrange(
            [State(TemperatureExcursions, 0, "2 back in range: close their deviations"), State(PendingTests, 0)], WorkFocus.Everything);

        Assert.Equal([TemperatureExcursions], layout.Queues.Select(c => c.Card.Key));
        Assert.Equal("2 back in range: close their deviations", layout.Queues[0].Note);
        Assert.Equal([PendingTests], layout.Clear.Select(c => c.Card.Key));
        Assert.Empty(layout.Attention);
    }

    [Fact]
    public void AllClear_HasNoStartHere()
    {
        var layout = DashboardHome.Arrange([State(PendingTests, 0), State(Ready, 0)], WorkFocus.Everything);

        Assert.Null(layout.StartHere);
        Assert.Equal(2, layout.Clear.Count);
        Assert.Empty(layout.OtherDesks);
    }

    [Fact]
    public void EveryPermittedCard_AppearsExactlyOnce_ForEveryFocus()
    {
        var states = AllCards.Select((c, i) => new DashboardCardState(c, i % 3 == 0 ? null : i % 3, i == 4 ? "1 overdue" : null)).ToList();
        foreach (var focus in DashboardHome.Choices)
        {
            var layout = DashboardHome.Arrange(states, focus);
            var shown = layout.Attention.Concat(layout.Queues).Concat(layout.Clear).Concat(layout.Unavailable).Concat(layout.OtherDesks)
                .Select(c => c.Card.Key).ToList();

            Assert.Equal(AllCards.Select(c => c.Key).OrderBy(k => k), shown.OrderBy(k => k));
        }
    }

    [Fact]
    public void EverythingFocus_HasNoOtherDesks()
    {
        var layout = DashboardHome.Arrange(AllCards.Select(c => new DashboardCardState(c, 1, null)), WorkFocus.Everything);

        Assert.Empty(layout.OtherDesks);
    }

    [Fact]
    public void RoutineNonZero_WithoutNote_IsNotAttention_ExceptForUrgentQueues()
    {
        var layout = DashboardHome.Arrange([State(Retrospective, 2), State(Handoff, 1)], WorkFocus.Supervisor);

        Assert.Equal([Handoff], layout.Attention.Select(c => c.Card.Key));
        Assert.Equal([Retrospective], layout.Queues.Select(c => c.Card.Key));
    }

    // TEST-BB-401: an open instrument failure or HL7 error needs attention whenever there is one, after storage,
    // reaction, and emergency follow-up items; zero is clear.
    [Fact]
    public void InterfaceFailures_AreAttention_WhenNonZero_AfterPatientSafetyItems()
    {
        var layout = DashboardHome.Arrange(
        [
            State(Hl7Errors, 2),
            State(InstrumentFailures, 1),
            State(Retrospective, 1, "1 past due"),
            State(PendingTests, 4)
        ], WorkFocus.Bench);

        Assert.Equal([Retrospective, InstrumentFailures, Hl7Errors], layout.Attention.Select(c => c.Card.Key));

        var clear = DashboardHome.Arrange([State(Hl7Errors, 0), State(InstrumentFailures, 0)], WorkFocus.Bench);
        Assert.Empty(clear.Attention);
    }

    private static Func<string, bool> Has(params string[] codes) => code => codes.Contains(code);
    // TEST-BB-423: near-expiry units are a queue on the issue desk and supervisor focus; reserved ones need attention.
    [Fact]
    public void NearExpiry_IsAnIssueDeskAndSupervisorQueue_AndReservedOnesNeedAttention()
    {
        var plain = DashboardHome.Arrange([State(NearExpiry, 3)], WorkFocus.IssueDesk);
        Assert.Contains(plain.Queues, c => c.Card.Key == NearExpiry);
        Assert.Contains(DashboardHome.Arrange([State(NearExpiry, 3)], WorkFocus.Bench).OtherDesks, c => c.Card.Key == NearExpiry);

        var reserved = DashboardHome.Arrange(
            [State(NearExpiry, 3, NearExpiryNote(1)), State(Disposition, 2)],
            WorkFocus.Supervisor);
        Assert.Equal(NearExpiry, reserved.Attention[0].Card.Key);
    }

    // TEST-BB-473: Expired on shelf is a card for discarders, needs attention whenever above zero (before near expiry),
    // and belongs to the issue desk and supervisor views.
    [Fact]
    public void ExpiredOnShelf_IsForDiscarders_AndNeedsAttentionAboveZero()
    {
        Assert.Contains(DashboardQueueCatalog.Select(c => c == PermissionCodes.InventoryDiscard),
            card => card.Key == DashboardQueueCatalog.ExpiredOnShelf && card.Href == "/inventory/discard-expired");
        Assert.DoesNotContain(DashboardQueueCatalog.Select(c => c == PermissionCodes.InventoryReceive),
            card => card.Key == DashboardQueueCatalog.ExpiredOnShelf);
        Assert.True(DashboardHome.InFocus(DashboardQueueCatalog.ExpiredOnShelf, WorkFocus.IssueDesk));
        Assert.True(DashboardHome.InFocus(DashboardQueueCatalog.ExpiredOnShelf, WorkFocus.Supervisor));
        Assert.False(DashboardHome.InFocus(DashboardQueueCatalog.ExpiredOnShelf, WorkFocus.Bench));

        var layout = DashboardHome.Arrange([State(NearExpiry, 3, NearExpiryNote(1)), State(ExpiredOnShelf, 2)], WorkFocus.IssueDesk);
        Assert.Equal([ExpiredOnShelf, NearExpiry], layout.Attention.Select(c => c.Card.Key));
        Assert.DoesNotContain(DashboardHome.Arrange([State(ExpiredOnShelf, 0)], WorkFocus.IssueDesk).Attention, c => c.Card.Key == ExpiredOnShelf);
    }

    // TEST-BB-914: Recalled units to pull is for whoever discards or releases stock, opens the Recalled board, belongs to
    // the issue desk and supervisor views, and needs attention whenever above zero, before expired on shelf.
    [Fact]
    public void RecalledToPull_IsForStockKeepers_AndNeedsAttentionAboveZero()
    {
        Assert.Contains(DashboardQueueCatalog.Select(c => c == PermissionCodes.InventoryDiscard),
            card => card.Key == DashboardQueueCatalog.RecalledToPull && card.Href == "/inventory?board=recalled");
        Assert.Contains(DashboardQueueCatalog.Select(c => c == PermissionCodes.InventoryRelease),
            card => card.Key == DashboardQueueCatalog.RecalledToPull);
        Assert.DoesNotContain(DashboardQueueCatalog.Select(c => c == PermissionCodes.ResultEnter),
            card => card.Key == DashboardQueueCatalog.RecalledToPull);
        Assert.True(DashboardHome.InFocus(DashboardQueueCatalog.RecalledToPull, WorkFocus.IssueDesk));
        Assert.True(DashboardHome.InFocus(DashboardQueueCatalog.RecalledToPull, WorkFocus.Supervisor));
        Assert.False(DashboardHome.InFocus(DashboardQueueCatalog.RecalledToPull, WorkFocus.Bench));

        var layout = DashboardHome.Arrange([State(ExpiredOnShelf, 2), State(RecalledToPull, 1)], WorkFocus.IssueDesk);
        Assert.Equal([RecalledToPull, ExpiredOnShelf], layout.Attention.Select(c => c.Card.Key));
        Assert.DoesNotContain(DashboardHome.Arrange([State(RecalledToPull, 0)], WorkFocus.IssueDesk).Attention, c => c.Card.Key == RecalledToPull);
    }

    // End-user testing pass 55: the Expired on shelf card says how long the oldest has been expired and where they are.
    [Fact]
    public void ExpiredOnShelfNote_SaysOldestAndWhere()
    {
        var now = new DateTime(2026, 11, 13, 7, 0, 0, DateTimeKind.Utc);
        ExpiredUnitDto Row(long id, DateTime expires, string? place) => new(id, $"W{id}", "RBC-LR", "Red cells", "O+", UnitStatus.Available, expires, place);

        Assert.Null(ExpiredOnShelfNote([], now));
        Assert.Equal("oldest expired 9 d ago; in Main Blood Bank Refrigerator",
            ExpiredOnShelfNote([Row(1, now.AddDays(-9.5), "Main Blood Bank Refrigerator"), Row(2, now.AddHours(-5), "main blood bank refrigerator")], now));
        Assert.Equal("oldest expired 5 h ago; in 2 places",
            ExpiredOnShelfNote([Row(1, now.AddHours(-5), "FRIDGE-1"), Row(2, now.AddHours(-1), "PLT-1")], now));
        Assert.Equal("oldest expired 40 min ago; no place recorded", ExpiredOnShelfNote([Row(1, now.AddMinutes(-40), null)], now));
    }

    // TEST-BB-934 (Cycle 698): the Recalled units to pull note says how long the oldest recall has waited and how many
    // are on the ward; none, no note; a unit with no recall time still counts for the ward.
    [Fact]
    public void RecalledToPullNote_SaysOldestAndOnTheWard()
    {
        var now = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);
        RecalledWorkItemDto Row(long id, DateTime? recalled, UnitStatus? was) => new(
            id, $"W{id}", AboGroup.O, RhType.Positive, now.AddDays(5), "RBC", null, null, "Recall", recalled, "tech1", was);

        Assert.Null(RecalledToPullNote([], now));
        Assert.Equal("oldest 3 h; 1 on the ward",
            RecalledToPullNote([Row(1, now.AddHours(-3), UnitStatus.Available), Row(2, now.AddMinutes(-20), UnitStatus.Issued)], now));
        Assert.Equal("oldest 20 min", RecalledToPullNote([Row(1, now.AddMinutes(-20), UnitStatus.Available)], now));
        Assert.Equal("2 on the ward", RecalledToPullNote([Row(1, null, UnitStatus.Issued), Row(2, null, UnitStatus.TransfusionStarted)], now));
    }

    // TEST-BB-507: Below minimum stock is for whoever keeps or issues stock, belongs to the issue desk and supervisor
    // views, names the largest shortfalls with what is on hand, and needs attention whenever a product is short.
    [Fact]
    public void LowStock_NamesTheShortfalls_AndNeedsAttention()
    {
        Assert.Contains(DashboardQueueCatalog.Select(c => c == PermissionCodes.IssueCreate),
            card => card.Key == DashboardQueueCatalog.LowStock && card.Href == "/inventory/minimum-stock");
        Assert.DoesNotContain(DashboardQueueCatalog.Select(c => c == PermissionCodes.ResultEnter), card => card.Key == DashboardQueueCatalog.LowStock);
        Assert.True(DashboardHome.InFocus(DashboardQueueCatalog.LowStock, WorkFocus.IssueDesk));
        Assert.True(DashboardHome.InFocus(DashboardQueueCatalog.LowStock, WorkFocus.Supervisor));
        Assert.False(DashboardHome.InFocus(DashboardQueueCatalog.LowStock, WorkFocus.Bench));

        MinimumStockRowDto Row(string code, AboGroup? abo, int onHand, int min) =>
            new(1, 7, code, abo, onHand, min, Math.Max(0, min - onHand));
        var rows = new[]
        {
            Row("RBC", AboGroup.O, 2, 6), Row("RBC", AboGroup.A, 4, 4), Row("PLT", null, 0, 2),
            Row("FFP", AboGroup.AB, 1, 2), Row("CRYO", null, 3, 4), Row("", AboGroup.B, 0, 1)
        };
        var (count, note) = DashboardQueueCatalog.LowStockCard(rows);
        Assert.Equal(5, count);
        Assert.Equal("RBC O: 2 of 6; PLT any ABO: 0 of 2; Product 7 B: 0 of 1 and 2 more", note);
        Assert.Equal((0, null), DashboardQueueCatalog.LowStockCard([Row("RBC", AboGroup.A, 4, 4)]));
        Assert.Equal("Product 7 B: 0 of 1", DashboardQueueCatalog.LowStockCard([Row("", AboGroup.B, 0, 1)]).Note);

        var layout = DashboardHome.Arrange([State(NearExpiry, 3, NearExpiryNote(1)), State(DashboardQueueCatalog.LowStock, count, note)], WorkFocus.IssueDesk);
        Assert.Equal([DashboardQueueCatalog.LowStock, NearExpiry], layout.Attention.Select(c => c.Card.Key));
    }

    // TEST-BB-589: Tubes due for discard is a card for whoever stores tubes, on the bench view, and a routine count:
    // it does not need attention on its own.
    [Fact]
    public void TubesDueForDiscard_IsForTubeStorers_OnTheBench_AndRoutine()
    {
        Assert.Contains(Select(c => c == PermissionCodes.SpecimenAccession),
            card => card.Key == TubesDueForDiscard && card.Href == "/specimens/store" && card.Label == "Tubes due for discard");
        Assert.DoesNotContain(Select(c => c == PermissionCodes.ResultEnter), card => card.Key == TubesDueForDiscard);
        Assert.True(DashboardHome.InFocus(TubesDueForDiscard, WorkFocus.Bench));
        Assert.False(DashboardHome.InFocus(TubesDueForDiscard, WorkFocus.IssueDesk));

        var layout = DashboardHome.Arrange([State(TubesDueForDiscard, 4)], WorkFocus.Bench);
        Assert.DoesNotContain(layout.Attention, c => c.Card.Key == TubesDueForDiscard);
    }

    // TEST-BB-623: Blood orders to prepare is a card for those who allocate, on the bench view; its note names rush orders
    // and those waiting for a specimen.
    [Fact]
    public void BloodOrders_IsForAllocators_WithRushAndSpecimenNotes()
    {
        Assert.Contains(Select(c => c == PermissionCodes.CompatibilityAllocate), card => card.Key == BloodOrders && card.Href == "/blood-orders");
        Assert.DoesNotContain(Select(c => c == PermissionCodes.ResultEnter), card => card.Key == BloodOrders);
        Assert.True(DashboardHome.InFocus(BloodOrders, WorkFocus.Bench));

        BloodBankLIS.Application.PatientWorkspace.BloodOrderToPrepareDto Row(bool rush, bool specimen) => new(
            1, "O1", 1, "P", "M", null, [], OrderPriority.Routine, rush, DateTime.UtcNow, "1 × RBC", 1, 0, 0, 1, specimen, null, "x", "/");
        Assert.Equal("1 rush; 1 needs a specimen", BloodOrdersNote([Row(true, true), Row(false, false)]));
        Assert.Null(BloodOrdersNote([Row(false, true)]));
        // TEST-BB-648 (note): orders inside the needed-by warning window are counted.
        Assert.Equal("1 needed soon", BloodOrdersNote([Row(false, true) with { NeededBySoon = true, NeededInMinutes = 20 }]));
        // TEST-BB-707 (note): orders that lost a reserved unit to expiry are counted.
        Assert.Equal("1 lost a reserved unit to expiry", BloodOrdersNote([Row(false, true) with { ExpiredReservations = ["Unit W1 expired."] }]));
    }

    // TEST-BB-1373 (end-user testing pass 334): with the reading interval not set, Temperature readings due carries a
    // note that readings are not tracked, so it is not listed as clear; with it set and nothing due, it is clear.
    [Fact]
    public void TemperatureReadings_NotTracked_IsNotClear()
    {
        BloodBankLIS.Application.Inventory.StorageLocationTemperatureDto Loc(bool notSet) =>
            new(1, "FRIDGE-1", "Main", 1m, 6m, 4m, DateTime.UtcNow.AddDays(-7), null, 35) { ReadingIntervalNotSet = notSet };
        var (count, note) = DashboardQueueCatalog.TemperatureReadingsCard([Loc(true)]);
        Assert.Equal((0, "not tracked: the reading interval is not set"), (count, note));
        var untracked = DashboardHome.Arrange([State(DashboardQueueCatalog.TemperatureReadingsDue, count, note)], WorkFocus.Everything);
        Assert.DoesNotContain(untracked.Clear, c => c.Card.Key == DashboardQueueCatalog.TemperatureReadingsDue);

        var (setCount, setNote) = DashboardQueueCatalog.TemperatureReadingsCard([Loc(false)]);
        Assert.Equal((0, (string?)null), (setCount, setNote));
        var tracked = DashboardHome.Arrange([State(DashboardQueueCatalog.TemperatureReadingsDue, setCount, setNote)], WorkFocus.Everything);
        Assert.Contains(tracked.Clear, c => c.Card.Key == DashboardQueueCatalog.TemperatureReadingsDue);
    }

    // TEST-BB-1374 (end-user testing pass 335): with specimen retention days not set, Tubes due for discard says it is
    // not tracked and is not listed as clear; with retention set and none due it is clear.
    [Fact]
    public void TubesDueForDiscard_NotTracked_IsNotClear()
    {
        var (count, note) = DashboardQueueCatalog.TubesDueForDiscardCard(0, 0);
        Assert.Equal((0, "not tracked: tube storage days are not set"), (count, note));
        Assert.DoesNotContain(DashboardHome.Arrange([State(DashboardQueueCatalog.TubesDueForDiscard, count, note)], WorkFocus.Everything).Clear,
            c => c.Card.Key == DashboardQueueCatalog.TubesDueForDiscard);
        Assert.Equal((0, (string?)null), DashboardQueueCatalog.TubesDueForDiscardCard(0, 14));
        Assert.Equal((3, (string?)null), DashboardQueueCatalog.TubesDueForDiscardCard(3, 14));
    }

    // TEST-BB-1494 (end-user testing loop 3 tick 144): the Start here card is not repeated as the first tile under it,
    // whether it came from Needs attention or from the queues; the other cards stay.
    [Fact]
    public void StartHereCard_NotRepeatedBelow()
    {
        var urgent = DashboardHome.Arrange([State(Reactions, 2), State(TemperatureExcursions, 1), State(PendingTests, 3)], WorkFocus.Everything);
        var below = DashboardHome.BelowStartHere(urgent.Attention, urgent.StartHere);
        Assert.DoesNotContain(urgent.StartHere!, below);
        Assert.Equal(urgent.Attention.Count - 1, below.Count);

        var calm = DashboardHome.Arrange([State(PendingTests, 3)], WorkFocus.Everything);
        Assert.Empty(DashboardHome.BelowStartHere(calm.Queues, calm.StartHere));
    }
}
