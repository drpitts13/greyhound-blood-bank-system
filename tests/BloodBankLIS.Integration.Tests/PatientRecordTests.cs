using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

public class PatientRecordTests : IClassFixture<SqliteContextFactory>
{
    private const string Header = "MRN,LastName,FirstName,DateOfBirth,Sex,ABORh,Antibodies,Requirements,Comment\n";
    private readonly SqliteContextFactory _factory;

    public PatientRecordTests(SqliteContextFactory factory) => _factory = factory;

    private HistoricalImportService Import(BloodBankDbContext c) => new(
        new EfRepository<HistoricalImportRow>(c), new EfRepository<Patient>(c), new EfRepository<PatientBloodTypeHistory>(c),
        new EfRepository<AntibodyHistory>(c), new EfRepository<SpecialTransfusionRequirement>(c),
        new EfRepository<BloodAttributeDefinition>(c), new EfRepository<SpecialRequirementDefinition>(c),
        new FacilityPolicyService(new EfRepository<SystemSetting>(c)),
        new AuditWriter(c, _factory.Clock, _factory.CurrentUser), c, _factory.Clock, _factory.CurrentUser);

    private async Task<HistoricalImportRowDto> UploadOneAsync(BloodBankDbContext c, string batch, string line)
    {
        var uploaded = await Import(c).UploadAsync(new UploadHistoryRequest(batch, Header + line));
        Assert.True(uploaded.Succeeded, uploaded.Error);
        return (await Import(c).ListAsync(HistoricalImportStatus.Pending, 0, 200)).Items.Single(r => r.BatchName == batch);
    }

    private static async Task UploadedBySomeoneElseAsync(BloodBankDbContext c, long id)
    {
        (await c.HistoricalImportRows.FindAsync(id))!.UploadedBy = "another.person";
        await c.SaveChangesAsync();
    }

    [Fact]
    public async Task Import_ReachesTheChartOnlyWhenAnotherPersonAccepts_AndNeverSetsTheCurrentType()
    {
        await _factory.SeedAsync();
        await using var c = _factory.Create();
        var row = await UploadOneAsync(c, "old-1", "IMP-1,Rivera,Sam,1970-05-06,F,A Pos,anti-C;anti-c;anti-Zz,,note\n");
        Assert.Empty(row.Problems);
        Assert.Contains(row.Notes, n => n.Contains("anti-Zz"));
        Assert.False(await c.Patients.AnyAsync(p => p.MedicalRecordNumber == "IMP-1"));

        var self = await Import(c).ReviewAsync(new ReviewHistoryRequest([row.Id], true, null));
        Assert.Equal(0, self.Value!.Done);
        Assert.Contains("someone other", self.Value.NotDone.Single());

        await UploadedBySomeoneElseAsync(c, row.Id);
        var accepted = await Import(c).ReviewAsync(new ReviewHistoryRequest([row.Id], true, null));
        Assert.Equal(1, accepted.Value!.Done);

        var patient = await c.Patients.SingleAsync(p => p.MedicalRecordNumber == "IMP-1");
        var type = await c.PatientBloodTypeHistory.SingleAsync(h => h.PatientId == patient.Id);
        Assert.False(type.IsCurrent);
        Assert.Equal(BloodTypeSource.HistoricalImport, type.Source);
        var antibodies = await c.AntibodyHistory.Where(a => a.PatientId == patient.Id).ToListAsync();
        Assert.Equal(3, antibodies.Count);
        Assert.All(antibodies, a => Assert.Equal(AntibodyStatus.HistoricalOnly, a.Status));
        Assert.Equal(2, antibodies.Where(a => a.BloodAttributeDefinitionId != null).Select(a => a.BloodAttributeDefinitionId).Distinct().Count());
    }

    [Fact]
    public async Task Import_StopsWhenTheMrnBelongsToSomeoneElse()
    {
        await _factory.SeedAsync();
        await using var c = _factory.Create();
        c.Patients.Add(new Patient { MedicalRecordNumber = "IMP-2", LastName = "Real", FirstName = "Person", DateOfBirth = new DateOnly(1960, 1, 1) });
        await c.SaveChangesAsync();
        var row = await UploadOneAsync(c, "old-2", "IMP-2,Other,Person,1960-01-01,F,O Neg,anti-K,,\n");
        await UploadedBySomeoneElseAsync(c, row.Id);

        var result = await Import(c).ReviewAsync(new ReviewHistoryRequest([row.Id], true, null));

        Assert.Equal(0, result.Value!.Done);
        Assert.Contains("must match", result.Value.NotDone.Single());
        Assert.Equal(HistoricalImportStatus.Pending, (await c.HistoricalImportRows.FindAsync(row.Id))!.Status);
    }

