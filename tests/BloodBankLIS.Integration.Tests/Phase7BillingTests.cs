using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.HL7.Messaging;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

// Not a shared class fixture: charge rules are global matchers, so each test needs an
// isolated database to assert exact charge counts.
public class Phase7BillingTests : IDisposable
{
    private readonly SqliteContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private BillingService Billing(
        BloodBankDbContext c,
        CapturingPublisher? publisher = null,
        IRepository<Patient>? patients = null,
        IRepository<Hl7MessageLog>? messages = null,
        FacilityPolicyService? policy = null,
        IRepository<OrderAction>? orderActions = null,
        IRepository<ActionDefinition>? actionDefinitions = null,
        bool returns = false) =>
        new(new EfRepository<BillingEvent>(c), new EfRepository<ChargeRule>(c), new EfRepository<ChargeCode>(c),
            new EfRepository<TestServiceBilling>(c), new EfRepository<ProductBilling>(c),
            new EfRepository<TestResult>(c), new EfRepository<Issue>(c), new EfRepository<BloodUnit>(c),
            new EfRepository<ProductType>(c), c, _factory.Clock, _factory.CurrentUser,
            new AuditWriter(c, _factory.Clock, _factory.CurrentUser),
            publisher ?? new CapturingPublisher(),
            patients: patients,
            messages: messages,
            orderActions: orderActions,
            actionDefinitions: actionDefinitions,
            policy: policy,
            returns: returns ? new EfRepository<Return>(c) : null,
            transfusions: returns ? new EfRepository<TransfusionEvent>(c) : null);

    private async Task<long> SeedChargeCodeAsync(BloodBankDbContext c, string code, decimal amount)
    {
        var chargeCode = new ChargeCode { Code = code, Description = code, DefaultAmount = amount };
        c.ChargeCodes.Add(chargeCode);
        await c.SaveChangesAsync();
        return chargeCode.Id;
    }

    private async Task<long> SeedChargeRuleAsync(BloodBankDbContext c, BillingTriggerType trigger, string? key, string code, decimal amount)
    {
        var chargeCodeId = await SeedChargeCodeAsync(c, code, amount);
        c.ChargeRules.Add(new ChargeRule { TriggerType = trigger, TriggerKey = key, ChargeCodeId = chargeCodeId });
        await c.SaveChangesAsync();
        return chargeCodeId;
    }

    private async Task<long> CreateVerifiedResultAsync(BloodBankDbContext c, string mrn, string testCode)
    {
        var patient = new Patient
        {
            MedicalRecordNumber = mrn,
            LastName = "Bill",
            FirstName = "Test",
            DateOfBirth = new DateOnly(1981, 2, 3),
            Sex = Sex.Male
        };
        c.Patients.Add(patient);
        await c.SaveChangesAsync();

        var specimen = new Specimen
        {
            AccessionNumber = $"ACC-{mrn}",
            PatientId = patient.Id,
            SpecimenType = "EDTA",
            CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
            Status = SpecimenStatus.Accepted
        };
        c.Specimens.Add(specimen);
        await c.SaveChangesAsync();

        var result = new TestResult
        {
            SpecimenId = specimen.Id,
            PatientId = patient.Id,
            TestCode = testCode,
            Value = "O POS",
            Status = ResultStatus.Verified,
            VerifiedBy = "tech",
            VerifiedUtc = _factory.Clock.UtcNow
        };
        c.TestResults.Add(result);
        await c.SaveChangesAsync();
        return result.Id;
    }

    private async Task<long> CreateIssuedUnitAsync(BloodBankDbContext c, string mrn, string productCode, string? isbtProductCode)
    {
        var patient = new Patient
        {
            MedicalRecordNumber = mrn,
            LastName = "Bill",
            FirstName = "Issue",
            DateOfBirth = new DateOnly(1979, 6, 8),
            Sex = Sex.Female
        };
        c.Patients.Add(patient);
        await c.SaveChangesAsync();

        var product = new ProductType
        {
            ProductCode = productCode,
            Name = productCode,
            Isbt128ProductCode = isbtProductCode
        };
        c.ProductTypes.Add(product);
        await c.SaveChangesAsync();

        var unit = new BloodUnit
        {
            UnitNumber = $"U-{mrn}",
            ProductTypeId = product.Id,
            ProductDescriptionCode = isbtProductCode,
            ExpiresUtc = _factory.Clock.UtcNow.AddDays(20),
            Status = UnitStatus.Issued
        };
        c.BloodUnits.Add(unit);
        await c.SaveChangesAsync();

        var issue = new Issue
        {
            BloodProductId = unit.Id,
            PatientId = patient.Id,
            IssuedUtc = _factory.Clock.UtcNow,
            IssuedBy = "tech"
        };
        c.Issues.Add(issue);
        await c.SaveChangesAsync();
        return issue.Id;
    }

