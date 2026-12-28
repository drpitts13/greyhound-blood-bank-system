using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Isbt128;
using BloodBankLIS.Application.Modifications;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Isbt128;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

public class BloodProductModificationServiceTests : IClassFixture<SqliteContextFactory>
{
    private readonly SqliteContextFactory _factory;

    public BloodProductModificationServiceTests(SqliteContextFactory factory) => _factory = factory;

    private BloodProductModificationService CreateService(
        BloodBankDbContext context,
        IPermissionEvaluator? permissions = null,
        FacilityPolicyService? policy = null)
    {
        var audit = new AuditWriter(context, _factory.Clock, _factory.CurrentUser);
        return new BloodProductModificationService(
            new InventoryRepository(context),
            new EfRepository<ModificationRule>(context),
            new EfRepository<ProductType>(context),
            new EfRepository<ExpirationModificationCode>(context),
            new EfRepository<UnitModification>(context),
            new EfRepository<UnitModificationUnit>(context),
            context,
            _factory.Clock,
            _factory.CurrentUser,
            audit,
            permissions: permissions,
            unitAttributes: new EfRepository<UnitBloodAttribute>(context),
            locations: new EfRepository<InventoryLocation>(context),
            policy: policy,
            equipment: new EfRepository<Equipment>(context));
    }