    [Theory]
    [InlineData("MRN,Name\n1,2\n", "headings")]
    [InlineData(Header + "a,b,c\n", "columns")]
    [InlineData(Header, "between 1 and")]
    public async Task Import_RefusesAMalformedFile(string csv, string expected)
    {
        await using var c = _factory.Create();
        var result = await Import(c).UploadAsync(new UploadHistoryRequest("bad", csv));
        Assert.False(result.Succeeded);
        Assert.Contains(expected, result.Error);
    }

    [Fact]
    public async Task Duplicates_AreListedUntilSomeoneSaysTheyAreDifferentPeople()
    {
        await using var c = _factory.Create();
        var a = new Patient { MedicalRecordNumber = "DUP-1", LastName = "Quillon", FirstName = "Mara", DateOfBirth = new DateOnly(1981, 2, 3) };
        var b = new Patient { MedicalRecordNumber = "DUP-2", LastName = "Quillon", FirstName = "Mara", DateOfBirth = new DateOnly(1981, 2, 3) };
        c.Patients.AddRange(a, b);
        await c.SaveChangesAsync();
        var service = new DuplicatePatientService(new EfRepository<Patient>(c), new EfRepository<DuplicatePatientReview>(c), c, _factory.Clock, _factory.CurrentUser);

        Assert.Contains(await service.FindAsync(), d => d.First.Id == a.Id && d.Second.Id == b.Id);
        Assert.False((await service.MarkNotDuplicateAsync(new NotDuplicateRequest(b.Id, a.Id, " "))).Succeeded);
        Assert.True((await service.MarkNotDuplicateAsync(new NotDuplicateRequest(b.Id, a.Id, "Twins"))).Succeeded);
        Assert.DoesNotContain(await service.FindAsync(), d => d.First.Id == a.Id && d.Second.Id == b.Id);
    }

    private PatientTransplantService Transplants(BloodBankDbContext c) =>
        new(new EfRepository<PatientTransplant>(c), new EfRepository<Patient>(c), c, _factory.Clock, _factory.CurrentUser);

    [Fact]
    public async Task Transplant_NeedsFullTypesAndAReason_AndEndingStopsTheChecks()
    {
        await using var c = _factory.Create();
        var p = new Patient { MedicalRecordNumber = "TX-1", LastName = "Tran", FirstName = "Lee", DateOfBirth = new DateOnly(1990, 1, 1) };
        c.Patients.Add(p);
        await c.SaveChangesAsync();
        SaveTransplantRequest good = new(AboGroup.O, RhType.Positive, AboGroup.A, RhType.Positive, null, TransplantPhase.Transition, "Transplant service");

        Assert.False((await Transplants(c).SaveAsync(p.Id, good with { DonorRh = RhType.Unknown })).Succeeded);
        Assert.False((await Transplants(c).SaveAsync(p.Id, good with { Reason = "" })).Succeeded);
        Assert.True((await Transplants(c).SaveAsync(p.Id, good)).Succeeded);
        Assert.True((await Transplants(c).SaveAsync(p.Id, good with { Phase = TransplantPhase.DonorEstablished })).Succeeded);

        var row = Assert.Single(await Transplants(c).ListAsync(p.Id));
        Assert.Equal(TransplantPhase.DonorEstablished, row.Phase);
        Assert.Single(await PatientTransplantService.LoadActiveAsync(new EfRepository<PatientTransplant>(c), p.Id, default));
        Assert.True((await Transplants(c).EndAsync(p.Id, row.Id, "Entered on the wrong chart")).Succeeded);
        Assert.Empty(await PatientTransplantService.LoadActiveAsync(new EfRepository<PatientTransplant>(c), p.Id, default));
    }

    [Fact]
    public void Transplant_MismatchNeedsACatalogOverride() =>
        Assert.Equal([TransplantPhaseRule.Code], CompatibilityService.CatalogOverrideCodes(new RuleEvaluation(
            TransplantPhaseRule.Evaluate(
                [new(new(AboGroup.O, RhType.Positive), new(AboGroup.A, RhType.Positive), TransplantPhase.Transition)],
                new(AboGroup.A, RhType.Positive), ComponentClass.RedBloodCells))));

