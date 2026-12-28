using BloodBankLIS.Application.Patients;

using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

/// <summary>Record search, recently opened records, user preferences, and paged patients.</summary>
public sealed class WorkspaceTests : IDisposable
{
    private readonly SqliteContextFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("mrn-search-1", "MRN-SEARCH-1")] // exact MRN, any case
    [InlineData("smith, ann", "MRN-SEARCH-1")]
    [InlineData("Ann Smith", "MRN-SEARCH-1")]
    [InlineData("oldname", "MRN-SEARCH-1")] // prior name
    public async Task Search_FindsPatient(string query, string mrn)
    {
        var id = await SeedAsync();
        await using var context = _factory.Create();

        var hits = await Search(context).SearchAsync(query);

        var hit = Assert.Single(hits, h => h.Kind == RecordSearchService.PatientKind);
        Assert.Contains(mrn, hit.Detail);
        Assert.Equal($"/patients/{id}", hit.Link);
        Assert.Equal(query == "mrn-search-1", hit.Exact);
    }

    [Fact]
    public async Task Search_FindsUnitByNumberAndByDinScan()
    {
        await SeedAsync();
        await using var context = _factory.Create();
        var service = Search(context);

        Assert.True(Assert.Single(await service.SearchAsync("unit-s1")).Exact);
        var scanned = Assert.Single(await service.SearchAsync("=W12342612345600"));
        Assert.Equal(RecordSearchService.UnitKind, scanned.Kind);
        Assert.True(scanned.Exact);
    }

    [Fact]
    public async Task Search_SharedDonationNumber_IsNotExact()
    {
        await SeedAsync(secondUnitSameDin: true);
        await using var context = _factory.Create();

        var hits = await Search(context).SearchAsync("=W12342612345600");

        Assert.Equal(2, hits.Count);
        Assert.All(hits, h => Assert.False(h.Exact));
    }

    [Theory]
    [InlineData("")]
    [InlineData("s")]
    [InlineData("nothing-matches-this")]
    public async Task Search_ReturnsNothing(string query)
    {
        await SeedAsync();
        await using var context = _factory.Create();
        Assert.Empty(await Search(context).SearchAsync(query));
    }

    [Fact]
    public async Task Recent_ListsNewestFirst_OncePerRecord_PerUser()
    {
        var patientId = await SeedAsync();
        await using var context = _factory.Create();
        var unitId = await context.BloodUnits.Select(u => u.Id).FirstAsync();
        var service = Search(context);

        await service.RecordOpenedAsync("Patient", patientId);
        _factory.Clock.UtcNow = _factory.Clock.UtcNow.AddMinutes(1);
        await service.RecordOpenedAsync("Unit", unitId);
        _factory.Clock.UtcNow = _factory.Clock.UtcNow.AddMinutes(1);
        await service.RecordOpenedAsync("Patient", patientId);
        await service.RecordOpenedAsync("Report", 1); // not a kind the list keeps

        Assert.Equal(["Patient", "Unit"], (await service.ListRecentAsync()).Select(h => h.Kind));

        var other = new RecordSearchService(
            new EfRepository<Patient>(context), new EfRepository<PatientIdentifier>(context), new EfRepository<Specimen>(context),
            new EfRepository<BloodUnit>(context), new EfRepository<Order>(context), new EfRepository<RecentItem>(context),
            context, _factory.Clock, new TestCurrentUser("someone-else", "WS"));
        Assert.Empty(await other.ListRecentAsync());
    }

    [Fact]
    public async Task Preferences_SaveChangeAndClear_WithoutAuditEvents()
    {
        await using var context = _factory.Create();
        var before = await context.AuditEvents.CountAsync();
        var service = new UserPreferenceService(new EfRepository<UserPreference>(context), context, _factory.CurrentUser);

        Assert.True((await service.SaveAsync(new(UserPreferenceRule.Theme, "dark"))).Succeeded);
        Assert.True((await service.SaveAsync(new(UserPreferenceRule.Theme, "light"))).Succeeded);
        Assert.Equal("light", (await service.GetAsync())[UserPreferenceRule.Theme]);
        Assert.False((await service.SaveAsync(new("Order.PbmEvaluate", "true"))).Succeeded);
        Assert.True((await service.SaveAsync(new(UserPreferenceRule.Theme, null))).Succeeded);

        Assert.Empty(await service.GetAsync());
        Assert.Equal(before, await context.AuditEvents.CountAsync());
    }

    [Fact]
    public async Task PatientSearch_PagesInTheDatabase()
    {
        await using var context = _factory.Create();
        for (var i = 0; i < 7; i++)
        {
            context.Patients.Add(new Patient
            {
                MedicalRecordNumber = $"MRN-PAGE-{i}", LastName = "Pager", FirstName = $"P{i}", DateOfBirth = new DateOnly(1980, 1, 1)
            });
        }

        await context.SaveChangesAsync();
        var patients = new PatientService(
            new EfRepository<Patient>(context), context, _factory.Clock, null!,
            new AuditWriter(context, _factory.Clock, _factory.CurrentUser), _factory.CurrentUser,
            identifiers: new EfRepository<PatientIdentifier>(context));

        var page = await patients.SearchAsync("pager", 5, 5);

        Assert.Equal(7, page.Total);
        Assert.Equal(["P5", "P6"], page.Items.Select(p => p.FirstName));
        Assert.Equal(200, (await patients.SearchAsync(null, -3, 100_000)).Take);
    }

    private RecordSearchService Search(BloodBankDbContext context) => new(
        new EfRepository<Patient>(context), new EfRepository<PatientIdentifier>(context), new EfRepository<Specimen>(context),
        new EfRepository<BloodUnit>(context), new EfRepository<Order>(context), new EfRepository<RecentItem>(context),
        context, _factory.Clock, _factory.CurrentUser);

    private async Task<long> SeedAsync(bool secondUnitSameDin = false)
    {
        await using var context = _factory.Create();
        var patient = new Patient
        {
            MedicalRecordNumber = "MRN-SEARCH-1", LastName = "Smith", FirstName = "Ann", DateOfBirth = new DateOnly(1980, 1, 1)
        };
        context.Patients.Add(patient);
        var product = new ProductType { Name = "Red cells", ComponentClass = ComponentClass.RedBloodCells };
        context.ProductTypes.Add(product);
        await context.SaveChangesAsync();
        context.PatientIdentifiers.Add(new PatientIdentifier
        {
            PatientId = patient.Id, IdentifierType = IdentityTokenType.PriorFullName, Value = "Oldname, Ann"
        });
        for (var i = 1; i <= (secondUnitSameDin ? 2 : 1); i++)
        {
            context.BloodUnits.Add(new BloodUnit
            {
                UnitNumber = $"UNIT-S{i}", Din = "W123426123456", ProductTypeId = product.Id,
                Abo = AboGroup.O, RhD = RhType.Negative, ExpiresUtc = _factory.Clock.UtcNow.AddDays(10)
            });
        }

        await context.SaveChangesAsync();
        return patient.Id;
    }
}