    // TEST-BB-976: a device that is registered equipment out of service, or retired, is refused for a modification
    // (the unit stays as it was); the same device in service, or a device not in the register, is recorded as typed.
    [Fact]
    public async Task Modification_OnRegisteredEquipmentOutOfService_IsRefused()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("EQOOS");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var refusedId = await CreateUnitAsync("U-EQOOS-1", sourceProductId, volume: 300m);
        var retiredId = await CreateUnitAsync("U-EQOOS-2", sourceProductId, volume: 300m);
        var inServiceId = await CreateUnitAsync("U-EQOOS-3", sourceProductId, volume: 300m);
        var unregisteredId = await CreateUnitAsync("U-EQOOS-4", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        context.Equipment.AddRange(
            new Equipment { Code = "IRR-OOS-709", Name = "Irradiator", Kind = "Irradiator", OutOfServiceUtc = _factory.Clock.UtcNow.AddDays(-1), OutOfServiceReason = "Dose map failed" },
            new Equipment { Code = "IRR-OLD-709", Name = "Old irradiator", Kind = "Irradiator", IsActive = false },
            new Equipment { Code = "IRR-OK-709", Name = "Irradiator 2", Kind = "Irradiator" });
        await context.SaveChangesAsync();

        var refused = await CreateService(context).ApplySingleAsync(refusedId,
            new PerformSingleModificationRequest(ruleId, null, "Irradiate", DeviceId: "irr-oos-709", IndicatorConfirmed: true));
        Assert.False(refused.Succeeded);
        var stop = Assert.Single(refused.Evaluation!.HardStops);
        Assert.Equal(ModificationDeviceRule.OutOfServiceCode, stop.Code);
        Assert.Contains("IRR-OOS-709 is out of service since", stop.Message);
        Assert.Contains("Dose map failed", stop.Message);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(refusedId))!.Status);

        var retired = await CreateService(context).ApplySingleAsync(retiredId,
            new PerformSingleModificationRequest(ruleId, null, "Irradiate", DeviceId: "IRR-OLD-709", IndicatorConfirmed: true));
        Assert.Contains("retired", Assert.Single(retired.Evaluation!.HardStops).Message);

        Assert.True((await CreateService(context).ApplySingleAsync(inServiceId,
            new PerformSingleModificationRequest(ruleId, null, "Irradiate", DeviceId: "IRR-OK-709", IndicatorConfirmed: true))).Succeeded);
        Assert.True((await CreateService(context).ApplySingleAsync(unregisteredId,
            new PerformSingleModificationRequest(ruleId, null, "Irradiate", DeviceId: "IRR-NOT-REGISTERED", IndicatorConfirmed: true))).Succeeded);
    }

    private async Task<(long SourceProductId, long TargetProductId)> EnsureProductTypesAsync(
        string suffix,
        string? sourceIsbt = null,
        string? targetIsbt = null)
    {
        await using var context = _factory.Create();
        var source = new ProductType
        {
            ProductCode = $"MODSRC-{suffix}",
            Name = "Source Product",
            Isbt128ProductCode = sourceIsbt
        };
        var target = new ProductType
        {
            ProductCode = $"MODTGT-{suffix}",
            Name = "Target Product",
            Isbt128ProductCode = targetIsbt
        };
        context.ProductTypes.AddRange(source, target);
        await context.SaveChangesAsync();
        return (source.Id, target.Id);
    }

    private async Task<long> CreateExpirationCodeAsync(
        string code,
        ExpirationRelativeTo relativeTo = ExpirationRelativeTo.ModificationDateTime)
    {
        if (!ExpirationOffsetCode.TryParse(code, out var offset))
        {
            throw new ArgumentException($"Invalid offset code '{code}'.", nameof(code));
        }

        var storedCode = relativeTo == ExpirationRelativeTo.CollectionDateTime ? $"{code}-COL" : code;
        await using var context = _factory.Create();
        var existing = context.ExpirationModificationCodes.FirstOrDefault(c => c.Code == storedCode);
        if (existing is not null)
        {
            return existing.Id;
        }

        var entity = new ExpirationModificationCode
        {
            Code = storedCode,
            OffsetAmount = offset.Amount,
            OffsetUnit = offset.Unit,
            RelativeTo = relativeTo,
            IsActive = true,
            Version = 1
        };
        context.ExpirationModificationCodes.Add(entity);
        await context.SaveChangesAsync();
        return entity.Id;
    }

    private async Task<long> CreateRuleAsync(
        long sourceProductId,
        long targetProductId,
        ModificationType type,
        string offset = "24H",
        ExpirationRelativeTo relativeTo = ExpirationRelativeTo.ModificationDateTime)
    {
        var codeId = await CreateExpirationCodeAsync(offset, relativeTo);
        await using var context = _factory.Create();
        var rule = new ModificationRule
        {
            ModificationCode = $"T{Guid.NewGuid():N}"[..20],
            SourceProductTypeId = sourceProductId,
            TargetProductTypeId = targetProductId,
            ModificationType = type,
            ExpirationModificationCodeId = codeId,
            IsActive = true,
            Version = 1
        };
        context.ModificationRules.Add(rule);
        await context.SaveChangesAsync();
        return rule.Id;
    }

    private async Task<long> CreateUnitAsync(
        string unitNumber,
        long productTypeId,
        UnitStatus status = UnitStatus.Available,
        AboGroup abo = AboGroup.O,
        RhType rh = RhType.Positive,
        DateTime? expiresUtc = null,
        decimal? volume = null,
        DateTime? collectedUtc = null,
        DonationRestriction donationRestriction = DonationRestriction.Allogeneic,
        long? reservedPatientId = null)
    {
        await using var context = _factory.Create();
        var unit = new BloodUnit
        {
            UnitNumber = unitNumber,
            ProductTypeId = productTypeId,
            Abo = abo,
            RhD = rh,
            ExpiresUtc = expiresUtc ?? _factory.Clock.UtcNow.AddDays(30),
            Status = status,
            Volume = volume,
            CollectedUtc = collectedUtc,
            DonationRestriction = donationRestriction,
            ReservedPatientId = reservedPatientId
        };
        context.BloodUnits.Add(unit);
        await context.SaveChangesAsync();
        return unit.Id;
    }

    private async Task<long> CreateLocationAsync(string code, string name)
    {
        await using var context = _factory.Create();
        var location = new InventoryLocation
        {
            Code = code,
            Name = name,
            LocationType = LocationType.Refrigerator
        };
        context.InventoryLocations.Add(location);
        await context.SaveChangesAsync();
        return location.Id;
    }

    private async Task SetLocationAsync(long unitId, long locationId)
    {
        await using var context = _factory.Create();
        var unit = (await context.BloodUnits.FindAsync(unitId))!;
        unit.CurrentLocationId = locationId;
        await context.SaveChangesAsync();
    }

    private async Task<long> CreateIsbtUnitAsync(
        string din,
        string productCodeData,
        long productTypeId,
        decimal volume,
        DateTime? collectedUtc = null)
    {
        await using var context = _factory.Create();
        var pdc = productCodeData[..5];
        var collection = productCodeData[5..6];
        var division = productCodeData[6..8];
        var identity = ComponentIdentityBuilder.Build(din, productCodeData);
        var collected = collectedUtc ?? _factory.Clock.UtcNow.AddDays(-7);
        var unit = new BloodUnit
        {
            UnitNumber = identity,
            ComponentIdentity = identity,
            ComponentIdentityKey = ComponentIdentityBuilder.BuildUniquenessKey(din, productCodeData, null),
            ProductTypeId = productTypeId,
            Abo = AboGroup.O,
            RhD = RhType.Positive,
            ExpiresUtc = _factory.Clock.UtcNow.AddDays(30),
            Status = UnitStatus.Available,
            Volume = volume,
            CollectedUtc = collected,
            CollectionDateTime = collected,
            Din = din,
            Isbt128DonationId = din,
            ProductCodeData = productCodeData,
            ProductDescriptionCode = pdc,
            CollectionTypeCode = collection,
            DivisionCode = division,
            Isbt128ProductCode = productCodeData
        };
        context.BloodUnits.Add(unit);
        await context.SaveChangesAsync();
        return unit.Id;
    }

    [Theory]
    [InlineData(ModificationType.Irradiate)]
    [InlineData(ModificationType.Thaw)]
    [InlineData(ModificationType.VolumeReduction)]
    [InlineData(ModificationType.Leukoreduction)]
    // TEST-BB-1385 (end-user testing loop 2 tick 3): freezing, deglycerolizing, plasma reduction and rejuvenation can be
    // set up and performed like any one-to-one modification.
    [InlineData(ModificationType.Freeze)]
    [InlineData(ModificationType.Deglycerolize)]
    [InlineData(ModificationType.PlasmaReduction)]
    [InlineData(ModificationType.Rejuvenate)]
    // TEST-BB-1464 (end-user testing loop 3 tick 111): pathogen reduction is set up and performed the same way.
    [InlineData(ModificationType.PathogenReduction)]
    public async Task ApplySingle_HappyPath_RetiresSourceAndCreatesResult(ModificationType type)
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync($"SINGLE-{type}");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, type, "24H");
        var sourceId = await CreateUnitAsync($"U-{type}-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "Clinical need"));

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Modification);
        Assert.Equal(type, result.Modification!.ModificationType);
        var resultUnit = Assert.Single(result.ResultUnits!);
        Assert.Equal(UnitStatus.Quarantine, resultUnit.Status);
        Assert.Equal(targetProductId, resultUnit.ProductTypeId);
        Assert.Equal(_factory.Clock.UtcNow.AddHours(24), resultUnit.ExpiresUtc);

        await using var verify = _factory.Create();
        var source = await verify.BloodUnits.FindAsync(sourceId);
        Assert.Equal(UnitStatus.Modified, source!.Status);

        var auditEvent = await verify.AuditEvents
            .Where(a => a.EntityType == nameof(UnitModification) && a.EntityId == result.Modification.Id && a.EventType == AuditEventType.Modify)
            .SingleAsync();
        Assert.Equal("Clinical need", auditEvent.Reason);
    }

    [Fact]
    public async Task ApplySingle_WithoutInventoryModify_IsHardStopped()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("PERM");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var sourceId = await CreateUnitAsync("U-PERM-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var denied = await CreateService(context, new FixedPermissionEvaluator(1, PermissionCodes.InventoryRelease))
            .ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "Clinical need"));
        Assert.False(denied.Succeeded);
        Assert.NotNull(denied.Evaluation);
        Assert.Contains(denied.Evaluation!.HardStops, r => r.Code == InventoryAuthorizationRule.ModifyCode);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(sourceId))!.Status);

        var allowed = await CreateService(context, new FixedPermissionEvaluator(1, PermissionCodes.InventoryModify))
            .ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "Clinical need"));
        Assert.True(allowed.Succeeded, allowed.Error);
        Assert.Equal(UnitStatus.Quarantine, Assert.Single(allowed.ResultUnits!).Status);
    }

    [Fact]
    public async Task ApplySingle_ExpirationCappedAtSourceExpiry()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("CAP");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "5D");
        var nearExpiry = _factory.Clock.UtcNow.AddHours(6);
        var sourceId = await CreateUnitAsync("U-CAP-SRC", sourceProductId, expiresUtc: nearExpiry);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "Cap test"));

        Assert.True(result.Succeeded);
        Assert.Equal(nearExpiry, result.ResultUnits!.Single().ExpiresUtc);
    }

    [Fact]
    public async Task ApplySingle_SourceNotAvailable_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("BADSTATUS");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        var sourceId = await CreateUnitAsync("U-BADSTATUS-SRC", sourceProductId, status: UnitStatus.Quarantine);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "attempt"));

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Evaluation);
        Assert.True(result.Evaluation!.IsHardStopped);
        Assert.Contains(result.Evaluation.HardStops, r => r.Code == "MOD-STATUS-INVALID");
    }

    // TEST-BB-1022: a thawed unit may not stay in the freezer its source came from: without a result location the thaw is
    // refused and nothing changes; with a refrigerator chosen the result goes there; a freezer or a location that does
    // not take the component is refused (end-user testing pass 13).
    [Fact]
    public async Task Thaw_FromAFreezer_NeedsARefrigeratorForTheResult()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("THAWLOC");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Thaw, "24H");
        var key = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        long freezerId, fridgeId, plateletId;
        await using (var c = _factory.Create())
        {
            var freezer = new InventoryLocation { Code = $"FRZ-{key}", Name = "Plasma freezer", LocationType = LocationType.Freezer };
            var fridge = new InventoryLocation { Code = $"FRG-{key}", Name = "Main fridge", LocationType = LocationType.Refrigerator };
            var incubator = new InventoryLocation
            {
                Code = $"PLT-{key}", Name = "Incubator", LocationType = LocationType.PlateletIncubator,
                AllowsRbc = false, AllowsPlasma = false, AllowsCryo = false, AllowsWholeBlood = false
            };
            c.InventoryLocations.AddRange(freezer, fridge, incubator);
            await c.SaveChangesAsync();
            (freezerId, fridgeId, plateletId) = (freezer.Id, fridge.Id, incubator.Id);
        }

        var sourceId = await CreateUnitAsync($"U-THAWLOC-{key}", sourceProductId, volume: 250m);
        await using (var c = _factory.Create())
        {
            (await c.BloodUnits.FindAsync(sourceId))!.CurrentLocationId = freezerId;
            await c.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var service = CreateService(context);
        var stays = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "OR request"));
        Assert.False(stays.Succeeded);
        Assert.Contains("cannot stay in", stays.Error);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.AsNoTracking().SingleAsync(u => u.Id == sourceId)).Status);

        var toFreezer = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "OR request", ResultLocationId: freezerId));
        Assert.Contains("a freezer", toFreezer.Error);
        var toIncubator = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "OR request", ResultLocationId: plateletId));
        Assert.Contains("does not take", toIncubator.Error);

        var thawed = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "OR request", ResultLocationId: fridgeId));
        Assert.True(thawed.Succeeded, thawed.Error);
        Assert.Equal(fridgeId, Assert.Single(thawed.ResultUnits!).CurrentLocationId);
    }

    [Fact]
    public async Task ApplySingle_ExpiredSource_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("EXPIRED");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Thaw);
        var sourceId = await CreateUnitAsync("U-EXPIRED-SRC", sourceProductId, expiresUtc: _factory.Clock.UtcNow.AddHours(-1));

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == "MOD-EXPIRED");
    }

    [Fact]
    public async Task ApplySingle_InactiveRule_Fails()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("INACTIVERULE");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        await using (var context = _factory.Create())
        {
            var rule = await context.ModificationRules.FindAsync(ruleId);
            rule!.IsActive = false;
            await context.SaveChangesAsync();
        }
        var sourceId = await CreateUnitAsync("U-INACTIVERULE-SRC", sourceProductId);

        await using var svcContext = _factory.Create();
        var service = CreateService(svcContext);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains("inactive", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ApplySingle_WithoutReason_Fails()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("NOREASON");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        var sourceId = await CreateUnitAsync("U-NOREASON-SRC", sourceProductId);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "  "));

        Assert.False(result.Succeeded);
        Assert.Contains("reason", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Divide_HappyPath_CreatesMultipleResultsAndRetiresSource()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVIDE");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide, "5D");
        var sourceId = await CreateUnitAsync("U-DIVIDE-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var children = new[]
        {
            new DivideChildSpec("A", 150m),
            new DivideChildSpec("B", 150m)
        };
        var result = await service.DivideAsync(sourceId, new PerformDivideRequest(ruleId, children, "Split for pediatric use"));

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.ResultUnits!.Count);
        Assert.Contains(result.ResultUnits, u => u.UnitNumber == "U-DIVIDE-SRC-0A");
        Assert.Contains(result.ResultUnits, u => u.UnitNumber == "U-DIVIDE-SRC-0B");
        Assert.Contains(result.ResultUnits, u => u.DivisionCode == "0A" && u.Volume == 150m);
        Assert.Contains(result.ResultUnits, u => u.DivisionCode == "0B" && u.Volume == 150m);
        Assert.All(result.ResultUnits, u => Assert.Equal(UnitStatus.Quarantine, u.Status));

        await using var verify = _factory.Create();
        var source = await verify.BloodUnits.FindAsync(sourceId);
        Assert.Equal(UnitStatus.Modified, source!.Status);
    }

    [Fact]
    public async Task Divide_SingleChild_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVIDE1");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide);
        var sourceId = await CreateUnitAsync("U-DIVIDE1-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var children = new[] { new DivideChildSpec("A", 150m) };
        var result = await service.DivideAsync(sourceId, new PerformDivideRequest(ruleId, children, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == "MOD-DIVIDE-MIN-TARGETS");
    }

    [Fact]
    public async Task Divide_VolumesExceedSource_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVIDEVOL");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide);
        var sourceId = await CreateUnitAsync("U-DIVIDEVOL-SRC", sourceProductId, volume: 200m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var children = new[] { new DivideChildSpec("A", 150m), new DivideChildSpec("B", 150m) };
        var result = await service.DivideAsync(sourceId, new PerformDivideRequest(ruleId, children, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == "MOD-VOLUME-EXCEEDS-SOURCE");
    }

    [Fact]
    public async Task Divide_VolumesShortOfSource_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVIDESHORT");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide);
        var sourceId = await CreateUnitAsync("U-DIVIDESHORT-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var children = new[] { new DivideChildSpec("A", 150m), new DivideChildSpec("B", 100m) };
        var result = await service.DivideAsync(sourceId, new PerformDivideRequest(ruleId, children, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == UnitModificationEligibilityRule.VolumeUnaccountedCode);

        await using var verify = _factory.Create();
        var source = await verify.BloodUnits.FindAsync(sourceId);
        Assert.Equal(UnitStatus.Available, source!.Status);
        Assert.Equal(300m, source.Volume);
    }

    [Fact]
    public async Task ApplySingle_ResultVolumeWithinSource_Succeeds()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("SINGLEVOL");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.VolumeReduction, "24H");
        var sourceId = await CreateUnitAsync("U-SINGLEVOL-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(
            sourceId, new PerformSingleModificationRequest(ruleId, 220m, "Volume reduced for pediatric aliquot alternative"));

        Assert.True(result.Succeeded);
        var resultUnit = Assert.Single(result.ResultUnits!);
        Assert.Equal(220m, resultUnit.Volume);
    }

    [Fact]
    public async Task ApplySingle_ResultVolumeExceedsSource_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("SINGLEVOLX");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var sourceId = await CreateUnitAsync("U-SINGLEVOLX-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(
            sourceId, new PerformSingleModificationRequest(ruleId, 350m, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == UnitModificationEligibilityRule.VolumeExceedsSourceCode);

        await using var verify = _factory.Create();
        var source = await verify.BloodUnits.FindAsync(sourceId);
        Assert.Equal(UnitStatus.Available, source!.Status);
        Assert.Equal(300m, source.Volume);
    }

    [Fact]
    public async Task Divide_MissingChildVolume_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVIDEMISS");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide);
        var sourceId = await CreateUnitAsync("U-DIVIDEMISS-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var children = new[] { new DivideChildSpec(null, 150m), new DivideChildSpec(null, null) };
        var result = await service.DivideAsync(sourceId, new PerformDivideRequest(ruleId, children, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == UnitModificationEligibilityRule.VolumeRequiredCode);
    }

    [Fact]
    public async Task Divide_IsbtSameProduct_GeneratesV0AAndV0BWithoutExtraProductType()
    {
        var (sourceProductId, _) = await EnsureProductTypesAsync("DIVISBT", "E0336", "E0336");
        var ruleId = await CreateRuleAsync(sourceProductId, sourceProductId, ModificationType.Divide, "5D");
        var sourceId = await CreateIsbtUnitAsync("W123425111111", "E0336V00", sourceProductId, 300m);
        var productCountBefore = await CountProductTypesAsync();

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.DivideAsync(
            sourceId,
            new PerformDivideRequest(ruleId, [new DivideChildSpec(null, 150m), new DivideChildSpec(null, 150m)], "ISBT split"));

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(2, result.ResultUnits!.Count);
        Assert.Contains(result.ResultUnits, u => u.ProductCodeData == "E0336V0A" && u.Volume == 150m);
        Assert.Contains(result.ResultUnits, u => u.ProductCodeData == "E0336V0B" && u.Volume == 150m);
        Assert.All(result.ResultUnits, u =>
        {
            Assert.Equal(sourceProductId, u.ProductTypeId);
            Assert.Equal("W123425111111", u.Din);
            Assert.Equal(ComponentIdentityBuilder.Build(u.Din!, u.ProductCodeData!), u.ComponentIdentity);
            Assert.Equal(u.ComponentIdentity, u.UnitNumber);
        });
        Assert.Equal(productCountBefore, await CountProductTypesAsync());
    }

    [Fact]
    public async Task Divide_IsbtProductChange_UsesRuleTargetProductCode()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVCHG", "E0023", "E0336");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide, "5D");
        var sourceId = await CreateIsbtUnitAsync("W123425222222", "E0023V00", sourceProductId, 450m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.DivideAsync(
            sourceId,
            new PerformDivideRequest(ruleId, [new DivideChildSpec(null, 200m), new DivideChildSpec(null, 250m)], "WB to RBC"));

        Assert.True(result.Succeeded, result.Error);
        Assert.Contains(result.ResultUnits!, u => u.ProductCodeData == "E0336V0A" && u.Volume == 200m && u.ProductTypeId == targetProductId);
        Assert.Contains(result.ResultUnits!, u => u.ProductCodeData == "E0336V0B" && u.Volume == 250m && u.ProductTypeId == targetProductId);
    }

    [Fact]
    public async Task Divide_IsbtSubdivide_GeneratesVAaAndVAb()
    {
        var (sourceProductId, _) = await EnsureProductTypesAsync("DIVSUB", "E0336", "E0336");
        var ruleId = await CreateRuleAsync(sourceProductId, sourceProductId, ModificationType.Divide, "5D");
        var sourceId = await CreateIsbtUnitAsync("W123425333333", "E0336V0A", sourceProductId, 150m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.DivideAsync(
            sourceId,
            new PerformDivideRequest(ruleId, [new DivideChildSpec(null, 75m), new DivideChildSpec(null, 75m)], "subdivide"));

        Assert.True(result.Succeeded, result.Error);
        Assert.Contains(result.ResultUnits!, u => u.ProductCodeData == "E0336VAa" && u.DivisionCode == "Aa");
        Assert.Contains(result.ResultUnits!, u => u.ProductCodeData == "E0336VAb" && u.DivisionCode == "Ab");
    }

    [Fact]
    public async Task Divide_SecondLevelIsbt_IsBlocked()
    {
        var (sourceProductId, _) = await EnsureProductTypesAsync("DIVL2", "E0336", "E0336");
        var ruleId = await CreateRuleAsync(sourceProductId, sourceProductId, ModificationType.Divide, "5D");
        var sourceId = await CreateIsbtUnitAsync("W123425444444", "E0336VAa", sourceProductId, 75m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.DivideAsync(
            sourceId,
            new PerformDivideRequest(ruleId, [new DivideChildSpec(null, 35m), new DivideChildSpec(null, 40m)], "too deep"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == IsbtDivisionCode.LevelExceededCode);
    }

    private async Task<int> CountProductTypesAsync()
    {
        await using var context = _factory.Create();
        return await context.ProductTypes.CountAsync();
    }

    // TEST-BB-1415 (mixed-ABO pooling phase 3, OCD-094): when the cryoprecipitate target allows mixed-ABO pools, A and O
    // (and Rh positive and negative) sources pool into a Mixed, Rh-positive unit that records each source; without the
    // setting the same sources are refused.
    [Fact]
    public async Task Pool_MixedAbo_AllowedOnlyWhenTheCryoTargetAllowsIt()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("MIXCRYO");
        await using (var setup = _factory.Create())
        {
            var target = await setup.ProductTypes.FindAsync(targetProductId);
            target!.ComponentClass = ComponentClass.Cryoprecipitate;
            await setup.SaveChangesAsync();
        }

        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var a = await CreateUnitAsync("U-MIXCRYO-A", sourceProductId, abo: AboGroup.A, rh: RhType.Negative, volume: 15m);
        var o = await CreateUnitAsync("U-MIXCRYO-O", sourceProductId, abo: AboGroup.O, rh: RhType.Positive, volume: 15m);

        await using (var refusedContext = _factory.Create())
        {
            var refused = await CreateService(refusedContext).PoolAsync(new PerformPoolRequest(new[] { a, o }, ruleId, "Cryo pool"));
            Assert.False(refused.Succeeded);
            Assert.Contains(refused.Evaluation!.Results, r => r.Code == UnitModificationEligibilityRule.PoolAboMismatchCode);
        }

        await using (var allow = _factory.Create())
        {
            (await allow.ProductTypes.FindAsync(targetProductId))!.AllowMixedAboPool = true;
            await allow.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var pooled = await CreateService(context).PoolAsync(new PerformPoolRequest(new[] { a, o }, ruleId, "Cryo pool"));

        Assert.True(pooled.Succeeded, pooled.Error);
        var unit = Assert.Single(pooled.ResultUnits!);
        Assert.Equal(AboGroup.Mixed, unit.Abo);
        Assert.Equal(RhType.Positive, unit.RhD);
        Assert.Equal([new PoolComponent(AboGroup.A, RhType.Negative), new PoolComponent(AboGroup.O, RhType.Positive)],
            PoolComponents.Parse(unit.PoolComponentsJson));
    }

    [Fact]
    public async Task Pool_HappyPath_CreatesSingleResultAndRetiresAllSources()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOL");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var source1 = await CreateUnitAsync("U-POOL-1", sourceProductId, volume: 200m);
        var source2 = await CreateUnitAsync("U-POOL-2", sourceProductId, volume: 200m);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.PoolAsync(new PerformPoolRequest(new[] { source1, source2 }, ruleId, "Pooling platelets"));

        Assert.True(result.Succeeded);
        var resultUnit = Assert.Single(result.ResultUnits!);
        Assert.Equal(400m, resultUnit.Volume);
        Assert.Equal(UnitStatus.Quarantine, resultUnit.Status);

        await using var verify = _factory.Create();
        Assert.Equal(UnitStatus.Modified, (await verify.BloodUnits.FindAsync(source1))!.Status);
        Assert.Equal(UnitStatus.Modified, (await verify.BloodUnits.FindAsync(source2))!.Status);

        var links = await verify.UnitModificationUnits.Where(l => l.UnitModificationId == result.Modification!.Id).ToListAsync();
        Assert.Equal(3, links.Count); // 2 sources + 1 result
        Assert.Equal(2, links.Count(l => l.Role == ModificationUnitRole.Source));
        Assert.Single(links, l => l.Role == ModificationUnitRole.Result);

        // TEST-BB-1397 (mixed-ABO pooling phase 1): the pool records each source's ABO/Rh; a single-unit result does not.
        var pooled = await verify.BloodUnits.FindAsync(resultUnit.Id);
        var s1 = await verify.BloodUnits.FindAsync(source1);
        var components = PoolComponents.Parse(pooled!.PoolComponentsJson);
        Assert.Equal(2, components.Count);
        Assert.All(components, c => Assert.Equal(new PoolComponent(s1!.Abo, s1.RhD), c));
        Assert.False(PoolComponents.IsMixed(components));
        Assert.Null((await verify.BloodUnits.FindAsync(source1))!.PoolComponentsJson);
    }

    [Fact]
    public async Task Pool_MissingVolumeAmongKnownVolumes_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLVOLX");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var knownId = await CreateUnitAsync("U-POOLVOLX-1", sourceProductId, volume: 200m);
        var missingId = await CreateUnitAsync("U-POOLVOLX-2", sourceProductId);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([knownId, missingId], ruleId, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, stop => stop.Code == UnitModificationEligibilityRule.PoolVolumeCode);

        await using var verify = _factory.Create();
        var known = (await verify.BloodUnits.FindAsync(knownId))!;
        var missing = (await verify.BloodUnits.FindAsync(missingId))!;
        Assert.Equal(UnitStatus.Available, known.Status);
        Assert.Equal(200m, known.Volume);
        Assert.Equal(UnitStatus.Available, missing.Status);
        Assert.Null(missing.Volume);
    }

    [Fact]
    public async Task Pool_RecordedVolumes_SumOntoTheResult_AndAuditKeepsTheSources()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLVOL");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var firstId = await CreateUnitAsync("U-POOLVOL-1", sourceProductId, volume: 200m);
        var secondId = await CreateUnitAsync("U-POOLVOL-2", sourceProductId, volume: 150m);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool recorded volumes"));

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(350m, Assert.Single(result.ResultUnits!).Volume);

        await using var verify = _factory.Create();
        var auditEvent = await verify.AuditEvents
            .Where(a => a.EntityType == nameof(UnitModification) && a.EntityId == result.Modification!.Id && a.EventType == AuditEventType.Modify)
            .SingleAsync();
        Assert.Contains("SourceVolumes", auditEvent.OldValueJson);
        Assert.Contains("200", auditEvent.OldValueJson);
        Assert.Contains("150", auditEvent.OldValueJson);
        Assert.Contains("ResultVolumes", auditEvent.NewValueJson);
        Assert.Contains("350", auditEvent.NewValueJson);
    }

    [Fact]
    public async Task Pool_DifferentLocations_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLLOCX");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var fridgeId = await CreateLocationAsync("POOLLOCX-A", "Fridge A");
        var freezerId = await CreateLocationAsync("POOLLOCX-B", "Freezer B");
        var firstId = await CreateUnitAsync("U-POOLLOCX-1", sourceProductId, volume: 200m);
        var secondId = await CreateUnitAsync("U-POOLLOCX-2", sourceProductId, volume: 150m);
        await SetLocationAsync(firstId, fridgeId);
        await SetLocationAsync(secondId, freezerId);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, stop => stop.Code == UnitModificationEligibilityRule.PoolLocationCode);

        await using var verify = _factory.Create();
        Assert.Equal(UnitStatus.Available, (await verify.BloodUnits.FindAsync(firstId))!.Status);
        Assert.Equal(fridgeId, (await verify.BloodUnits.FindAsync(firstId))!.CurrentLocationId);
        Assert.Equal(UnitStatus.Available, (await verify.BloodUnits.FindAsync(secondId))!.Status);
        Assert.Equal(freezerId, (await verify.BloodUnits.FindAsync(secondId))!.CurrentLocationId);
    }

    [Fact]
    public async Task Pool_SameLocation_KeepsThatLocationOnTheResult()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLLOC");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var fridgeId = await CreateLocationAsync("POOLLOC-A", "Fridge A");
        var firstId = await CreateUnitAsync("U-POOLLOC-1", sourceProductId, volume: 200m);
        var secondId = await CreateUnitAsync("U-POOLLOC-2", sourceProductId, volume: 150m);
        await SetLocationAsync(firstId, fridgeId);
        await SetLocationAsync(secondId, fridgeId);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool in one fridge"));

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(fridgeId, Assert.Single(result.ResultUnits!).CurrentLocationId);

        await using var verify = _factory.Create();
        var auditEvent = await verify.AuditEvents
            .Where(a => a.EntityType == nameof(UnitModification) && a.EntityId == result.Modification!.Id && a.EventType == AuditEventType.Modify)
            .SingleAsync();
        Assert.Contains("SourceLocationIds", auditEvent.OldValueJson);
        Assert.Contains(fridgeId.ToString(), auditEvent.OldValueJson);
        Assert.Contains("ResultLocationIds", auditEvent.NewValueJson);
    }

    [Fact]
    public async Task GetHistory_ShowsWhereTheResultWasMade_AfterItIsMoved()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("HISTLOC");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var fridgeId = await CreateLocationAsync("HISTLOC-A", "Fridge A");
        var benchId = await CreateLocationAsync("HISTLOC-B", "Issue bench");
        var firstId = await CreateUnitAsync("U-HISTLOC-1", sourceProductId, volume: 200m);
        var secondId = await CreateUnitAsync("U-HISTLOC-2", sourceProductId, volume: 150m);
        await SetLocationAsync(firstId, fridgeId);
        await SetLocationAsync(secondId, fridgeId);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var pooled = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool in fridge"));
        Assert.True(pooled.Succeeded, pooled.Error);
        var resultId = Assert.Single(pooled.ResultUnits!).Id;

        await using (var move = _factory.Create())
        {
            var resultUnit = (await move.BloodUnits.FindAsync(resultId))!;
            resultUnit.CurrentLocationId = benchId;
            move.InventoryStatusHistory.Add(new InventoryStatusHistory
            {
                BloodProductId = resultId,
                FromStatus = UnitStatus.Quarantine,
                ToStatus = UnitStatus.Quarantine,
                FromLocationId = fridgeId,
                ToLocationId = benchId,
                Reason = "Moved to the issue bench",
                ChangedBy = "mover",
                ChangedUtc = _factory.Clock.UtcNow.AddMinutes(5),
                RelatedEntityType = "Transfer"
            });
            await move.SaveChangesAsync();
        }

        await using var read = _factory.Create();
        var history = await CreateService(read).GetHistoryAsync(firstId);
        var row = Assert.Single(history);
        var resultSummary = Assert.Single(row.Units, unit => unit.Role == ModificationUnitRole.Result);
        Assert.Equal(fridgeId, resultSummary.ResultLocationId);
        Assert.Equal("Fridge A", resultSummary.ResultLocationName);
        Assert.Equal(benchId, resultSummary.CurrentLocationId);
        Assert.Equal("Issue bench", resultSummary.CurrentLocationName);
        Assert.True(resultSummary.ResultHasLeftCreationLocation);
        Assert.Equal(_factory.Clock.UtcNow.AddMinutes(5), resultSummary.LocationLeftUtc);
        Assert.Equal("Moved to the issue bench", resultSummary.LocationLeftReason);
        Assert.Equal("mover", resultSummary.LocationLeftBy);
        Assert.All(row.Units.Where(unit => unit.Role == ModificationUnitRole.Source), unit =>
        {
            Assert.Null(unit.ResultLocationId);
            Assert.Null(unit.ResultLocationName);
            Assert.Null(unit.LocationLeftBy);
        });

        var created = await read.InventoryStatusHistory
            .SingleAsync(item => item.BloodProductId == resultId && item.FromStatus == null);
        Assert.Equal(pooled.Modification!.Id, created.RelatedEntityId);
    }

    [Fact]
    public async Task GetHistory_MoveWithoutAStatusRow_ShowsTheNewPlaceWithoutATimeOrReason()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("HISTWHY");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var fridgeId = await CreateLocationAsync("HISTWHY-A", "Fridge A");
        var benchId = await CreateLocationAsync("HISTWHY-B", "Issue bench");
        var firstId = await CreateUnitAsync("U-HISTWHY-1", sourceProductId, volume: 200m);
        var secondId = await CreateUnitAsync("U-HISTWHY-2", sourceProductId, volume: 150m);
        await SetLocationAsync(firstId, fridgeId);
        await SetLocationAsync(secondId, fridgeId);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var pooled = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool then edit location"));
        Assert.True(pooled.Succeeded, pooled.Error);
        var resultId = Assert.Single(pooled.ResultUnits!).Id;
        await SetLocationAsync(resultId, benchId);

        await using var read = _factory.Create();
        var history = await CreateService(read).GetHistoryAsync(firstId);
        var resultSummary = Assert.Single(Assert.Single(history).Units, unit => unit.Role == ModificationUnitRole.Result);
        Assert.Equal(fridgeId, resultSummary.ResultLocationId);
        Assert.Equal(benchId, resultSummary.CurrentLocationId);
        Assert.True(resultSummary.ResultHasLeftCreationLocation);
        Assert.Null(resultSummary.LocationLeftUtc);
        Assert.Null(resultSummary.LocationLeftReason);
        Assert.Null(resultSummary.LocationLeftBy);
    }

    [Fact]
    public async Task GetHistory_MoveWithoutAPerson_ShowsTimeAndReasonWithoutAName()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("HISTWHO");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var fridgeId = await CreateLocationAsync("HISTWHO-A", "Fridge A");
        var benchId = await CreateLocationAsync("HISTWHO-B", "Issue bench");
        var firstId = await CreateUnitAsync("U-HISTWHO-1", sourceProductId, volume: 200m);
        var secondId = await CreateUnitAsync("U-HISTWHO-2", sourceProductId, volume: 150m);
        await SetLocationAsync(firstId, fridgeId);
        await SetLocationAsync(secondId, fridgeId);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var pooled = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool then move without a name"));
        Assert.True(pooled.Succeeded, pooled.Error);
        var resultId = Assert.Single(pooled.ResultUnits!).Id;

        await using (var move = _factory.Create())
        {
            var resultUnit = (await move.BloodUnits.FindAsync(resultId))!;
            resultUnit.CurrentLocationId = benchId;
            move.InventoryStatusHistory.Add(new InventoryStatusHistory
            {
                BloodProductId = resultId,
                FromStatus = UnitStatus.Quarantine,
                ToStatus = UnitStatus.Quarantine,
                FromLocationId = fridgeId,
                ToLocationId = benchId,
                Reason = "Moved to the issue bench",
                ChangedBy = "  ",
                ChangedUtc = _factory.Clock.UtcNow.AddMinutes(5),
                RelatedEntityType = "Transfer"
            });
            await move.SaveChangesAsync();
        }

        await using var read = _factory.Create();
        var history = await CreateService(read).GetHistoryAsync(firstId);
        var resultSummary = Assert.Single(Assert.Single(history).Units, unit => unit.Role == ModificationUnitRole.Result);
        Assert.Equal(_factory.Clock.UtcNow.AddMinutes(5), resultSummary.LocationLeftUtc);
        Assert.Equal("Moved to the issue bench", resultSummary.LocationLeftReason);
        Assert.Null(resultSummary.LocationLeftBy);
    }

    [Fact]
    public async Task GetHistory_StillAtTheCreationLocation_DoesNotMarkAMove()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("HISTSTAY");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var fridgeId = await CreateLocationAsync("HISTSTAY-A", "Fridge A");
        var firstId = await CreateUnitAsync("U-HISTSTAY-1", sourceProductId, volume: 200m);
        var secondId = await CreateUnitAsync("U-HISTSTAY-2", sourceProductId, volume: 150m);
        await SetLocationAsync(firstId, fridgeId);
        await SetLocationAsync(secondId, fridgeId);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var pooled = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool and leave it"));
        Assert.True(pooled.Succeeded, pooled.Error);

        var history = await service.GetHistoryAsync(firstId);
        var resultSummary = Assert.Single(Assert.Single(history).Units, unit => unit.Role == ModificationUnitRole.Result);
        Assert.Equal(fridgeId, resultSummary.ResultLocationId);
        Assert.Equal(fridgeId, resultSummary.CurrentLocationId);
        Assert.Equal("Fridge A", resultSummary.CurrentLocationName);
        Assert.False(resultSummary.ResultHasLeftCreationLocation);
        Assert.Null(resultSummary.LocationLeftUtc);
        Assert.Null(resultSummary.LocationLeftReason);
        Assert.Null(resultSummary.LocationLeftBy);
    }

    [Fact]
    public async Task GetHistory_WithoutALocation_ShowsNone()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("HISTNONE");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var firstId = await CreateUnitAsync("U-HISTNONE-1", sourceProductId, volume: 100m);
        var secondId = await CreateUnitAsync("U-HISTNONE-2", sourceProductId, volume: 80m);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var pooled = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool with no location"));
        Assert.True(pooled.Succeeded, pooled.Error);

        var history = await service.GetHistoryAsync(firstId);
        var resultSummary = Assert.Single(Assert.Single(history).Units, unit => unit.Role == ModificationUnitRole.Result);
        Assert.Null(resultSummary.ResultLocationId);
        Assert.Null(resultSummary.ResultLocationName);
        Assert.Null(resultSummary.CurrentLocationId);
        Assert.False(resultSummary.ResultHasLeftCreationLocation);
        Assert.Null(resultSummary.LocationLeftUtc);
        Assert.Null(resultSummary.LocationLeftReason);
        Assert.Null(resultSummary.LocationLeftBy);
    }

    [Fact]
    public async Task Pool_SingleSource_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOL1");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool);
        var source1 = await CreateUnitAsync("U-POOL1-1", sourceProductId);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.PoolAsync(new PerformPoolRequest(new[] { source1 }, ruleId, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == "MOD-POOL-MIN-SOURCES");
    }

    [Fact]
    public async Task Pool_AboMismatch_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLABO");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool);
        var source1 = await CreateUnitAsync("U-POOLABO-1", sourceProductId, abo: AboGroup.O);
        var source2 = await CreateUnitAsync("U-POOLABO-2", sourceProductId, abo: AboGroup.A);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.PoolAsync(new PerformPoolRequest(new[] { source1, source2 }, ruleId, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == "MOD-POOL-ABO-MISMATCH");
    }

    [Fact]
    public async Task Pool_RhMismatch_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLRH");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool);
        var source1 = await CreateUnitAsync("U-POOLRH-1", sourceProductId, rh: RhType.Positive);
        var source2 = await CreateUnitAsync("U-POOLRH-2", sourceProductId, rh: RhType.Negative);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.PoolAsync(new PerformPoolRequest(new[] { source1, source2 }, ruleId, "attempt"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == "MOD-POOL-ABO-MISMATCH");
    }

    [Fact]
    public async Task Pool_ExpirationUsesEarliestSource()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLEXP");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "10D");
        var earlyExpiry = _factory.Clock.UtcNow.AddDays(2);
        var source1 = await CreateUnitAsync("U-POOLEXP-1", sourceProductId, expiresUtc: earlyExpiry);
        var source2 = await CreateUnitAsync("U-POOLEXP-2", sourceProductId, expiresUtc: _factory.Clock.UtcNow.AddDays(20));

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.PoolAsync(new PerformPoolRequest(new[] { source1, source2 }, ruleId, "Pool with mismatched expiry"));

        Assert.True(result.Succeeded);
        Assert.Equal(earlyExpiry, result.ResultUnits!.Single().ExpiresUtc);
    }

    [Fact]
    public async Task GetEligibleModifications_ReturnsOnlyActiveRulesForUnitsProduct()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("ELIGIBLE");
        var (otherSourceId, otherTargetId) = await EnsureProductTypesAsync("ELIGIBLE-OTHER");
        var activeRuleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        await CreateRuleAsync(otherSourceId, otherTargetId, ModificationType.Thaw);
        var unitId = await CreateUnitAsync("U-ELIGIBLE-1", sourceProductId);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var eligible = await service.GetEligibleModificationsAsync(unitId);

        var only = Assert.Single(eligible);
        Assert.Equal(activeRuleId, only.RuleId);
        Assert.Equal(ModificationType.Irradiate, only.ModificationType);
    }

    [Fact]
    public async Task GetEligibleModifications_ModifiedUnit_ReturnsNone()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("ELIGMOD");
        await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        var unitId = await CreateUnitAsync("U-ELIGMOD-1", sourceProductId);
        await using (var update = _factory.Create())
        {
            var unit = (await update.BloodUnits.FindAsync(unitId))!;
            unit.Status = UnitStatus.Modified;
            await update.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var eligible = await CreateService(context).GetEligibleModificationsAsync(unitId);

        Assert.Empty(eligible);
    }

    [Fact]
    public async Task GetEligibleModifications_AssignedUnit_StillListsRules()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("ELIGASN");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        var unitId = await CreateUnitAsync("U-ELIGASN-1", sourceProductId);
        await using (var update = _factory.Create())
        {
            var unit = (await update.BloodUnits.FindAsync(unitId))!;
            unit.Status = UnitStatus.Assigned;
            await update.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var eligible = await CreateService(context).GetEligibleModificationsAsync(unitId);

        Assert.Equal(ruleId, Assert.Single(eligible).RuleId);
    }

    [Fact]
    public async Task GetHistory_ReturnsModificationForBothSourceAndResultUnits()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("HISTORY");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        var sourceId = await CreateUnitAsync("U-HISTORY-SRC", sourceProductId);

        long resultUnitId;
        await using (var context = _factory.Create())
        {
            var service = CreateService(context);
            var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "History test"));
            resultUnitId = result.ResultUnits!.Single().Id;
        }

        await using var verifyContext = _factory.Create();
        var verifyService = CreateService(verifyContext);

        var sourceHistory = await verifyService.GetHistoryAsync(sourceId);
        Assert.Single(sourceHistory);

        var resultHistory = await verifyService.GetHistoryAsync(resultUnitId);
        Assert.Single(resultHistory);
        Assert.Equal(sourceHistory[0].Id, resultHistory[0].Id);
    }

    [Fact]
    public async Task GetHistory_NamesThePatientWhenAnOrderPointsAtTheModification()
    {
        var key = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync($"HISTPT{key}");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate);
        var sourceId = await CreateUnitAsync($"U-HISTPT-{key}", sourceProductId);

        long namedModificationId;
        await using (var context = _factory.Create())
        {
            var service = CreateService(context);
            var applied = await service.ApplySingleAsync(
                sourceId, new PerformSingleModificationRequest(ruleId, null, "Named order"));
            Assert.True(applied.Succeeded, applied.Error);
            namedModificationId = applied.Modification!.Id;
        }

        await using var arrange = _factory.Create();
        UnitModification MakeModification(ModificationType type, string reason) => new()
        {
            ModificationRuleId = ruleId,
            ModificationType = type,
            ExpirationOffsetCodeApplied = "24H",
            ResultExpiresUtc = _factory.Clock.UtcNow.AddHours(24),
            Reason = reason,
            PerformedBy = "tech",
            PerformedUtc = _factory.Clock.UtcNow
        };
        var unlinked = MakeModification(ModificationType.Wash, "Bench only");
        var blankName = MakeModification(ModificationType.Thaw, "Blank name");
        var disagree = MakeModification(ModificationType.Pool, "Two orders");
        arrange.UnitModifications.AddRange(unlinked, blankName, disagree);
        await arrange.SaveChangesAsync();
        arrange.UnitModificationUnits.AddRange(
            new UnitModificationUnit { UnitModificationId = unlinked.Id, BloodProductId = sourceId, Role = ModificationUnitRole.Source },
            new UnitModificationUnit { UnitModificationId = blankName.Id, BloodProductId = sourceId, Role = ModificationUnitRole.Source },
            new UnitModificationUnit { UnitModificationId = disagree.Id, BloodProductId = sourceId, Role = ModificationUnitRole.Source });

        var named = new Patient
        {
            MedicalRecordNumber = $"MRN-HIST-{key}",
            LastName = " Poe ",
            FirstName = " Ann ",
            DateOfBirth = new DateOnly(1988, 9, 9),
            Sex = Sex.Unknown,
            Status = PatientStatus.Active
        };
        var blank = new Patient
        {
            MedicalRecordNumber = $"MRN-HIST-BL-{key}",
            LastName = "   ",
            FirstName = " ",
            DateOfBirth = new DateOnly(1989, 10, 10),
            Sex = Sex.Unknown,
            Status = PatientStatus.Active
        };
        var other = new Patient
        {
            MedicalRecordNumber = $"MRN-HIST-OT-{key}",
            LastName = "Lee",
            FirstName = "Sam",
            DateOfBirth = new DateOnly(1990, 1, 1),
            Sex = Sex.Unknown,
            Status = PatientStatus.Active
        };
        arrange.Patients.AddRange(named, blank, other);
        await arrange.SaveChangesAsync();
        var encounter = new Encounter
        {
            PatientId = named.Id,
            VisitNumber = $"VIS-HIST-{key}",
            EncounterType = EncounterType.Inpatient,
            Status = EncounterStatus.Active,
            AdmitUtc = _factory.Clock.UtcNow
        };
        var location = new OrderingLocation { Code = $"LOC-HIST-{key}", Name = "Ward", IsActive = true };
        arrange.Encounters.Add(encounter);
        arrange.OrderingLocations.Add(location);
        await arrange.SaveChangesAsync();

        Order MakeOrder(string number, long patientId) => new()
        {
            OrderNumber = number,
            OrderName = "Modify red cells",
            PatientId = patientId,
            EncounterId = encounter.Id,
            OrderingLocationId = location.Id,
            OrderCategory = OrderCategory.Product,
            ProductTypeId = sourceProductId,
            Status = OrderStatus.InProcess,
            OrderedUtc = _factory.Clock.UtcNow
        };
        var namedOrder = MakeOrder($"ORD-HIST-{key}", named.Id);
        var blankOrder = MakeOrder($"ORD-HIST-BL-{key}", blank.Id);
        var otherOrder = MakeOrder($"ORD-HIST-OT-{key}", other.Id);
        var definition = new ActionDefinition
        {
            Code = $"IRRAD-{key}",
            Name = "Irradiate",
            Category = ActionCategory.Modification,
            ModificationType = ModificationType.Irradiate,
            IsActive = true
        };
        arrange.Orders.AddRange(namedOrder, blankOrder, otherOrder);
        arrange.ActionDefinitions.Add(definition);
        await arrange.SaveChangesAsync();
        arrange.OrderActions.AddRange(
            new OrderAction
            {
                OrderId = namedOrder.Id,
                ActionDefinitionId = definition.Id,
                Status = OrderActionStatus.Completed,
                SourceBloodUnitId = sourceId,
                UnitModificationId = namedModificationId
            },
            new OrderAction
            {
                OrderId = blankOrder.Id,
                ActionDefinitionId = definition.Id,
                Status = OrderActionStatus.Completed,
                SourceBloodUnitId = sourceId,
                UnitModificationId = blankName.Id
            },
            new OrderAction
            {
                OrderId = namedOrder.Id,
                ActionDefinitionId = definition.Id,
                Status = OrderActionStatus.Completed,
                SourceBloodUnitId = sourceId,
                UnitModificationId = disagree.Id
            },
            new OrderAction
            {
                OrderId = otherOrder.Id,
                ActionDefinitionId = definition.Id,
                Status = OrderActionStatus.Completed,
                SourceBloodUnitId = sourceId,
                UnitModificationId = disagree.Id
            });
        await arrange.SaveChangesAsync();

        var history = await CreateHistoryService(arrange).GetHistoryAsync(sourceId);
        Assert.Equal($"Poe, Ann ({named.MedicalRecordNumber})", Assert.Single(history, row => row.Id == namedModificationId).PatientLabel);
        Assert.Equal($"patient #{blank.Id} ({blank.MedicalRecordNumber})", Assert.Single(history, row => row.Id == blankName.Id).PatientLabel);
        Assert.Equal("No patient order was recorded.", Assert.Single(history, row => row.Id == unlinked.Id).PatientLabel);
        Assert.Equal("The linked orders do not name one patient.", Assert.Single(history, row => row.Id == disagree.Id).PatientLabel);

        var unread = await CreateHistoryService(arrange, includeOrders: false).GetHistoryAsync(sourceId);
        Assert.All(unread, row => Assert.Equal("The order could not be read.", row.PatientLabel));
    }

    private BloodProductModificationService CreateHistoryService(BloodBankDbContext context, bool includeOrders = true)
    {
        var audit = new AuditWriter(context, _factory.Clock, _factory.CurrentUser);
        return new BloodProductModificationService(
            new InventoryRepository(context),
            new EfRepository<ModificationRule>(context),
            new EfRepository<ProductType>(context),
            new EfRepository<ExpirationModificationCode>(context),
            new EfRepository<UnitModification>(context),
            new EfRepository<UnitModificationUnit>(context),
            context,
            _factory.Clock,
            _factory.CurrentUser,
            audit,
            orderActions: includeOrders ? new EfRepository<OrderAction>(context) : null,
            orders: includeOrders ? new EfRepository<Order>(context) : null,
            locations: new EfRepository<InventoryLocation>(context),
            patients: includeOrders ? new EfRepository<Patient>(context) : null);
    }

    [Fact]
    public async Task ApplySingle_CollectionRelative_DatesFromCollection()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("COLREL");
        var ruleId = await CreateRuleAsync(
            sourceProductId, targetProductId, ModificationType.Leukoreduction, "10D", ExpirationRelativeTo.CollectionDateTime);
        var collected = _factory.Clock.UtcNow.AddDays(-2);
        var sourceId = await CreateUnitAsync(
            "U-COLREL-SRC", sourceProductId, expiresUtc: _factory.Clock.UtcNow.AddDays(40), collectedUtc: collected);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "Collection dating"));

        Assert.True(result.Succeeded);
        Assert.Equal(collected.AddDays(10), result.ResultUnits!.Single().ExpiresUtc);
    }

    [Fact]
    public async Task ApplySingle_CollectionRelativeMissingCollection_IsBlocked()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("COLMISS");
        var ruleId = await CreateRuleAsync(
            sourceProductId, targetProductId, ModificationType.Leukoreduction, "42D", ExpirationRelativeTo.CollectionDateTime);
        var sourceId = await CreateUnitAsync("U-COLMISS-SRC", sourceProductId);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var result = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "Missing collection"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, r => r.Code == "MOD-COLLECTION-REQUIRED");
    }

    [Fact]
    public async Task GetEligibleModifications_CollectionRelativeWithoutCollection_IsUnavailable()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("ELIGCOL");
        await CreateRuleAsync(
            sourceProductId, targetProductId, ModificationType.Leukoreduction, "42D", ExpirationRelativeTo.CollectionDateTime);
        var unitId = await CreateUnitAsync("U-ELIGCOL-1", sourceProductId);

        await using var context = _factory.Create();
        var service = CreateService(context);

        var eligible = await service.GetEligibleModificationsAsync(unitId);

        var only = Assert.Single(eligible);
        Assert.False(only.IsAvailable);
        Assert.True(only.RequiresCollectionDate);
        Assert.Null(only.PreviewExpiresUtc);
    }

    [Fact]
    public async Task Divide_CopiesSourceAntigenTypingOntoEachChild()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVATTR");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide, "5D");
        var sourceId = await CreateUnitAsync("U-DIVATTR", sourceProductId, volume: 200m);
        await AddAttributeAsync(sourceId, definitionId: 9101, AntigenResult.Negative);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.DivideAsync(
            sourceId,
            new PerformDivideRequest(ruleId, [new DivideChildSpec("A", 100m), new DivideChildSpec("B", 100m)], "Split typed unit"));

        Assert.True(result.Succeeded);
        await using var verify = _factory.Create();
        foreach (var child in result.ResultUnits!)
        {
            var copied = Assert.Single(await verify.UnitBloodAttributes.Where(a => a.BloodProductId == child.Id).ToListAsync());
            Assert.Equal(9101, copied.BloodAttributeDefinitionId);
            Assert.Equal(AntigenResult.Negative, copied.Result);
        }
    }

    [Fact]
    public async Task Pool_DiscordantAntigen_IsHardStoppedAndSourcesStayAvailable()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLATTR");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var positiveId = await CreateUnitAsync("U-POOLATTR-P", sourceProductId, volume: 200m);
        var negativeId = await CreateUnitAsync("U-POOLATTR-N", sourceProductId, volume: 200m);
        await AddAttributeAsync(positiveId, definitionId: 9102, AntigenResult.Positive);
        await AddAttributeAsync(negativeId, definitionId: 9102, AntigenResult.Negative);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([positiveId, negativeId], ruleId, "Pool typed platelets"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, stop => stop.Code == UnitModificationAttributeRule.DiscordantCode);

        await using var verify = _factory.Create();
        Assert.Equal(UnitStatus.Available, (await verify.BloodUnits.FindAsync(positiveId))!.Status);
        Assert.Equal(UnitStatus.Available, (await verify.BloodUnits.FindAsync(negativeId))!.Status);
    }

    [Fact]
    public async Task Pool_PositiveAndUntyped_CopiesPositive_AndDoesNotClaimAPartialNegative()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLINH");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var typedId = await CreateUnitAsync("U-POOLINH-T", sourceProductId, volume: 200m);
        var untypedId = await CreateUnitAsync("U-POOLINH-U", sourceProductId, volume: 200m);
        await AddAttributeAsync(typedId, definitionId: 9103, AntigenResult.Positive);
        await AddAttributeAsync(typedId, definitionId: 9104, AntigenResult.Negative);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([typedId, untypedId], ruleId, "Pool mixed typing"));

        Assert.True(result.Succeeded);
        await using var verify = _factory.Create();
        var copied = await verify.UnitBloodAttributes
            .Where(a => a.BloodProductId == result.ResultUnits!.Single().Id)
            .ToListAsync();
        var only = Assert.Single(copied);
        Assert.Equal(9103, only.BloodAttributeDefinitionId);
        Assert.Equal(AntigenResult.Positive, only.Result);
    }

    private async Task AddAttributeAsync(long unitId, long definitionId, AntigenResult result)
    {
        await using var context = _factory.Create();
        context.UnitBloodAttributes.Add(new UnitBloodAttribute
        {
            BloodProductId = unitId,
            BloodAttributeDefinitionId = definitionId,
            AttributeKind = BloodAttributeKind.Antigen,
            Result = result,
            TypingSource = UnitAttributeTypingSource.InHouse
        });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task Divide_CopiesAutologousReservationOntoEachChild()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("DIVAUTO");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Divide, "5D");
        var sourceId = await CreateUnitAsync(
            "U-DIVAUTO", sourceProductId, volume: 200m,
            donationRestriction: DonationRestriction.Autologous, reservedPatientId: 8801);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.DivideAsync(
            sourceId,
            new PerformDivideRequest(ruleId, [new DivideChildSpec("A", 100m), new DivideChildSpec("B", 100m)], "Split autologous"));

        Assert.True(result.Succeeded);
        Assert.All(result.ResultUnits!, child =>
        {
            Assert.Equal(DonationRestriction.Autologous, child.DonationRestriction);
            Assert.Equal(8801, child.ReservedPatientId);
        });
    }

    [Fact]
    public async Task Pool_AutologousWithAllogeneic_IsHardStoppedAndSourcesStayAvailable()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLREST");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var autologousId = await CreateUnitAsync(
            "U-POOLREST-A", sourceProductId, volume: 200m,
            donationRestriction: DonationRestriction.Autologous, reservedPatientId: 8802);
        var allogeneicId = await CreateUnitAsync("U-POOLREST-G", sourceProductId, volume: 200m);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([autologousId, allogeneicId], ruleId, "Pool mixed restriction"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, stop => stop.Code == UnitModificationRestrictionRule.DiscordantCode);

        await using var verify = _factory.Create();
        Assert.Equal(UnitStatus.Available, (await verify.BloodUnits.FindAsync(autologousId))!.Status);
        Assert.Equal(UnitStatus.Available, (await verify.BloodUnits.FindAsync(allogeneicId))!.Status);
    }

    [Fact]
    public async Task Pool_SameDirectedPatient_CopiesReservation()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("POOLDIR");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Pool, "24H");
        var firstId = await CreateUnitAsync(
            "U-POOLDIR-1", sourceProductId, volume: 200m,
            donationRestriction: DonationRestriction.Directed, reservedPatientId: 8803);
        var secondId = await CreateUnitAsync(
            "U-POOLDIR-2", sourceProductId, volume: 200m,
            donationRestriction: DonationRestriction.Directed, reservedPatientId: 8803);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.PoolAsync(new PerformPoolRequest([firstId, secondId], ruleId, "Pool directed"));

        Assert.True(result.Succeeded);
        var pooled = Assert.Single(result.ResultUnits!);
        Assert.Equal(DonationRestriction.Directed, pooled.DonationRestriction);
        Assert.Equal(8803, pooled.ReservedPatientId);
    }

    [Fact]
    public async Task Aliquot_KeepsParentAvailable_ReducesVolume_AndCopiesTyping()
    {
        var (sourceProductId, _) = await EnsureProductTypesAsync("ALIQISBT", "E0336", "E0336");
        var ruleId = await CreateRuleAsync(sourceProductId, sourceProductId, ModificationType.Aliquot, "5D");
        var sourceId = await CreateIsbtUnitAsync("W123425555555", "E0336V00", sourceProductId, 300m);
        await AddAttributeAsync(sourceId, definitionId: 9201, AntigenResult.Negative);
        await using (var setup = _factory.Create())
        {
            var parent = (await setup.BloodUnits.FindAsync(sourceId))!;
            parent.DonationRestriction = DonationRestriction.Autologous;
            parent.ReservedPatientId = 8810;
            await setup.SaveChangesAsync();
        }

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.AliquotAsync(sourceId, new PerformAliquotRequest(ruleId, 50m, "Pediatric aliquot"));

        Assert.True(result.Succeeded, result.Error);
        var child = Assert.Single(result.ResultUnits!);
        Assert.Equal(50m, child.Volume);
        Assert.Equal("E0336V0A", child.ProductCodeData);
        Assert.Equal(UnitStatus.Quarantine, child.Status);
        Assert.Equal(DonationRestriction.Autologous, child.DonationRestriction);
        Assert.Equal(8810, child.ReservedPatientId);

        await using var verify = _factory.Create();
        var parentAfter = (await verify.BloodUnits.FindAsync(sourceId))!;
        Assert.Equal(UnitStatus.Available, parentAfter.Status);
        Assert.Equal(250m, parentAfter.Volume);
        Assert.Equal("E0336V00", parentAfter.ProductCodeData);
        var copied = Assert.Single(await verify.UnitBloodAttributes.Where(a => a.BloodProductId == child.Id).ToListAsync());
        Assert.Equal(9201, copied.BloodAttributeDefinitionId);
        Assert.Equal(AntigenResult.Negative, copied.Result);
    }

    [Fact]
    public async Task Aliquot_VolumeNotLessThanParent_IsHardStopped()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("ALIQVOL");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Aliquot, "5D");
        var sourceId = await CreateUnitAsync("U-ALIQVOL", sourceProductId, volume: 100m);

        await using var context = _factory.Create();
        var service = CreateService(context);
        var result = await service.AliquotAsync(sourceId, new PerformAliquotRequest(ruleId, 100m, "Take the whole unit"));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Evaluation!.HardStops, stop => stop.Code == UnitModificationEligibilityRule.AliquotParentVolumeCode);

        await using var verify = _factory.Create();
        var parent = (await verify.BloodUnits.FindAsync(sourceId))!;
        Assert.Equal(UnitStatus.Available, parent.Status);
        Assert.Equal(100m, parent.Volume);
    }

    [Fact]
    public async Task ReleaseModificationResult_RequiresAMatchingUnitNumberScan()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("LABEL");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var sourceId = await CreateUnitAsync("U-LABEL-SRC", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var modified = await CreateService(context).ApplySingleAsync(
            sourceId, new PerformSingleModificationRequest(ruleId, null, "Label check"));
        var resultUnit = Assert.Single(modified.ResultUnits!);
        var inventory = ReleaseService(context);

        var blank = await inventory.ReleaseFromQuarantineAsync(resultUnit.Id, "tech2", null);
        Assert.False(blank.Succeeded);
        Assert.Contains(blank.Evaluation!.HardStops, stop => stop.Code == ModificationLabelVerificationRule.Code);

        var wrong = await inventory.ReleaseFromQuarantineAsync(resultUnit.Id, "tech2", "NOT-THIS-UNIT");
        Assert.False(wrong.Succeeded);
        Assert.Contains(wrong.Evaluation!.HardStops, stop => stop.Code == ModificationLabelVerificationRule.Code);
        Assert.Equal(UnitStatus.Quarantine, (await context.BloodUnits.FindAsync(resultUnit.Id))!.Status);

        var matched = await inventory.ReleaseFromQuarantineAsync(resultUnit.Id, "tech2", resultUnit.UnitNumber);
        Assert.True(matched.Succeeded, matched.Error);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(resultUnit.Id))!.Status);
    }

    [Fact]
    public async Task ApplySingle_RecordsOptionalSupplyLot_OnHistory()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("SUPPLY");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var sourceId = await CreateUnitAsync("U-SUPPLY", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var result = await CreateService(context).ApplySingleAsync(
            sourceId,
            new PerformSingleModificationRequest(ruleId, null, "Irradiate", SupplyDescription: "Irradiation indicator", SupplyLot: "LOT-17"));
        Assert.True(result.Succeeded, result.Error);
        var history = await CreateService(context).GetHistoryAsync(sourceId);
        var row = Assert.Single(history);
        Assert.Equal("Irradiation indicator", row.SupplyDescription);
        Assert.Equal("LOT-17", row.SupplyLot);
    }

    [Fact]
    public async Task Reason_IsRequiredByDefault_AndOptionalWhenTheFacilityTurnsItOff()
    {
        // TEST-BB-1423 (end-user testing loop 2 tick 54)
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("REASON");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var defaultId = await CreateUnitAsync("U-REASON-1", sourceProductId, volume: 300m);
        var optionalId = await CreateUnitAsync("U-REASON-2", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var policy = new FacilityPolicyService(new EfRepository<SystemSetting>(context));
        var refused = await CreateService(context, policy: policy).ApplySingleAsync(defaultId, new PerformSingleModificationRequest(ruleId, null, " "));
        Assert.False(refused.Succeeded);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(defaultId))!.Status);

        context.SystemSettings.Add(new SystemSetting { Key = FacilityPolicyKeys.RequireModificationReason, Value = "false" });
        await context.SaveChangesAsync();
        var done = await CreateService(context, policy: policy).ApplySingleAsync(optionalId, new PerformSingleModificationRequest(ruleId, null, ""));
        Assert.True(done.Succeeded, done.Error);
        var row = Assert.Single(await CreateService(context).GetHistoryAsync(optionalId));
        Assert.Equal(ModificationReasonRule.NotEnteredText, row.Reason);
    }

    [Fact]
    public async Task ApplySingle_RequiredSupplyLot_BlocksWhenMissing()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("SUPREQ");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var sourceId = await CreateUnitAsync("U-SUPREQ", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireModificationSupplyLot,
            Value = "true"
        });
        await context.SaveChangesAsync();
        var service = CreateService(context, policy: new FacilityPolicyService(new EfRepository<SystemSetting>(context)));
        var blocked = await service.ApplySingleAsync(sourceId, new PerformSingleModificationRequest(ruleId, null, "Irradiate"));
        Assert.False(blocked.Succeeded);
        Assert.Contains(blocked.Evaluation!.HardStops, stop => stop.Code == ModificationSupplyLotRule.Code);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(sourceId))!.Status);
    }

    [Fact]
    public async Task Irradiation_RecordsTheIrradiatorAndIndicator_AndRefusesWhatThePolicyRequires()
    {
        // TEST-BB-564
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("IRRDEV");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var recordedId = await CreateUnitAsync("U-IRRDEV-1", sourceProductId, volume: 300m);
        var failedId = await CreateUnitAsync("U-IRRDEV-2", sourceProductId, volume: 300m);
        var policyId = await CreateUnitAsync("U-IRRDEV-3", sourceProductId, volume: 300m);
        var policySecondId = await CreateUnitAsync("U-IRRDEV-4", sourceProductId, volume: 300m);

        await using var context = _factory.Create();
        var recorded = await CreateService(context).ApplySingleAsync(recordedId,
            new PerformSingleModificationRequest(ruleId, null, "Irradiate", DeviceId: " IRR-1 ", IndicatorConfirmed: true));
        Assert.True(recorded.Succeeded, recorded.Error);
        var row = Assert.Single(await CreateService(context).GetHistoryAsync(recordedId));
        Assert.Equal("IRR-1", row.DeviceId);
        Assert.True(row.IndicatorConfirmed);
        Assert.Contains(await context.AuditEvents.Where(a => a.EntityType == nameof(UnitModification)).Select(a => a.NewValueJson).ToListAsync(),
            json => json != null && json.Contains("IRR-1"));

        var failed = await CreateService(context).ApplySingleAsync(failedId,
            new PerformSingleModificationRequest(ruleId, null, "Irradiate", DeviceId: "IRR-1", IndicatorConfirmed: false));
        Assert.False(failed.Succeeded);
        Assert.Contains(failed.Evaluation!.HardStops, stop => stop.Code == ModificationDeviceRule.Code);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(failedId))!.Status);

        context.SystemSettings.Add(new SystemSetting { Key = FacilityPolicyKeys.RequireIrradiationRecord, Value = "true" });
        await context.SaveChangesAsync();
        var service = CreateService(context, policy: new FacilityPolicyService(new EfRepository<SystemSetting>(context)));
        var missing = await service.ApplyBatchAsync(new PerformBatchModificationRequest(ruleId, new[] { policyId, policySecondId }, "Irradiate", SupplyLot: "LOT-1"));
        Assert.False(missing.Succeeded);
        Assert.Contains(missing.Evaluation!.HardStops, stop => stop.Message.Contains("irradiator"));
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(policyId))!.Status);
        var batch = await service.ApplyBatchAsync(new PerformBatchModificationRequest(ruleId, new[] { policyId, policySecondId }, "Irradiate", SupplyLot: "LOT-1", DeviceId: "IRR-2", IndicatorConfirmed: true));
        Assert.True(batch.Succeeded, batch.Error);
    }

    [Fact]
    public async Task ApplyBatch_IneligibleUnit_ModifiesNone()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("BATCH");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var eligibleId = await CreateUnitAsync("U-BATCH-OK", sourceProductId, volume: 300m);
        var ineligibleId = await CreateUnitAsync("U-BATCH-NO", sourceProductId, status: UnitStatus.Issued, volume: 300m);

        await using var context = _factory.Create();
        var result = await CreateService(context).ApplyBatchAsync(
            new PerformBatchModificationRequest(ruleId, new[] { eligibleId, ineligibleId }, "Batch irradiate"));
        Assert.False(result.Succeeded);
        Assert.Equal(UnitStatus.Available, (await context.BloodUnits.FindAsync(eligibleId))!.Status);
        Assert.Equal(UnitStatus.Issued, (await context.BloodUnits.FindAsync(ineligibleId))!.Status);
        Assert.Empty(await context.UnitModificationUnits
            .Where(link => link.BloodProductId == eligibleId || link.BloodProductId == ineligibleId)
            .ToListAsync());
    }

    [Fact]
    public async Task ApplyBatch_AllEligible_ModifiesEach()
    {
        var (sourceProductId, targetProductId) = await EnsureProductTypesAsync("BATCHOK");
        var ruleId = await CreateRuleAsync(sourceProductId, targetProductId, ModificationType.Irradiate, "24H");
        var firstId = await CreateUnitAsync("U-BATCH-1", sourceProductId, volume: 300m);
        var secondId = await CreateUnitAsync("U-BATCH-2", sourceProductId, volume: 280m);

        await using var context = _factory.Create();
        var result = await CreateService(context).ApplyBatchAsync(
            new PerformBatchModificationRequest(ruleId, new[] { firstId, secondId }, "Batch irradiate"));
        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(UnitStatus.Modified, (await context.BloodUnits.FindAsync(firstId))!.Status);
        Assert.Equal(UnitStatus.Modified, (await context.BloodUnits.FindAsync(secondId))!.Status);
        Assert.Equal(2, await context.UnitModificationUnits.CountAsync(
            link => (link.BloodProductId == firstId || link.BloodProductId == secondId)
                    && link.Role == ModificationUnitRole.Source));
    }

    private InventoryService ReleaseService(BloodBankDbContext context)
    {
        var lookups = new IsbtLookupCatalog(
            new EfRepository<IsbtAboRhdCode>(context),
            new EfRepository<IsbtProductCode>(context));
        return new InventoryService(
            new InventoryRepository(context),
            new EfRepository<UnitBloodAttribute>(context),
            new EfRepository<BloodAttributeDefinition>(context),
            lookups,
            context,
            _factory.Clock,
            _factory.CurrentUser,
            new AuditWriter(context, _factory.Clock, _factory.CurrentUser),
            modificationUnits: new EfRepository<UnitModificationUnit>(context));
    }
}