    [Fact]
    public async Task CaptureForResult_CreatesPendingChargeFromMatchingRule()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, "ABORH", "BILL-ABORH-1", 35m);
            resultId = await CreateVerifiedResultAsync(setup, "BILL-100", "ABORH");
        }

        await using var context = _factory.Create();
        var result = await Billing(context).CaptureForResultAsync(resultId);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(result.Value!);
        Assert.Equal(BillingEventStatus.Pending, charge.Status);
        Assert.Equal(35m, charge.Amount);
        Assert.Equal("BILL-ABORH-1", charge.BillingCode);
        Assert.Equal(BillingChargeSourceKind.ChargeRule, charge.SourceKind);
        Assert.Equal(nameof(TestResult), charge.TriggerEntityType);
    }

    [Fact]
    public async Task CaptureForResult_IsIdempotentOnRepeatedTrigger()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, "ABORH", "BILL-ABORH-2", 35m);
            resultId = await CreateVerifiedResultAsync(setup, "BILL-200", "ABORH");
        }

        await using (var c1 = _factory.Create())
        {
            await Billing(c1).CaptureForResultAsync(resultId);
        }

        await using (var c2 = _factory.Create())
        {
            var second = await Billing(c2).CaptureForResultAsync(resultId);
            Assert.True(second.Succeeded);
            Assert.Empty(second.Value!); // dedupe prevents a second charge
        }

        await using var verify = _factory.Create();
        var count = await verify.BillingEvents.CountAsync(e => e.TriggerEntityId == resultId && e.TriggerEntityType == nameof(TestResult));
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task CaptureForResult_NoMatchingRule_CreatesNothing()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, "ABORH", "BILL-ABORH-3", 35m);
            resultId = await CreateVerifiedResultAsync(setup, "BILL-300", "SOMETHING-ELSE");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var result = await Billing(context, publisher).CaptureForResultAsync(resultId);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Value!);
        Assert.Empty(publisher.Published);
    }

    [Fact]
    public async Task CaptureForResult_CatchAllRule_MatchesAnyKey()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, null, "BILL-ANY-TEST", 10m);
            resultId = await CreateVerifiedResultAsync(setup, "BILL-350", "WHATEVER");
        }

        await using var context = _factory.Create();
        var result = await Billing(context).CaptureForResultAsync(resultId);

        Assert.True(result.Succeeded);
        Assert.Single(result.Value!);
    }

    [Fact]
    public async Task CaptureForResult_TestCatalogMatch_CreatesChargeAndQueuesDft()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            var chargeCodeId = await SeedChargeCodeAsync(setup, "CAT-ABORH", 12.50m);
            setup.TestServiceBillings.Add(new TestServiceBilling
            {
                ChargeCodeId = chargeCodeId,
                TestCode = "ABORH",
                Trigger = BillingTriggerType.TestVerified
            });
            await setup.SaveChangesAsync();
            resultId = await CreateVerifiedResultAsync(setup, "BILL-CAT-1", "ABORH");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var result = await Billing(context, publisher).CaptureForResultAsync(resultId);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(result.Value!);
        Assert.Equal("CAT-ABORH", charge.BillingCode);
        Assert.Equal(12.50m, charge.Amount);
        Assert.Equal(BillingChargeSourceKind.TestService, charge.SourceKind);
        Assert.NotNull(charge.ChargeCodeId);
        Assert.Single(publisher.Published);
        Assert.Equal(charge.Id, publisher.Published[0].Id);
    }

    [Fact]
    public async Task CaptureForResult_CatalogSnapshotsChargeCodeAmount()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            var chargeCodeId = await SeedChargeCodeAsync(setup, "CAT-DAT", 18.00m);
            setup.TestServiceBillings.Add(new TestServiceBilling
            {
                ChargeCodeId = chargeCodeId,
                TestCode = "DAT",
                Trigger = BillingTriggerType.TestVerified
            });
            await setup.SaveChangesAsync();
            resultId = await CreateVerifiedResultAsync(setup, "BILL-CAT-2", "DAT");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var result = await Billing(context, publisher).CaptureForResultAsync(resultId);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(result.Value!);
        Assert.Equal(18.00m, charge.Amount);
        Assert.Equal("CAT-DAT", charge.BillingCode);
        Assert.Single(publisher.Published);
    }

    [Fact]
    public async Task CaptureForResult_CatalogPreferred_SkipsOverlappingChargeRule()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, "ABORH", "RULE-ABORH", 35m);
            var catalogCodeId = await SeedChargeCodeAsync(setup, "CAT-ABORH-2", 40m);
            setup.TestServiceBillings.Add(new TestServiceBilling
            {
                ChargeCodeId = catalogCodeId,
                TestCode = "ABORH",
                Trigger = BillingTriggerType.TestVerified
            });
            await setup.SaveChangesAsync();
            resultId = await CreateVerifiedResultAsync(setup, "BILL-BOTH", "ABORH");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var result = await Billing(context, publisher).CaptureForResultAsync(resultId);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(result.Value!);
        Assert.Equal(BillingChargeSourceKind.TestService, charge.SourceKind);
        Assert.Equal("CAT-ABORH-2", charge.BillingCode);
        Assert.Single(publisher.Published);
    }

    [Fact]
    public async Task CaptureForIssue_ProductCatalogMatchesIsbtNotInternalCode()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            var chargeCodeId = await SeedChargeCodeAsync(setup, "CAT-E0336", 250m);
            setup.ProductBillings.Add(new ProductBilling
            {
                ChargeCodeId = chargeCodeId,
                IsbtProductCode = "E0336",
                Trigger = BillingTriggerType.UnitIssued
            });
            await setup.SaveChangesAsync();
            issueId = await CreateIssuedUnitAsync(setup, "BILL-ISSUE-1", "RBC-LR", "E0336");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var result = await Billing(context, publisher).CaptureForIssueAsync(issueId);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(result.Value!);
        Assert.Equal("CAT-E0336", charge.BillingCode);
        Assert.Equal(BillingChargeSourceKind.Product, charge.SourceKind);
        Assert.Equal(250m, charge.Amount);
        Assert.Single(publisher.Published);
    }

    // TEST-BB-1115 (end-user testing pass 101): an issue charge whose unit came back without a transfusion is flagged
    // returned unused in the review queue, not cancelled; one whose unit was not returned is not flagged.
    [Fact]
    public async Task IssueCharge_UnitReturnedUnused_IsFlaggedForReview()
    {
        long returnedIssue, keptIssue;
        var code = $"RET-{Guid.NewGuid():N}"[..12].ToUpperInvariant();
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, $"{code}A", code, 200m);
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, $"{code}B", $"{code}K", 200m);
            returnedIssue = await CreateIssuedUnitAsync(setup, $"BILL-RET-{code}", $"{code}A", null);
            keptIssue = await CreateIssuedUnitAsync(setup, $"BILL-KEEP-{code}", $"{code}B", null);
        }

        await using var c = _factory.Create();
        Assert.True((await Billing(c).CaptureForIssueAsync(returnedIssue)).Succeeded);
        Assert.True((await Billing(c).CaptureForIssueAsync(keptIssue)).Succeeded);
        var issue = await c.Issues.SingleAsync(i => i.Id == returnedIssue);
        var back = _factory.Clock.UtcNow.AddMinutes(20);
        c.Returns.Add(new Return { IssueId = issue.Id, BloodProductId = issue.BloodProductId, ReturnedUtc = back, Reason = "Not needed" });
        await c.SaveChangesAsync();

        var queue = await Billing(c, returns: true).ListReviewQueueDtosAsync();
        Assert.Equal(back, Assert.Single(queue, d => d.BillingCode == code && d.TriggerEntityId == returnedIssue).ReturnedUnusedUtc);
        Assert.Null(Assert.Single(queue, d => d.BillingCode == $"{code}K" && d.TriggerEntityId == keptIssue).ReturnedUnusedUtc);
        Assert.Equal(BillingEventStatus.Pending, Assert.Single(queue, d => d.BillingCode == code && d.TriggerEntityId == returnedIssue).Status);
    }

    [Fact]
    public async Task CaptureForIssue_ChargeRuleStillMatchesInternalProductCode()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, "RBC-LR", "RULE-RBC", 200m);
            issueId = await CreateIssuedUnitAsync(setup, "BILL-ISSUE-2", "RBC-LR", "E0336");
        }

        await using var context = _factory.Create();
        var result = await Billing(context).CaptureForIssueAsync(issueId);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(result.Value!);
        Assert.Equal("RULE-RBC", charge.BillingCode);
        Assert.Equal(BillingChargeSourceKind.ChargeRule, charge.SourceKind);
    }

    [Fact]
    public async Task Return_CancelsOpenIssueCharge_AndLeavesExported()
    {
        long openIssueId;
        long exportedIssueId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, "RBC-LR", "RULE-RET", 200m);
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, "RBC-LR2", "RULE-RET2", 200m);
            openIssueId = await CreateIssuedUnitAsync(setup, "BILL-RET-OPEN", "RBC-LR", "E0336");
            exportedIssueId = await CreateIssuedUnitAsync(setup, "BILL-RET-EXP", "RBC-LR2", "E0337");
        }

        await using (var context = _factory.Create())
        {
            var billing = Billing(context);
            var open = await billing.CaptureForIssueAsync(openIssueId);
            var exported = await billing.CaptureForIssueAsync(exportedIssueId);
            Assert.True(open.Succeeded);
            Assert.True(exported.Succeeded);
            exported.Value!.Single().Status = BillingEventStatus.Exported;
            await context.SaveChangesAsync();

            var cancelled = await billing.CancelOpenIssueChargesForReturnAsync(openIssueId, "Returned unused");
            Assert.True(cancelled.Succeeded);
            Assert.Equal(1, cancelled.Value);
            Assert.False(cancelled.HasWarnings);

            var left = await billing.CancelOpenIssueChargesForReturnAsync(exportedIssueId, "Returned unused");
            Assert.True(left.Succeeded);
            Assert.Equal(0, left.Value);
            Assert.Contains(left.Warnings, w => w.Code == BillingService.ExportedIssueChargeRemains);
        }

        await using var verify = _factory.Create();
        var openCharge = await verify.BillingEvents.SingleAsync(e => e.TriggerEntityId == openIssueId);
        var exportedCharge = await verify.BillingEvents.SingleAsync(e => e.TriggerEntityId == exportedIssueId);
        Assert.Equal(BillingEventStatus.Cancelled, openCharge.Status);
        Assert.Equal("Returned unused", openCharge.CancellationReason);
        Assert.Equal(BillingEventStatus.Exported, exportedCharge.Status);
        Assert.Null(exportedCharge.CancellationReason);
    }

    [Fact]
    public async Task Invalidate_CancelsOpenTestCharge_AndLeavesExported()
    {
        long openResultId;
        long exportedResultId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, "ABORH", "RULE-INV", 25m);
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, "ABORH2", "RULE-INV2", 25m);
            openResultId = await CreateVerifiedResultAsync(setup, "BILL-INV-OPEN", "ABORH");
            exportedResultId = await CreateVerifiedResultAsync(setup, "BILL-INV-EXP", "ABORH2");
        }

        await using (var context = _factory.Create())
        {
            var billing = Billing(context);
            var blank = await billing.CancelOpenTestChargesForInvalidationAsync(openResultId, " ");
            Assert.False(blank.Succeeded);

            var open = await billing.CaptureForResultAsync(openResultId);
            var exported = await billing.CaptureForResultAsync(exportedResultId);
            Assert.True(open.Succeeded);
            Assert.True(exported.Succeeded);
            exported.Value!.Single().Status = BillingEventStatus.Exported;
            await context.SaveChangesAsync();

            var cancelled = await billing.CancelOpenTestChargesForInvalidationAsync(openResultId, "Result invalidated");
            Assert.True(cancelled.Succeeded);
            Assert.Equal(1, cancelled.Value);
            Assert.False(cancelled.HasWarnings);

            var left = await billing.CancelOpenTestChargesForInvalidationAsync(exportedResultId, "Result invalidated");
            Assert.True(left.Succeeded);
            Assert.Equal(0, left.Value);
            Assert.Contains(left.Warnings, w => w.Code == BillingService.ExportedTestChargeRemains);
        }

        await using var verify = _factory.Create();
        var openCharge = await verify.BillingEvents.SingleAsync(e => e.TriggerEntityId == openResultId);
        var exportedCharge = await verify.BillingEvents.SingleAsync(e => e.TriggerEntityId == exportedResultId);
        Assert.Equal(BillingEventStatus.Cancelled, openCharge.Status);
        Assert.Equal("Result invalidated", openCharge.CancellationReason);
        Assert.Equal(BillingEventStatus.Exported, exportedCharge.Status);
        Assert.Null(exportedCharge.CancellationReason);
    }

    [Fact]
    public async Task CaptureForIssue_CatchAllRuleAndCatalog_CreatesSingleCatalogCharge()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, null, "RULE-ANY-ISSUE", 200m);
            var catalogCodeId = await SeedChargeCodeAsync(setup, "CAT-E0336-2", 250m);
            setup.ProductBillings.Add(new ProductBilling
            {
                ChargeCodeId = catalogCodeId,
                IsbtProductCode = "E0336",
                Trigger = BillingTriggerType.UnitIssued
            });
            await setup.SaveChangesAsync();
            issueId = await CreateIssuedUnitAsync(setup, "BILL-ISSUE-CATCH", "RBC-LR", "E0336");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var result = await Billing(context, publisher).CaptureForIssueAsync(issueId);

        Assert.True(result.Succeeded);
        var charge = Assert.Single(result.Value!);
        Assert.Equal(BillingChargeSourceKind.Product, charge.SourceKind);
        Assert.Equal("CAT-E0336-2", charge.BillingCode);
        Assert.Single(publisher.Published);
    }

    [Fact]
    public async Task CaptureForTransfusion_Completed_CreatesChargeFromCatalogAndRule()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitTransfused, "RBC-LR", "RULE-TX", 75m);
            var catalogCodeId = await SeedChargeCodeAsync(setup, "CAT-TX-E0336", 80m);
            setup.ProductBillings.Add(new ProductBilling
            {
                ChargeCodeId = catalogCodeId,
                IsbtProductCode = "E0336",
                Trigger = BillingTriggerType.UnitTransfused
            });
            await setup.SaveChangesAsync();
            issueId = await CreateIssuedUnitAsync(setup, "BILL-TX-1", "RBC-LR", "E0336");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var billing = Billing(context, publisher);

        var wasted = await billing.CaptureForTransfusionAsync(issueId, TransfusionDisposition.Wasted);
        Assert.True(wasted.Succeeded);
        Assert.Empty(wasted.Value!);

        // End-user testing pass 79: the service date is when the transfusion happened, not when it was charted.
        var transfusedAt = _factory.Clock.UtcNow.AddDays(-7);
        var completed = await billing.CaptureForTransfusionAsync(issueId, TransfusionDisposition.Completed, transfusedUtc: transfusedAt);
        Assert.True(completed.Succeeded);
        var charge = Assert.Single(completed.Value!);
        Assert.Equal(transfusedAt, charge.ServiceDateUtc);
        Assert.Equal(BillingChargeSourceKind.Product, charge.SourceKind);
        Assert.Equal("CAT-TX-E0336", charge.BillingCode);
        Assert.Equal(BillingTriggerType.UnitTransfused, charge.TriggerType);

        var again = await billing.CaptureForTransfusionAsync(issueId, TransfusionDisposition.Completed);
        Assert.True(again.Succeeded);
        Assert.Empty(again.Value!);
    }

    [Fact]
    public async Task CaptureForIssueAndTransfusion_AreSeparateCharges()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, "RBC-LR", "RULE-ISSUE", 200m);
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitTransfused, "RBC-LR", "RULE-TX2", 75m);
            issueId = await CreateIssuedUnitAsync(setup, "BILL-TX-2", "RBC-LR", "E0336");
        }

        await using var context = _factory.Create();
        var billing = Billing(context);
        var issued = await billing.CaptureForIssueAsync(issueId);
        var transfused = await billing.CaptureForTransfusionAsync(issueId, TransfusionDisposition.Completed);

        Assert.True(issued.Succeeded);
        Assert.True(transfused.Succeeded);
        Assert.Equal("RULE-ISSUE", Assert.Single(issued.Value!).BillingCode);
        Assert.Equal("RULE-TX2", Assert.Single(transfused.Value!).BillingCode);
    }

    [Fact]
    public async Task CaptureForIssue_SkippedWhenFacilityBillsOnTransfuse()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, "RBC-LR", "RULE-ISSUE-POL", 200m);
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitTransfused, "RBC-LR", "RULE-TX-POL", 75m);
            setup.SystemSettings.Add(new SystemSetting
            {
                Key = FacilityPolicyKeys.ProductChargeOnTransfuse,
                Value = "true",
                Category = "Billing"
            });
            await setup.SaveChangesAsync();
            issueId = await CreateIssuedUnitAsync(setup, "BILL-POL-TX", "RBC-LR", "E0336");
        }

        await using var context = _factory.Create();
        var billing = Billing(context, policy: new FacilityPolicyService(new EfRepository<SystemSetting>(context)));
        var issued = await billing.CaptureForIssueAsync(issueId);
        var transfused = await billing.CaptureForTransfusionAsync(issueId, TransfusionDisposition.Completed);

        Assert.True(issued.Succeeded);
        Assert.True(transfused.Succeeded);
        Assert.Empty(issued.Value!);
        Assert.Equal("RULE-TX-POL", Assert.Single(transfused.Value!).BillingCode);
    }

    [Fact]
    public async Task CaptureForTransfusion_SkippedWhenFacilityBillsOnIssue()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitIssued, "RBC-LR", "RULE-ISSUE-DEF", 200m);
            await SeedChargeRuleAsync(setup, BillingTriggerType.UnitTransfused, "RBC-LR", "RULE-TX-DEF", 75m);
            setup.SystemSettings.Add(new SystemSetting
            {
                Key = FacilityPolicyKeys.ProductChargeOnTransfuse,
                Value = "false",
                Category = "Billing"
            });
            await setup.SaveChangesAsync();
            issueId = await CreateIssuedUnitAsync(setup, "BILL-POL-ISS", "RBC-LR", "E0336");
        }

        await using var context = _factory.Create();
        var billing = Billing(context, policy: new FacilityPolicyService(new EfRepository<SystemSetting>(context)));
        var issued = await billing.CaptureForIssueAsync(issueId);
        var transfused = await billing.CaptureForTransfusionAsync(issueId, TransfusionDisposition.Completed);

        Assert.True(issued.Succeeded);
        Assert.True(transfused.Succeeded);
        Assert.Equal("RULE-ISSUE-DEF", Assert.Single(issued.Value!).BillingCode);
        Assert.Empty(transfused.Value!);
    }

    [Fact]
    public async Task CaptureForIssue_NoIsbtMatch_CreatesNothingFromCatalog()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            var chargeCodeId = await SeedChargeCodeAsync(setup, "CAT-E9999", 10m);
            setup.ProductBillings.Add(new ProductBilling
            {
                ChargeCodeId = chargeCodeId,
                IsbtProductCode = "E9999",
                Trigger = BillingTriggerType.UnitIssued
            });
            await setup.SaveChangesAsync();
            issueId = await CreateIssuedUnitAsync(setup, "BILL-ISSUE-3", "FFP", "E0701");
        }

        await using var context = _factory.Create();
        var publisher = new CapturingPublisher();
        var result = await Billing(context, publisher).CaptureForIssueAsync(issueId);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Value!);
        Assert.Empty(publisher.Published);
    }

    [Fact]
    public async Task CaptureForResult_TestCatalog_IsIdempotent()
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            var chargeCodeId = await SeedChargeCodeAsync(setup, "CAT-IDEM", 20m);
            setup.TestServiceBillings.Add(new TestServiceBilling
            {
                ChargeCodeId = chargeCodeId,
                TestCode = "ABSC",
                Trigger = BillingTriggerType.TestVerified
            });
            await setup.SaveChangesAsync();
            resultId = await CreateVerifiedResultAsync(setup, "BILL-IDEM", "ABSC");
        }

        await using (var c1 = _factory.Create())
        {
            var first = await Billing(c1).CaptureForResultAsync(resultId);
            Assert.Single(first.Value!);
        }

        await using (var c2 = _factory.Create())
        {
            var second = await Billing(c2).CaptureForResultAsync(resultId);
            Assert.Empty(second.Value!);
        }
    }

    [Fact]
    public async Task ReviewThenExport_AdvancesStatus()
    {
        long chargeId = await CaptureSingleChargeAsync("BILL-400", "ABORH", "BILL-ABORH-4");

        await using var context = _factory.Create();
        var billing = Billing(context);

        var reviewed = await billing.ReviewAsync(chargeId);
        Assert.True(reviewed.Succeeded);
        Assert.Equal(BillingEventStatus.Reviewed, reviewed.Value!.Status);
        Assert.Equal(_factory.CurrentUser.UserName, reviewed.Value.ReviewedBy);

        var exported = await billing.ExportAsync(chargeId);
        Assert.True(exported.Succeeded);
        Assert.Equal(BillingEventStatus.Exported, exported.Value!.Status);
        Assert.NotNull(exported.Value.ExportedUtc);
    }

    [Fact]
    public async Task Export_UnacceptedDft_StaysOnTheQueue()
    {
        long chargeId = await CaptureSingleChargeAsync("BILL-DFT-EXP", "ABORH", "BILL-ABORH-DFT-EXP");
        long messageId;
        await using (var setup = _factory.Create())
        {
            var log = new Hl7MessageLog
            {
                Direction = Hl7Direction.Outbound,
                MessageType = "DFT",
                TriggerEvent = "P03",
                MessageControlId = "DFT-UNACCEPTED",
                RawMessage = "MSH|^~\\&|BBLIS|LAB|EHR|HOSP|20260928120000||DFT^P03|DFT-UNACCEPTED|P|2.5",
                Status = Hl7MessageStatus.Received,
                ReceivedUtc = _factory.Clock.UtcNow
            };
            setup.Hl7Messages.Add(log);
            await setup.SaveChangesAsync();
            messageId = log.Id;
            var charge = await setup.BillingEvents.SingleAsync(e => e.Id == chargeId);
            charge.Hl7MessageId = messageId;
            charge.Status = BillingEventStatus.Reviewed;
            await setup.SaveChangesAsync();
        }

        await using (var blocked = _factory.Create())
        {
            var billing = Billing(blocked, messages: new EfRepository<Hl7MessageLog>(blocked));
            var exported = await billing.ExportAsync(chargeId);
            Assert.False(exported.Succeeded);
            Assert.Contains("not been accepted", exported.Error, StringComparison.OrdinalIgnoreCase);

            var row = Assert.Single(await billing.ListReviewQueueDtosAsync(), d => d.Id == chargeId);
            Assert.Equal(BillingEventStatus.Reviewed, row.Status);
            Assert.True(row.DftBlocksExport);
            Assert.Equal("DFT-UNACCEPTED", row.DftControlId);
        }

        await using var accepted = _factory.Create();
        var message = await accepted.Hl7Messages.SingleAsync(m => m.Id == messageId);
        message.Status = Hl7MessageStatus.Acked;
        await accepted.SaveChangesAsync();

        var released = await Billing(accepted, messages: new EfRepository<Hl7MessageLog>(accepted)).ExportAsync(chargeId);
        Assert.True(released.Succeeded, released.Error);
        Assert.Equal(BillingEventStatus.Exported, released.Value!.Status);
    }

    [Fact]
    public async Task Cancel_RequiresReason_AndWritesAuditEvent()
    {
        long chargeId = await CaptureSingleChargeAsync("BILL-500", "ABORH", "BILL-ABORH-5");

        await using (var context = _factory.Create())
        {
            var noReason = await Billing(context).CancelAsync(chargeId, "  ");
            Assert.False(noReason.Succeeded);
        }

        await using (var context = _factory.Create())
        {
            var cancelled = await Billing(context).CancelAsync(chargeId, "Duplicate order entered in error");
            Assert.True(cancelled.Succeeded);
            Assert.Equal(BillingEventStatus.Cancelled, cancelled.Value!.Status);
        }

        await using var verify = _factory.Create();
        var auditEvent = await verify.AuditEvents.FirstOrDefaultAsync(
            e => e.EntityType == nameof(BillingEvent)
                 && e.EntityId == chargeId
                 && e.EventType == AuditEventType.Billing
                 && e.Reason != null);
        Assert.NotNull(auditEvent);
        Assert.Contains("Duplicate", auditEvent!.Reason!);
    }

    [Fact]
    public async Task Cancel_UnsentDft_IsWithheldFromSend()
    {
        long chargeId = await CaptureSingleChargeAsync("BILL-DFT", "ABORH", "BILL-ABORH-DFT");
        long messageId;
        await using (var setup = _factory.Create())
        {
            var log = new Hl7MessageLog
            {
                Direction = Hl7Direction.Outbound,
                MessageType = "DFT",
                TriggerEvent = "P03",
                MessageControlId = "DFT-WITHHOLD",
                RawMessage = "MSH|^~\\&|BBLIS|LAB|EHR|HOSP|20260928120000||DFT^P03|DFT-WITHHOLD|P|2.5",
                Status = Hl7MessageStatus.Received,
                ReceivedUtc = _factory.Clock.UtcNow
            };
            setup.Hl7Messages.Add(log);
            await setup.SaveChangesAsync();
            messageId = log.Id;
            var charge = await setup.BillingEvents.SingleAsync(e => e.Id == chargeId);
            charge.Hl7MessageId = messageId;
            await setup.SaveChangesAsync();
        }

        await using (var context = _factory.Create())
        {
            var cancelled = await Billing(context, messages: new EfRepository<Hl7MessageLog>(context))
                .CancelAsync(chargeId, "Entered in error");
            Assert.True(cancelled.Succeeded);
            Assert.False(cancelled.HasWarnings);
        }

        await using var verify = _factory.Create();
        var message = await verify.Hl7Messages.SingleAsync(m => m.Id == messageId);
        Assert.Equal(Hl7MessageStatus.Processed, message.Status);
        Assert.Equal(BillingService.UnsentDftWithheldDetail, message.ErrorDetail);
        Assert.Equal(0, message.RetryCount);

        var sender = new Hl7OutboundSender(
            new EfRepository<Hl7MessageLog>(verify),
            new EfRepository<InterfaceEndpoint>(verify),
            new EfRepository<InterfaceErrorQueueItem>(verify),
            new Hl7OutboundClaimStore(verify, _factory.CurrentUser),
            verify,
            _factory.Clock);
        var send = await sender.SendOneAsync(messageId);
        Assert.False(send.Succeeded);
        Assert.Contains("withheld", send.Error);
        Assert.Equal(0, (await verify.Hl7Messages.SingleAsync(m => m.Id == messageId)).RetryCount);
    }

    [Fact]
    public async Task Review_NonPendingCharge_IsRejected()
    {
        long chargeId = await CaptureSingleChargeAsync("BILL-600", "ABORH", "BILL-ABORH-6");

        await using var context = _factory.Create();
        var billing = Billing(context);
        await billing.ReviewAsync(chargeId);

        var second = await billing.ReviewAsync(chargeId);
        Assert.False(second.Succeeded);
    }

    [Fact]
    public async Task ReviewQueueDtos_SurfaceMrnUnitAndQueuedDft()
    {
        await using var c = _factory.Create();
        var patient = new Patient
        {
            MedicalRecordNumber = "MRN-BILL-DTO",
            LastName = "Charge",
            FirstName = "Review",
            DateOfBirth = new DateOnly(1985, 1, 2),
            Sex = Sex.Female
        };
        c.Patients.Add(patient);
        await c.SaveChangesAsync();

        var specimen = new Specimen
        {
            AccessionNumber = "ACC-BILL-DTO",
            PatientId = patient.Id,
            SpecimenType = "EDTA",
            CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
            Status = SpecimenStatus.Accepted
        };
        c.Specimens.Add(specimen);
        var product = new ProductType { ProductCode = "RBC-LR", Name = "RBC-LR", Isbt128ProductCode = "E0336" };
        c.ProductTypes.Add(product);
        await c.SaveChangesAsync();

        var result = new TestResult
        {
            SpecimenId = specimen.Id,
            PatientId = patient.Id,
            TestCode = "ABSC",
            Value = "Negative",
            Status = ResultStatus.Verified,
            VerifiedBy = "tech2",
            VerifiedUtc = _factory.Clock.UtcNow
        };
        var unit = new BloodUnit
        {
            UnitNumber = "W000123BILLDTO",
            ProductTypeId = product.Id,
            ExpiresUtc = _factory.Clock.UtcNow.AddDays(20),
            Status = UnitStatus.Issued
        };
        c.TestResults.Add(result);
        c.BloodUnits.Add(unit);
        await c.SaveChangesAsync();

        var issue = new Issue
        {
            BloodProductId = unit.Id,
            PatientId = patient.Id,
            IssuedUtc = _factory.Clock.UtcNow,
            IssuedBy = "tech"
        };
        c.Issues.Add(issue);
        await c.SaveChangesAsync();

        var screenLog = new Hl7MessageLog
        {
            Direction = Hl7Direction.Outbound,
            MessageType = "DFT",
            TriggerEvent = "P03",
            MessageControlId = "CTRL-DFT-TEST-ABSC",
            RawMessage = "MSH|^~\\&|BBLIS||||20260101||DFT^P03|CTRL-DFT-TEST-ABSC|P|2.5",
            Status = Hl7MessageStatus.Received,
            ReceivedUtc = _factory.Clock.UtcNow
        };
        var issueLog = new Hl7MessageLog
        {
            Direction = Hl7Direction.Outbound,
            MessageType = "DFT",
            TriggerEvent = "P03",
            MessageControlId = "CTRL-DFT-TEST-ISSUE",
            RawMessage = "MSH|^~\\&|BBLIS||||20260101||DFT^P03|CTRL-DFT-TEST-ISSUE|P|2.5",
            Status = Hl7MessageStatus.Received,
            ReceivedUtc = _factory.Clock.UtcNow
        };
        c.Hl7Messages.AddRange(screenLog, issueLog);
        await c.SaveChangesAsync();

        c.BillingEvents.AddRange(
            new BillingEvent
            {
                BillingCode = "BB-SCREEN",
                TriggerType = BillingTriggerType.TestVerified,
                TriggerEntityType = nameof(TestResult),
                TriggerEntityId = result.Id,
                PatientId = patient.Id,
                ServiceDateUtc = _factory.Clock.UtcNow,
                Amount = 55m,
                SourceKind = BillingChargeSourceKind.TestService,
                SourceId = 1,
                Hl7MessageId = screenLog.Id,
                DedupeKey = "dto-absc",
                Status = BillingEventStatus.Pending
            },
            new BillingEvent
            {
                BillingCode = "BB-RBC-ISSUE",
                TriggerType = BillingTriggerType.UnitIssued,
                TriggerEntityType = nameof(Issue),
                TriggerEntityId = issue.Id,
                PatientId = patient.Id,
                ServiceDateUtc = _factory.Clock.UtcNow,
                Amount = 250m,
                SourceKind = BillingChargeSourceKind.Product,
                SourceId = 1,
                Hl7MessageId = issueLog.Id,
                DedupeKey = "dto-issue",
                Status = BillingEventStatus.Pending
            });
        await c.SaveChangesAsync();

        var dtos = await Billing(
            c,
            patients: new EfRepository<Patient>(c),
            messages: new EfRepository<Hl7MessageLog>(c)).ListReviewQueueDtosAsync();

        Assert.Equal(2, dtos.Count);
        var screen = Assert.Single(dtos, d => d.BillingCode == "BB-SCREEN");
        Assert.Equal("MRN-BILL-DTO", screen.MedicalRecordNumber);
        Assert.Equal("Charge, Review", screen.PatientDisplayName);
        Assert.Equal("ABSC", screen.ClinicalLabel);
        Assert.Equal("CTRL-DFT-TEST-ABSC", screen.DftControlId);

        var issued = Assert.Single(dtos, d => d.BillingCode == "BB-RBC-ISSUE");
        Assert.Equal("W000123BILLDTO", issued.ClinicalLabel);
        Assert.Equal("CTRL-DFT-TEST-ISSUE", issued.DftControlId);
    }

    [Fact]
    public async Task ReviewQueueDtos_ShowActionCodeAndUnit()
    {
        await using var c = _factory.Create();
        var patient = new Patient
        {
            MedicalRecordNumber = "MRN-BILL-ACT",
            LastName = "Action",
            FirstName = "Charge",
            DateOfBirth = new DateOnly(1984, 4, 4),
            Sex = Sex.Female
        };
        var location = new OrderingLocation { Code = "LOC-BILL-ACT", Name = "Ward", IsActive = true };
        var product = new ProductType { ProductCode = "RBC-ACT", Name = "RBC", Isbt128ProductCode = "E0336" };
        c.Patients.Add(patient);
        c.OrderingLocations.Add(location);
        c.ProductTypes.Add(product);
        await c.SaveChangesAsync();

        var encounter = new Encounter
        {
            PatientId = patient.Id,
            VisitNumber = "VIS-BILL-ACT",
            EncounterType = EncounterType.Inpatient,
            Status = EncounterStatus.Active,
            AdmitUtc = _factory.Clock.UtcNow
        };
        c.Encounters.Add(encounter);
        var unit = new BloodUnit
        {
            UnitNumber = "W000123ACT0001",
            ProductTypeId = product.Id,
            ExpiresUtc = _factory.Clock.UtcNow.AddDays(10),
            Status = UnitStatus.Available
        };
        c.BloodUnits.Add(unit);
        var definition = new ActionDefinition
        {
            Code = "IRRAD",
            Name = "Irradiate",
            Category = ActionCategory.Modification,
            ModificationType = ModificationType.Irradiate,
            IsActive = true
        };
        c.ActionDefinitions.Add(definition);
        await c.SaveChangesAsync();

        var order = new Order
        {
            OrderNumber = "ORD-BILL-ACT",
            PatientId = patient.Id,
            EncounterId = encounter.Id,
            OrderingLocationId = location.Id,
            OrderName = "Irradiate",
            OrderType = OrderType.Other
        };
        c.Orders.Add(order);
        await c.SaveChangesAsync();

        var action = new OrderAction
        {
            OrderId = order.Id,
            ActionDefinitionId = definition.Id,
            Status = OrderActionStatus.Completed,
            SourceBloodUnitId = unit.Id,
            CompletedUtc = _factory.Clock.UtcNow,
            CompletedBy = "tech"
        };
        c.OrderActions.Add(action);
        await c.SaveChangesAsync();

        c.BillingEvents.Add(new BillingEvent
        {
            BillingCode = "BB-IRRAD",
            TriggerType = BillingTriggerType.ActionCompleted,
            TriggerEntityType = nameof(OrderAction),
            TriggerEntityId = action.Id,
            PatientId = patient.Id,
            ServiceDateUtc = _factory.Clock.UtcNow,
            Amount = 40m,
            SourceKind = BillingChargeSourceKind.Action,
            SourceId = 1,
            DedupeKey = "dto-action",
            Status = BillingEventStatus.Pending
        });
        await c.SaveChangesAsync();

        var dtos = await Billing(
            c,
            patients: new EfRepository<Patient>(c),
            orderActions: new EfRepository<OrderAction>(c),
            actionDefinitions: new EfRepository<ActionDefinition>(c)).ListReviewQueueDtosAsync();

        var row = Assert.Single(dtos, d => d.BillingCode == "BB-IRRAD");
        Assert.Equal("IRRAD W000123ACT0001", row.ClinicalLabel);
        Assert.Equal("MRN-BILL-ACT", row.MedicalRecordNumber);
    }

    [Fact]
    public async Task ReviewQueueDtos_KeepReviewedUntilExported()
    {
        long chargeId = await CaptureSingleChargeAsync("BILL-QUEUE", "ABORH", "BILL-ABORH-Q");

        await using var context = _factory.Create();
        var billing = Billing(
            context,
            patients: new EfRepository<Patient>(context),
            messages: new EfRepository<Hl7MessageLog>(context));

        var pending = await billing.ListReviewQueueDtosAsync();
        Assert.Contains(pending, d => d.Id == chargeId && d.Status == BillingEventStatus.Pending);

        var reviewed = await billing.ReviewAsync(chargeId);
        Assert.True(reviewed.Succeeded);

        var stillQueued = await billing.ListReviewQueueDtosAsync();
        var row = Assert.Single(stillQueued, d => d.Id == chargeId);
        Assert.Equal(BillingEventStatus.Reviewed, row.Status);

        var exported = await billing.ExportAsync(chargeId);
        Assert.True(exported.Succeeded);
        Assert.DoesNotContain(
            await billing.ListReviewQueueDtosAsync(),
            d => d.Id == chargeId);
    }

    private async Task<long> CaptureSingleChargeAsync(string mrn, string testCode, string chargeCode)
    {
        long resultId;
        await using (var setup = _factory.Create())
        {
            await SeedChargeRuleAsync(setup, BillingTriggerType.TestVerified, testCode, chargeCode, 35m);
            resultId = await CreateVerifiedResultAsync(setup, mrn, testCode);
        }

        await using var context = _factory.Create();
        var result = await Billing(context).CaptureForResultAsync(resultId);
        return Assert.Single(result.Value!).Id;
    }

    private sealed class CapturingPublisher : IBillingInterfacePublisher
    {
        public List<BillingEvent> Published { get; } = new();

        public Task<long?> PublishChargeAsync(BillingEvent billingEvent, CancellationToken ct = default)
        {
            Published.Add(billingEvent);
            return Task.FromResult<long?>(null);
        }
    }
}
