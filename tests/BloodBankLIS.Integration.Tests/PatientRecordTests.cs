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

}
