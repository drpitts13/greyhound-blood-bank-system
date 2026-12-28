using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.Specimens;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Integration.Tests;

public sealed class PatientCareTests : IDisposable
{
    private readonly SqliteContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private DateTime Now => _factory.Clock.UtcNow;
    private DateOnly Today => FacilityTime.Day(Now);

    private static EfRepository<T> Repo<T>(BloodBankDbContext c) where T : Domain.Common.BaseEntity => new(c);

    private static FacilityPolicyService Policy(BloodBankDbContext c) => new(Repo<SystemSetting>(c));

    private ConsentService Consents(BloodBankDbContext c) => new(Repo<TransfusionConsent>(c), Repo<Patient>(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private MaternalService Family(BloodBankDbContext c) => new(Repo<MaternalLink>(c), Repo<CordBloodWorkup>(c), Repo<Patient>(c), Repo<Specimen>(c), Repo<PatientBloodTypeHistory>(c), Repo<AntibodyHistory>(c), c, _factory.Clock, _factory.CurrentUser);

    private LabValueService Labs(BloodBankDbContext c) => new(Repo<PatientLabValue>(c), Repo<TestResult>(c), Repo<Patient>(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private PlateletResponseService Platelets(BloodBankDbContext c) => new(Repo<PlateletResponse>(c), Repo<TransfusionEvent>(c), new InventoryRepository(c), Repo<ProductType>(c), Repo<Patient>(c), Labs(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private CarePlanService Plans(BloodBankDbContext c) => new(Repo<TransfusionCarePlan>(c), Repo<Patient>(c), Repo<ProductType>(c), Repo<PatientBloodTypeHistory>(c), Repo<AntibodyHistory>(c), c, _factory.Clock, _factory.CurrentUser);

    private AdsorptionService Adsorptions(BloodBankDbContext c) => new(Repo<AdsorptionWorkup>(c), Repo<Patient>(c), Repo<Specimen>(c), Repo<TransfusionEvent>(c), c, _factory.Clock, _factory.CurrentUser);

    private SpecimenFollowUpService FollowUp(BloodBankDbContext c) => new(Repo<Specimen>(c), Repo<SpecimenRejection>(c), Repo<Allocation>(c), Repo<Crossmatch>(c), Repo<OrderSpecimen>(c), Repo<Order>(c), Repo<Patient>(c), new InventoryRepository(c), Policy(c), c, _factory.Clock, _factory.CurrentUser);

    private GenotypeService Genotypes(BloodBankDbContext c, string user) => new(Repo<GenotypeReport>(c), Repo<GenotypeFinding>(c), Repo<AntigenProfile>(c), Repo<BloodAttributeDefinition>(c), Repo<Patient>(c),
        new ImmunohematologyService(Repo<PatientBloodTypeHistory>(c), Repo<AntibodyHistory>(c), Repo<AntigenProfile>(c), Repo<BloodAttributeDefinition>(c), Repo<Patient>(c), Repo<AntibodyIdentificationWorkup>(c), c, _factory.Clock, new TestCurrentUser(user, null), new AuditWriter(c, _factory.Clock, _factory.CurrentUser)),
        c, _factory.Clock, new TestCurrentUser(user, null));

    private static async Task<Patient> PatientAsync(BloodBankDbContext c, string mrn, int born = 1990)
    {
        var p = new Patient { MedicalRecordNumber = mrn, FirstName = "Test", LastName = mrn, DateOfBirth = new DateOnly(born, 1, 1) };
        c.Add(p);
        await c.SaveChangesAsync();
        return p;
    }

    private async Task<Specimen> SpecimenAsync(BloodBankDbContext c, Patient p, string accession, double expiresInHours = 72, double collectedHoursAgo = 1, string? location = "4 West")
    {
        var s = new Specimen { PatientId = p.Id, AccessionNumber = accession, SpecimenType = "EDTA", Status = SpecimenStatus.Accepted, CollectedUtc = Now.AddHours(-collectedHoursAgo), ReceivedUtc = Now, ExpiresUtc = Now.AddHours(expiresInHours), DrawLocation = location, Collector = "RN One" };
        c.Add(s);
        await c.SaveChangesAsync();
        return s;
    }

    [Fact]
    public async Task Consent_RefusalReplacesNothingUntilTheOtherRecordEnds()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "CONS-1");
        var service = Consents(c);
        Assert.Equal(ConsentRule.Missing, await service.NoticeAsync(p.Id, ComponentClass.Plasma));

        var consent = await service.AddAsync(p.Id, new(ConsentKind.Consent, null, Now, null, "Dr. A", null));
        Assert.True(consent.Succeeded, consent.Error);
        Assert.Null(await service.NoticeAsync(p.Id, ComponentClass.Plasma));
        Assert.False((await service.AddAsync(p.Id, new(ConsentKind.Refusal, [ComponentClass.Plasma], Now, null, "Dr. A", null))).Succeeded);

        Assert.False((await service.EndAsync(consent.Value!.Id, " ")).Succeeded);
        Assert.True((await service.EndAsync(consent.Value.Id, "Changed their mind")).Succeeded);
        Assert.True((await service.AddAsync(p.Id, new(ConsentKind.Refusal, [ComponentClass.Plasma], Now, null, "Dr. A", "Belief"))).Succeeded);
        var read = await service.ReaderAsync([p.Id]);
        Assert.Contains("refused plasma", read(p.Id, ComponentClass.Plasma));
        Assert.Equal(ConsentRule.Missing, read(p.Id, ComponentClass.RedBloodCells));
    }

    [Fact]
    public async Task Consent_MissingNoticeFollowsTheFacilitySetting()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "CONS-2");
        c.Add(new SystemSetting { Key = FacilityPolicyKeys.ConsentWarnWhenMissing, Value = "false" });
        await c.SaveChangesAsync();
        Assert.Null(await Consents(c).NoticeAsync(p.Id, null));
    }

    [Fact]
    public async Task Family_LinksOneMother_AndFollowsHerMergedChart()
    {
        await using var c = _factory.Create();
        var mother = await PatientAsync(c, "MOM-1");
        var survivor = await PatientAsync(c, "MOM-2");
        var baby = await PatientAsync(c, "BABY-1", 2026);
        c.Add(new AntibodyHistory { PatientId = survivor.Id, AntibodySpecificity = "anti-K" });
        await c.SaveChangesAsync();
        var service = Family(c);

        Assert.False((await service.LinkAsync(mother.Id, "BABY-1")).Succeeded);
        Assert.False((await service.LinkAsync(baby.Id, "NOBODY")).Succeeded);
        Assert.True((await service.LinkAsync(baby.Id, "MOM-1")).Succeeded);
        Assert.False((await service.LinkAsync(baby.Id, "MOM-2")).Succeeded);
        Assert.Equal("BABY-1", Assert.Single((await service.GetAsync(mother.Id)).Newborns).Mrn);

        (mother.Status, mother.MergedIntoPatientId) = (PatientStatus.Merged, survivor.Id);
        await c.SaveChangesAsync();
        var family = await service.GetAsync(baby.Id);
        Assert.Equal("MOM-2", family.Mother!.Mrn);
        Assert.Equal(["anti-K"], family.Mother.Antibodies);
        Assert.Single((await service.GetAsync(survivor.Id)).Newborns);
        Assert.True((await service.UnlinkAsync(family.Mother.LinkId, "Wrong chart")).Succeeded);
        Assert.Null((await service.GetAsync(baby.Id)).Mother);
    }

    [Fact]
    public async Task CordBlood_NeedsEveryResultToComplete_AndDoesNotSetTheBloodType()
    {
        await using var c = _factory.Create();
        var baby = await PatientAsync(c, "BABY-2", 2026);
        var service = Family(c);
        var saved = await service.SaveCordAsync(baby.Id, null, new(null, AboGroup.A, RhType.Unknown, DatWorkupResult.Positive, "1+", null));
        Assert.False((await service.CompleteCordAsync(saved.Value!.Id)).Succeeded);
        Assert.True((await service.SaveCordAsync(baby.Id, saved.Value.Id, new(null, AboGroup.A, RhType.Positive, DatWorkupResult.Positive, "1+", null))).Succeeded);
        Assert.True((await service.CompleteCordAsync(saved.Value.Id)).Succeeded);
        Assert.False((await service.SaveCordAsync(baby.Id, saved.Value.Id, new(null, AboGroup.B, RhType.Positive, DatWorkupResult.Negative, null, null))).Succeeded);
        Assert.False(await c.PatientBloodTypeHistory.AnyAsync(t => t.PatientId == baby.Id));
        Assert.True((await service.VoidCordAsync(saved.Value.Id, "Wrong tube")).Succeeded);
        Assert.Equal(DatElutionWorkupStatus.Voided, Assert.Single(await service.ListCordAsync(baby.Id)).Status);
    }

    [Fact]
    public async Task Genotype_NeedsASecondPerson_AndNeverOverwritesAnOppositeResult()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "GENO-1");
        var k = new BloodAttributeDefinition { Code = "K", Name = "K", IsActive = true };
        var fya = new BloodAttributeDefinition { Code = "Fya", Name = "Fya", IsActive = true };
        c.AddRange(k, fya);
        await c.SaveChangesAsync();
        c.Add(new AntigenProfile { PatientId = p.Id, BloodAttributeDefinitionId = k.Id, Result = AntigenResult.Positive, Method = "Tube", TestedUtc = Now, TestedBy = "t" });
        await c.SaveChangesAsync();

        var request = new SaveGenotypeRequest("Reference Lab", "R-1", Today, [new(k.Id, AntigenResult.Negative, null), new(fya.Id, AntigenResult.Negative, "FY*B/B")]);
        var added = await Genotypes(c, "tech-a").AddAsync(p.Id, request);
        Assert.True(added.Succeeded, added.Error);
        Assert.False((await Genotypes(c, "tech-a").AddAsync(p.Id, request)).Succeeded);
        Assert.False((await Genotypes(c, "TECH-A").ReviewAsync(added.Value!.Id, new(true, null))).Succeeded);
        Assert.Equal(AntigenResult.Positive, Assert.Single(await Genotypes(c, "tech-b").ListAsync(p.Id)).Findings[0].OnFile);

        var reviewed = await Genotypes(c, "tech-b").ReviewAsync(added.Value.Id, new(true, null));
        Assert.True(reviewed.Succeeded, reviewed.Error);
        Assert.Contains("Added Fya", reviewed.Value!.ReviewNote);
        Assert.Contains("opposite: K", reviewed.Value.ReviewNote);
        var profile = await c.AntigenProfiles.AsNoTracking().Where(a => a.PatientId == p.Id).ToDictionaryAsync(a => a.BloodAttributeDefinitionId);
        Assert.Equal(AntigenResult.Positive, profile[k.Id].Result);
        Assert.Equal((AntigenResult.Negative, "Genotype"), (profile[fya.Id].Result, profile[fya.Id].Method));
    }