    private sealed class CapturingRenderer : IAntibodyCardRenderer
    {
        public AntibodyCardModel? Model { get; private set; }

        public byte[] ToPdf(AntibodyCardModel model)
        {
            Model = model;
            return [1];
        }
    }

    [Fact]
    public async Task AntibodyCard_ShowsIdentifiedAntibodies_IncludingPast_ButNotSuspected()
    {
        await using var c = _factory.Create();
        var p = new Patient { MedicalRecordNumber = "CARD-1", LastName = "Card", FirstName = "Pat", DateOfBirth = new DateOnly(1970, 1, 1) };
        c.Patients.Add(p);
        await c.SaveChangesAsync();
        c.AntibodyHistory.Add(new AntibodyHistory { PatientId = p.Id, AntibodySpecificity = "anti-E", Status = AntibodyStatus.Suspected });
        await c.SaveChangesAsync();
        var renderer = new CapturingRenderer();
        var service = new AntibodyCardService(
            new EfRepository<Patient>(c), new EfRepository<AntibodyHistory>(c), new EfRepository<PatientBloodTypeHistory>(c),
            new EfRepository<SpecialTransfusionRequirement>(c), renderer, new AuditWriter(c, _factory.Clock, _factory.CurrentUser),
            c, _factory.Clock, _factory.CurrentUser);
        Assert.False((await service.PrintAsync(p.Id)).Succeeded);

        c.AntibodyHistory.AddRange(
            new AntibodyHistory { PatientId = p.Id, AntibodySpecificity = "anti-C", Status = AntibodyStatus.Identified },
            new AntibodyHistory { PatientId = p.Id, AntibodySpecificity = "anti-c", Status = AntibodyStatus.Identified, IsActive = false });
        await c.SaveChangesAsync();

        Assert.True((await service.PrintAsync(p.Id)).Succeeded);
        Assert.Equal(2, renderer.Model!.Antibodies.Count);
        Assert.Contains("anti-C", renderer.Model.Antibodies);
        Assert.Contains(renderer.Model.Antibodies, a => a.StartsWith("anti-c (past", StringComparison.Ordinal));
        Assert.True(await c.AuditEvents.AnyAsync(e => e.EntityType == nameof(Patient) && e.EntityId == p.Id && e.Reason == "Antibody card printed."));
    }

    [Fact]
    public async Task Timeline_ListsNewestFirst_ForThisPatientOnly()
    {
        await using var c = _factory.Create();
        var p = new Patient { MedicalRecordNumber = "TL-1", LastName = "Line", FirstName = "Tim", DateOfBirth = new DateOnly(1970, 1, 1) };
        var other = new Patient { MedicalRecordNumber = "TL-2", LastName = "Line", FirstName = "Tom", DateOfBirth = new DateOnly(1950, 1, 1) };
        c.Patients.AddRange(p, other);
        await c.SaveChangesAsync();
        c.Specimens.Add(new Specimen { PatientId = p.Id, AccessionNumber = "TL-S1", CollectedUtc = _factory.Clock.UtcNow.AddYears(-2) });
        c.AntibodyHistory.AddRange(
            new AntibodyHistory { PatientId = p.Id, AntibodySpecificity = "anti-K" },
            new AntibodyHistory { PatientId = other.Id, AntibodySpecificity = "anti-Jka" });
        await c.SaveChangesAsync();
        var service = new PatientTimelineService(
            new EfRepository<Specimen>(c), new EfRepository<TestResult>(c), new EfRepository<Order>(c), new EfRepository<Crossmatch>(c),
            new EfRepository<Issue>(c), new EfRepository<Return>(c), new EfRepository<TransfusionEvent>(c), new EfRepository<ReactionInvestigation>(c),
            new EfRepository<AntibodyHistory>(c), new EfRepository<PatientBloodTypeHistory>(c), new EfRepository<SpecialTransfusionRequirement>(c),
            new EfRepository<PatientTransplant>(c), new EfRepository<BloodUnit>(c));

        var entries = await service.GetAsync(p.Id);

        Assert.Equal(2, entries.Count);
        Assert.Contains("anti-K", entries[0].Title);
        Assert.Contains("TL-S1", entries[1].Title);
    }
}
