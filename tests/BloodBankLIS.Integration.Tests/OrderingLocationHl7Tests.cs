using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Infrastructure.Persistence;

namespace BloodBankLIS.Integration.Tests;

/// <summary>An inbound order's location code does not rewrite the location set up in Admin (end-user testing loop 3 tick 91).</summary>
public class OrderingLocationHl7Tests : IClassFixture<SqliteContextFactory>
{
    private readonly SqliteContextFactory _factory;

    public OrderingLocationHl7Tests(SqliteContextFactory factory) => _factory = factory;

    // TEST-BB-1445: a location with its own HL7 mapping code is found by its code and by the mapped value, and neither
    // match renames it or changes the mapping; an unknown code adds a location with a blank name.
    [Fact]
    public async Task InboundCode_KeepsTheNameAndMapping_AndAnUnknownCodeAddsABlankNamedLocation()
    {
        await using var c = _factory.Create();
        var code = $"W{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var mapped = $"M{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        c.OrderingLocations.Add(new OrderingLocation { Code = code, Name = "Ward Seven East", Hl7MappingCode = mapped, IsActive = true });
        await c.SaveChangesAsync();
        var service = new OrderingLocationService(new EfRepository<OrderingLocation>(c), c);

        var byCode = await service.EnsureFromHl7Async(code, name: null, department: null);
        var byMapping = await service.EnsureFromHl7Async(mapped, name: null, department: null);

        Assert.Equal(byCode!.Id, byMapping!.Id);
        Assert.Equal("Ward Seven East", byMapping.Name);
        Assert.Equal(mapped, byMapping.Hl7MappingCode);

        var unknown = $"U{Guid.NewGuid():N}"[..8].ToUpperInvariant();
        var added = await service.EnsureFromHl7Async(unknown, name: null, department: null);
        Assert.Equal(unknown, added!.Code);
        Assert.Equal(string.Empty, added.Name);
    }
}