    [Fact]
    public async Task LabValues_SentAgainReplaceTheFirst_AndTypedOnesNeedAKnownCode()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "LAB-1");
        var service = Labs(c);
        await service.RecordFromInterfaceAsync(p.Id, "hgb", "Hemoglobin", 7.1m, "g/dL", Now.AddHours(-2), "M1");
        await c.SaveChangesAsync();
        await service.RecordFromInterfaceAsync(p.Id, "HGB", "Hemoglobin", 7.4m, "g/dL", Now.AddHours(-2), "M2");
        await c.SaveChangesAsync();
        Assert.True((await service.AddAsync(p.Id, new("PLT", 12, null, Now.AddHours(-1)))).Succeeded);
        Assert.False((await service.AddAsync(p.Id, new("GLUCOSE", 12, null, Now))).Succeeded);
        var rows = await service.ListAsync(p.Id);
        Assert.Equal([12m, 7.4m], rows.Select(r => r.Value));
        Assert.Equal("Laboratory system", rows[1].Source);
    }

    [Fact]
    public async Task Platelets_OfferCountsOnEitherSide_AndMarkOnlyWithACutoff()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "PLT-1");
        var product = new ProductType { ProductCode = "PLTX", Name = "Platelets", ComponentClass = ComponentClass.Platelets };
        c.Add(product);
        await c.SaveChangesAsync();
        var unit = new BloodUnit { UnitNumber = "PLT-U1", Din = "PLT-U1", ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Positive, Status = UnitStatus.Transfused, ExpiresUtc = Now.AddDays(1) };
        c.Add(unit);
        await c.SaveChangesAsync();
        var issue = new Issue { PatientId = p.Id, BloodProductId = unit.Id, IssuedUtc = Now.AddHours(-3), IssuedBy = "t" };
        c.Add(issue);
        await c.SaveChangesAsync();
        c.Add(new TransfusionEvent { IssueId = issue.Id, BloodProductId = unit.Id, PatientId = p.Id, StartUtc = Now.AddHours(-3), StopUtc = Now.AddHours(-2) });
        await c.SaveChangesAsync();
        Assert.True((await Labs(c).AddAsync(p.Id, new("PLT", 10, null, Now.AddHours(-4)))).Succeeded);
        Assert.True((await Labs(c).AddAsync(p.Id, new("PLT", 40, null, Now.AddHours(-1)))).Succeeded);

        var offered = Assert.Single((await Platelets(c).GetAsync(p.Id)).Transfusions);
        Assert.Equal((10m, 40m), (offered.SuggestedBefore, offered.SuggestedAfter));
        var saved = await Platelets(c).AddAsync(p.Id, new(offered.TransfusionEventId, offered.UnitNumber, offered.EndedUtc, 10, 40, Now.AddHours(-1), 1.8m, 3m, null));
        Assert.True(saved.Succeeded, saved.Error);
        var row = Assert.Single((await Platelets(c).GetAsync(p.Id)).Responses);
        Assert.Equal((18000m, true, null), (row.Cci, row.Early, row.Poor));

        c.Add(new SystemSetting { Key = FacilityPolicyKeys.PlateletEarlyCutoff, Value = "20000" });
        await c.SaveChangesAsync();
        Assert.True(Assert.Single((await Platelets(c).GetAsync(p.Id)).Responses).Poor);
    }

    [Fact]
    public async Task CarePlan_MovesOneIntervalAfterAVisit_AndLeavesTheListWhenEnded()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "PLAN-1");
        var product = new ProductType { ProductCode = "RBCX", Name = "Red cells", ComponentClass = ComponentClass.RedBloodCells };
        c.Add(product);
        await c.SaveChangesAsync();
        var service = Plans(c);
        var plan = await service.SaveAsync(p.Id, null, new("Thalassemia", product.Id, 2, 21, Today.AddDays(-1), null));
        Assert.True(plan.Succeeded, plan.Error);
        Assert.Equal(DueState.Overdue, Assert.Single(await service.ListDueAsync(0)).Due);
        Assert.False((await service.TransfusedAsync(plan.Value!.Id, Today.AddDays(1))).Succeeded);
        Assert.True((await service.TransfusedAsync(plan.Value.Id, Today)).Succeeded);
        Assert.False((await service.TransfusedAsync(plan.Value.Id, Today)).Succeeded);
        Assert.Empty(await service.ListDueAsync(20));
        Assert.Equal(Today.AddDays(21), Assert.Single(await service.ListDueAsync(21)).NextDue);
        Assert.True((await service.EndAsync(plan.Value.Id, "Moved away")).Succeeded);
        Assert.Empty(await service.ListDueAsync(366));
        Assert.False(Assert.Single(await service.ListForPatientAsync(p.Id)).IsActive);
    }

    [Fact]
    public async Task Adsorption_NeedsAResultToComplete_AndRefusesAnotherPatientsSpecimen()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "ADS-1");
        var other = await SpecimenAsync(c, await PatientAsync(c, "ADS-2"), "ADS-S2");
        var service = Adsorptions(c);
        Assert.False((await service.SaveAsync(p.Id, null, new(other.Id, AdsorptionKind.Autologous, "own cells", null, 2, null, null))).Succeeded);
        var saved = await service.SaveAsync(p.Id, null, new(null, AdsorptionKind.Allogeneic, "R1R1, R2R2, rr", "Papain", 3, null, null));
        Assert.False((await service.CompleteAsync(saved.Value!.Id)).Succeeded);
        Assert.True((await service.SaveAsync(p.Id, saved.Value.Id, new(null, AdsorptionKind.Allogeneic, "R1R1, R2R2, rr", "Papain", 3, "No reactivity left", null))).Succeeded);
        Assert.True((await service.CompleteAsync(saved.Value.Id)).Succeeded);
        Assert.Empty(await c.AntibodyHistory.Where(a => a.PatientId == p.Id).ToListAsync());
    }

    [Fact]
    public async Task Rejection_WaitsForANewSpecimen_AndIsCountedByPlaceAndReason()
    {
        await using var c = _factory.Create();
        var p = await PatientAsync(c, "REJ-1");
        var bad = await SpecimenAsync(c, p, "REJ-S1", collectedHoursAgo: 3);
        await SpecimenAsync(c, await PatientAsync(c, "REJ-2"), "REJ-S2");
        var specimens = new SpecimenService(Repo<Specimen>(c), Repo<Patient>(c), Repo<SpecimenTypeDefinition>(c), c, _factory.Clock, currentUser: _factory.CurrentUser, rejections: Repo<SpecimenRejection>(c));
        Assert.True((await specimens.RejectAsync(bad.Id, "Hemolyzed, gross")).Succeeded);

        var service = FollowUp(c);
        var waiting = Assert.Single(await service.RecollectionsAsync());
        Assert.Null(waiting.NotifiedPerson);
        Assert.True((await service.NotifiedAsync(waiting.Id, "RN Two")).Succeeded);
        Assert.Equal("RN Two", Assert.Single(await service.RecollectionsAsync()).NotifiedPerson);

        var report = await service.ReportAsync(Now.AddDays(-1), Now.AddDays(1));
        Assert.Equal((1, 2), (report.Rejected, report.Received));
        Assert.Equal("Hemolyzed", Assert.Single(report.ByReason).Name);
        Assert.Equal(("4 West", 50m), (report.ByLocation[0].Name, report.ByLocation[0].Percent));

        await SpecimenAsync(c, p, "REJ-S3");
        Assert.Empty(await service.RecollectionsAsync());
    }

    [Fact]
    public async Task Expiring_ListsOnlySpecimensWithUnitsHeldOrOpenOrders()
    {
        await using var c = _factory.Create();
        var held = await SpecimenAsync(c, await PatientAsync(c, "EXP-1"), "EXP-S1", expiresInHours: 5);
        await SpecimenAsync(c, await PatientAsync(c, "EXP-2"), "EXP-S2", expiresInHours: 5);
        var later = await SpecimenAsync(c, await PatientAsync(c, "EXP-3"), "EXP-S3", expiresInHours: 60);
        var product = new ProductType { ProductCode = "RBCY", Name = "Red cells" };
        c.Add(product);
        await c.SaveChangesAsync();
        foreach (var s in new[] { held, later })
        {
            var unit = new BloodUnit { UnitNumber = $"U-{s.AccessionNumber}", Din = $"U-{s.AccessionNumber}", ProductTypeId = product.Id, Abo = AboGroup.O, RhD = RhType.Positive, Status = UnitStatus.Allocated, ExpiresUtc = Now.AddDays(9) };
            c.Add(unit);
            await c.SaveChangesAsync();
            c.Add(new Allocation { BloodProductId = unit.Id, PatientId = s.PatientId, SpecimenId = s.Id, AllocatedUtc = Now });
        }

        await c.SaveChangesAsync();
        var row = Assert.Single(await FollowUp(c).ExpiringAsync());
        Assert.Equal(("EXP-S1", "U-EXP-S1"), (row.AccessionNumber, Assert.Single(row.HeldUnits)));
    }

    [Fact]
    public async Task Merge_MovesEveryPatientCareRecord()
    {
        await using var c = _factory.Create();
        var from = await PatientAsync(c, "MRG-1");
        var to = await PatientAsync(c, "MRG-2");
        var specimen = await SpecimenAsync(c, from, "MRG-S1");
        var product = new ProductType { ProductCode = "RBCZ", Name = "Red cells" };
        c.Add(product);
        await c.SaveChangesAsync();
        c.AddRange(
            new TransfusionConsent { PatientId = from.Id, SignedUtc = Now, ObtainedBy = "x" }, new MaternalLink { PatientId = from.Id, MotherPatientId = to.Id }, new CordBloodWorkup { PatientId = from.Id },
            new GenotypeReport { PatientId = from.Id, Laboratory = "x", ReportNumber = "x", ReportedOn = Today }, new PlateletResponse { PatientId = from.Id, TransfusedUtc = Now, AfterUtc = Now },
            new PatientLabValue { PatientId = from.Id, Code = "HGB", Name = "x", CollectedUtc = Now }, new TransfusionCarePlan { PatientId = from.Id, Reason = "x", ProductTypeId = product.Id, NextDue = Today },
            new AdsorptionWorkup { PatientId = from.Id, Cells = "x" }, new SpecimenRejection { PatientId = from.Id, SpecimenId = specimen.Id, Reason = "x", RejectedUtc = Now });
        await c.SaveChangesAsync();
        var tables = new PatientLinkedTables(Repo<AntibodyTiter>(c), Repo<ReferenceSendOut>(c), Repo<CriticalResultNotice>(c), Repo<SurgicalCase>(c), Repo<MassiveTransfusionEvent>(c), Repo<BloodPickupRequest>(c), Repo<TransfusionVital>(c), Repo<DerivativeDispense>(c),
            consents: Repo<TransfusionConsent>(c), maternalLinks: Repo<MaternalLink>(c), cordWorkups: Repo<CordBloodWorkup>(c), genotypes: Repo<GenotypeReport>(c), plateletResponses: Repo<PlateletResponse>(c),
            labValues: Repo<PatientLabValue>(c), carePlans: Repo<TransfusionCarePlan>(c), adsorptions: Repo<AdsorptionWorkup>(c), specimenRejections: Repo<SpecimenRejection>(c));
        Assert.Equal(9, (await tables.MoveAllAsync(from.Id, to.Id, default)).Count);
    }
}
