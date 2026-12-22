using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.Rules.Config;

namespace BloodBankLIS.Application.Admin;

/// <summary>
/// Admin management of product definitions (extends <see cref="ProductType"/>) plus the
/// product-attribute catalog and per-product attribute assignments. Validation gates
/// activation; every change is audited and snapshotted.
/// </summary>
public sealed class ProductAdminService : ConfigAdminServiceBase
{
    private const string EntityType = nameof(ProductType);

    private readonly IRepository<ProductType> _products;
    private readonly IRepository<ProductAttribute> _attributes;
    private readonly IRepository<ProductAttributeAssignment> _assignments;
    private readonly IRepository<TestDefinition>? _tests;
    private readonly IPermissionEvaluator? _permissionEvaluator;
    private readonly IRepository<ProductAboCompatibility>? _aboCompatibilities;
    private readonly IRepository<ProductRhCompatibility>? _rhCompatibilities;

    private readonly IRepository<ModificationRule>? _modificationRules;
    private readonly IRepository<BloodUnit>? _units;
    private readonly IRepository<MinimumStockLevel>? _minimumStock;

    public ProductAdminService(
        IRepository<ProductType> products,
        IRepository<ProductAttribute> attributes,
        IRepository<ProductAttributeAssignment> assignments,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser,
        IAuditWriter audit,
        IConfigurationHistoryWriter history,
        IRepository<TestDefinition>? tests = null,
        IPermissionEvaluator? permissionEvaluator = null,
        IRepository<ProductAboCompatibility>? aboCompatibilities = null,
        IRepository<ProductRhCompatibility>? rhCompatibilities = null,
        IRepository<ModificationRule>? modificationRules = null,
        IRepository<BloodUnit>? units = null,
        IRepository<MinimumStockLevel>? minimumStock = null)
        : base(unitOfWork, clock, currentUser, audit, history)
    {
        _modificationRules = modificationRules;
        _units = units;
        _minimumStock = minimumStock;
        _products = products;
        _attributes = attributes;
        _assignments = assignments;
        _tests = tests;
        _permissionEvaluator = permissionEvaluator;
        _aboCompatibilities = aboCompatibilities;
        _rhCompatibilities = rhCompatibilities;
    }

    public async Task<IReadOnlyList<ProductAttributeDto>> ListAttributesAsync(CancellationToken ct = default)
    {
        var items = await _attributes.ListAsync(ct);
        return items.OrderBy(a => a.Code).Select(a => new ProductAttributeDto(a.Id, a.Code, a.Name, a.Description, a.IsActive)).ToList();
    }

    /// <summary>
    /// Adds a product attribute to the catalog. Loop 3 tick 185: the catalog could only be listed, so a facility was held to
    /// the five seeded attributes. Code is upper-cased and must be unique; the change is audited like a product create.
    /// </summary>
    public async Task<EvaluationResult<ProductAttributeDto>> CreateAttributeAsync(CreateProductAttributeRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        if (_permissionEvaluator is not null)
        {
            var allowed = await _permissionEvaluator.HasPermissionAsync(CurrentUser.UserName, PermissionCodes.AdminProductsManage, ct);
            var auth = ProductCatalogAuthorizationRule.EvaluateCreate(allowed);
            if (auth.Severity == RuleSeverity.HardStop)
            {
                return EvaluationResult<ProductAttributeDto>.Blocked(new RuleEvaluation([auth]));
            }
        }

        var code = (req.Code ?? string.Empty).Trim().ToUpperInvariant();
        var name = (req.Name ?? string.Empty).Trim();
        var existing = await _attributes.ListAsync(ct);
        var problem = ProductAttributeRule.Validate(code, name, existing.Select(a => a.Code));
        if (problem is not null)
        {
            return EvaluationResult<ProductAttributeDto>.Blocked(new RuleEvaluation([problem]));
        }

        var entity = new ProductAttribute
        {
            Code = code,
            Name = name,
            Description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim(),
            IsActive = true
        };
        await _attributes.AddAsync(entity, ct);
        await UnitOfWork.SaveChangesAsync(ct);

        var dto = new ProductAttributeDto(entity.Id, entity.Code, entity.Name, entity.Description, entity.IsActive);
        RecordChange(nameof(ProductAttribute), entity.Id, 1, ConfigChangeAction.Create, AuditEventType.Configure,
            oldValue: null, newValue: dto, reason: req.ChangeReason);
        await UnitOfWork.SaveChangesAsync(ct);
        return EvaluationResult<ProductAttributeDto>.Ok(dto);
    }

    public async Task<IReadOnlyList<ProductDefinitionDto>> ListAsync(bool includeInactive, CancellationToken ct = default)
    {
        var products = includeInactive ? await _products.ListAsync(ct) : await _products.ListAsync(p => p.IsActive, ct);
        var attrs = await _attributes.ListAsync(ct);
        var assigns = await _assignments.ListAsync(a => a.IsActive, ct);
        var tests = await LoadRetypeTestsAsync(ct);
        var abo = await LoadAboAsync(ct);
        var rh = await LoadRhAsync(ct);
        return products.OrderBy(p => p.ProductCode).Select(p => Map(p, assigns, attrs, tests, abo, rh)).ToList();
    }

    public async Task<ProductDefinitionDto?> GetAsync(long id, CancellationToken ct = default)
    {
        var p = await _products.GetByIdAsync(id, ct);
        if (p is null)
        {
            return null;
        }

        var attrs = await _attributes.ListAsync(ct);
        var assigns = await _assignments.ListAsync(a => a.ProductTypeId == id && a.IsActive, ct);
        var tests = await LoadRetypeTestsAsync(ct);
        var abo = await LoadAboAsync(ct);
        var rh = await LoadRhAsync(ct);
        return Map(p, assigns, attrs, tests, abo, rh);
    }

    public async Task<EvaluationResult<ProductDefinitionDto>> CreateAsync(SaveProductDefinitionRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var denied = await RejectUnauthorizedEvalAsync(
            PermissionCodes.AdminProductsManage, ProductCatalogAuthorizationRule.EvaluateCreate, ct);
        if (denied is not null)
        {
            return denied;
        }

        var gridError = ValidateRequestedGrid(req);
        if (gridError is not null)
        {
            return EvaluationResult<ProductDefinitionDto>.Blocked(new RuleEvaluation([gridError]));
        }

        var entity = new ProductType { IsActive = false, Version = 1 };
        Apply(entity, req);

        var duplicate = await HasActiveDuplicateAsync(entity.ProductCode, 0, ct);
        var evaluation = ProductDefinitionValidator.Validate(entity, duplicate);
        if (evaluation.IsHardStopped)
        {
            return EvaluationResult<ProductDefinitionDto>.Blocked(evaluation);
        }

        await _products.AddAsync(entity, ct);
        await UnitOfWork.SaveChangesAsync(ct);

        await ApplyAttributesAsync(entity.Id, req.Attributes, ct);
        await ApplyGridsAsync(entity.Id, req, ct);
        await UnitOfWork.SaveChangesAsync(ct);

        var dto = await GetAsync(entity.Id, ct);
        RecordChange(EntityType, entity.Id, entity.Version, ConfigChangeAction.Create, AuditEventType.Configure,
            oldValue: null, newValue: dto, reason: req.ChangeReason);
        await UnitOfWork.SaveChangesAsync(ct);

        return EvaluationResult<ProductDefinitionDto>.Ok(dto!, evaluation);
    }

    public async Task<EvaluationResult<ProductDefinitionDto>> UpdateAsync(long id, SaveProductDefinitionRequest req, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(req);

        var denied = await RejectUnauthorizedEvalAsync(
            PermissionCodes.AdminProductsManage, ProductCatalogAuthorizationRule.EvaluateUpdate, ct);
        if (denied is not null)
        {
            return denied;
        }

        var entity = await _products.GetByIdAsync(id, ct);
        if (entity is null)
        {
            return EvaluationResult<ProductDefinitionDto>.Fail("Product not found.");
        }

        var gridError = ValidateRequestedGrid(req);
        if (gridError is not null)
        {
            return EvaluationResult<ProductDefinitionDto>.Blocked(new RuleEvaluation([gridError]));
        }

        if (entity.IsActive && string.IsNullOrWhiteSpace(req.ChangeReason))
        {
            return EvaluationResult<ProductDefinitionDto>.Fail("A change reason is required to edit an active product.");
        }

        var before = await GetAsync(id, ct);
        Apply(entity, req);
        if (entity.IsActive)
        {
            entity.Version += 1;
        }

        var duplicate = await HasActiveDuplicateAsync(entity.ProductCode, entity.Id, ct);
        var evaluation = ProductDefinitionValidator.Validate(entity, duplicate);
        if (evaluation.IsHardStopped)
        {
            return EvaluationResult<ProductDefinitionDto>.Blocked(evaluation);
        }

        _products.Update(entity);
        await ApplyAttributesAsync(entity.Id, req.Attributes, ct);
        await ApplyGridsAsync(entity.Id, req, ct);
        await UnitOfWork.SaveChangesAsync(ct);

        var after = await GetAsync(id, ct);
        RecordChange(EntityType, entity.Id, entity.Version, ConfigChangeAction.Update, AuditEventType.Configure,
            oldValue: before, newValue: after, reason: req.ChangeReason);
        await UnitOfWork.SaveChangesAsync(ct);

        return EvaluationResult<ProductDefinitionDto>.Ok(after!, evaluation);
    }

    public async Task<EvaluationResult<ProductDefinitionDto>> ActivateAsync(long id, string? reason, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedEvalAsync(
            PermissionCodes.AdminConfigActivate, ProductCatalogAuthorizationRule.EvaluateActivate, ct);
        if (denied is not null)
        {
            return denied;
        }

        var entity = await _products.GetByIdAsync(id, ct);
        if (entity is null)
        {
            return EvaluationResult<ProductDefinitionDto>.Fail("Product not found.");
        }

        var duplicate = await HasActiveDuplicateAsync(entity.ProductCode, entity.Id, ct);
        var evaluation = ProductDefinitionValidator.Validate(entity, duplicate);
        if (evaluation.IsHardStopped)
        {
            return EvaluationResult<ProductDefinitionDto>.Blocked(evaluation);
        }

        entity.IsActive = true;
        _products.Update(entity);

        var dto = await GetAsync(id, ct);
        RecordChange(EntityType, entity.Id, entity.Version, ConfigChangeAction.Activate, AuditEventType.Activate,
            oldValue: null, newValue: dto, reason: reason);
        await UnitOfWork.SaveChangesAsync(ct);

        return EvaluationResult<ProductDefinitionDto>.Ok(dto!, evaluation);
    }

    public async Task<OperationResult<ProductDefinitionDto>> DeactivateAsync(long id, string? reason, CancellationToken ct = default)
    {
        var denied = await RejectUnauthorizedAsync(
            PermissionCodes.AdminConfigActivate, ProductCatalogAuthorizationRule.EvaluateDeactivate, ct);
        if (denied is not null)
        {
            return denied;
        }

        var entity = await _products.GetByIdAsync(id, ct);
        if (entity is null)
        {
            return OperationResult<ProductDefinitionDto>.Fail("Product not found.");
        }

        entity.IsActive = false;
        _products.Update(entity);

        var dto = await GetAsync(id, ct);
        RecordChange(EntityType, entity.Id, entity.Version, ConfigChangeAction.Deactivate, AuditEventType.Deactivate,
            oldValue: null, newValue: dto, reason: reason);
        await UnitOfWork.SaveChangesAsync(ct);

        // Loop 2 tick 23: name what still uses the retired product (modification rules, stock, minimum levels).
        return OperationResult<ProductDefinitionDto>.Ok(dto!, await RetirementWarningsAsync(entity, ct));
    }

    private async Task<IReadOnlyList<RuleResult>> RetirementWarningsAsync(ProductType product, CancellationToken ct)
    {
        var rules = _modificationRules is null
            ? []
            : await _modificationRules.ListAsync(r => r.IsActive && (r.SourceProductTypeId == product.Id || r.TargetProductTypeId == product.Id), ct);
        var inInventory = ProductRetirementImpactRule.InInventory.ToList();
        var units = _units is null ? 0 : (await _units.ListAsync(u => u.ProductTypeId == product.Id && inInventory.Contains(u.Status), ct)).Count;
        var minimums = _minimumStock is null ? 0 : (await _minimumStock.ListAsync(m => m.ProductTypeId == product.Id, ct)).Count;
        return ProductRetirementImpactRule.Warnings(
            product.ProductCode,
            rules.Where(r => r.SourceProductTypeId == product.Id).Select(r => r.ModificationCode).ToList(),
            rules.Where(r => r.TargetProductTypeId == product.Id && r.SourceProductTypeId != product.Id).Select(r => r.ModificationCode).ToList(),
            units,
            minimums);
    }

    private async Task ApplyAttributesAsync(long productId, IReadOnlyList<ProductAttributeSelection>? selections, CancellationToken ct)
    {
        selections ??= Array.Empty<ProductAttributeSelection>();
        var existing = await _assignments.ListAsync(a => a.ProductTypeId == productId, ct);
        var byAttr = existing.ToDictionary(a => a.ProductAttributeId);
        var requested = selections.ToDictionary(s => s.AttributeId);

        // Upsert requested assignments.
        foreach (var sel in selections)
        {
            if (byAttr.TryGetValue(sel.AttributeId, out var current))
            {
                current.IsActive = true;
                current.IsRequired = sel.IsRequired;
                _assignments.Update(current);
            }
            else
            {
                await _assignments.AddAsync(new ProductAttributeAssignment
                {
                    ProductTypeId = productId,
                    ProductAttributeId = sel.AttributeId,
                    IsRequired = sel.IsRequired,
                    IsActive = true
                }, ct);
            }
        }

        // Soft-remove assignments no longer requested (unique index forbids hard re-add).
        foreach (var current in existing.Where(a => a.IsActive && !requested.ContainsKey(a.ProductAttributeId)))
        {
            current.IsActive = false;
            _assignments.Update(current);
        }
    }

    private async Task<bool> HasActiveDuplicateAsync(string code, long selfId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        var normalized = code.Trim();
        return await _products.AnyAsync(p => p.IsActive && p.Id != selfId && p.ProductCode == normalized, ct);
    }

    private static void Apply(ProductType e, SaveProductDefinitionRequest req)
    {
        e.ProductCode = (req.ProductCode ?? string.Empty).Trim();
        e.Name = req.Name?.Trim() ?? string.Empty;
        e.ComponentClass = req.ComponentClass;
        e.Category = req.Category?.Trim();
        e.DefaultShelfLifeHours = req.DefaultShelfLifeHours;
        e.RequiresCrossmatch = req.RequiresCrossmatch;
        e.RequiresAboMatch = req.RequiresAboMatch;
        e.RequiresRhMatch = req.RequiresRhMatch;
        e.RequiresRetype = req.RequiresRetype;
        // OCD-094 (decided 2026-11-21): only cryoprecipitate may be pooled across ABO; the setting is ignored otherwise.
        e.AllowMixedAboPool = req.AllowMixedAboPool && req.ComponentClass == ComponentClass.Cryoprecipitate;
        if (req.RequiresRetype)
        {
            e.RhPositiveRetypeTestId = req.RhPositiveRetypeTestId;
            e.RhNegativeRetypeTestId = req.RhNegativeRetypeTestId;
        }
        else
        {
            e.RhPositiveRetypeTestId = null;
            e.RhNegativeRetypeTestId = null;
        }
        e.Isbt128ProductCode = req.Isbt128ProductCode?.Trim();
        e.DefaultChargeCode = req.DefaultChargeCode?.Trim();
        e.StorageRequirements = req.StorageRequirements?.Trim();
        e.IssueRules = req.IssueRules?.Trim();
        e.ReturnRules = req.ReturnRules?.Trim();
        e.ModificationRules = req.ModificationRules?.Trim();
    }

    private async Task<IReadOnlyDictionary<long, TestDefinition>> LoadRetypeTestsAsync(CancellationToken ct)
    {
        if (_tests is null)
        {
            return new Dictionary<long, TestDefinition>();
        }

        var items = await _tests.ListAsync(ct);
        return items.ToDictionary(t => t.Id);
    }

    private static ProductDefinitionDto Map(
        ProductType p,
        IReadOnlyList<ProductAttributeAssignment> assignments,
        IReadOnlyList<ProductAttribute> attributes,
        IReadOnlyDictionary<long, TestDefinition> tests,
        IReadOnlyList<ProductAboCompatibility> aboRows,
        IReadOnlyList<ProductRhCompatibility> rhRows)
    {
        var attrById = attributes.ToDictionary(a => a.Id);
        var assigned = assignments
            .Where(a => a.ProductTypeId == p.Id && a.IsActive && attrById.ContainsKey(a.ProductAttributeId))
            .Select(a =>
            {
                var attr = attrById[a.ProductAttributeId];
                return new ProductAttributeAssignmentDto(attr.Id, attr.Code, attr.Name, a.IsRequired);
            })
            .OrderBy(a => a.Code)
            .ToList();

        tests.TryGetValue(p.RhPositiveRetypeTestId ?? 0, out var pos);
        tests.TryGetValue(p.RhNegativeRetypeTestId ?? 0, out var neg);

        var abo = MapAbo(aboRows.Where(a => a.ProductTypeId == p.Id));
        var rh = MapRh(rhRows.Where(r => r.ProductTypeId == p.Id));

        return new ProductDefinitionDto(
            p.Id, p.ProductCode, p.Name, p.ComponentClass, p.Category, p.DefaultShelfLifeHours,
            p.RequiresCrossmatch, p.RequiresAboMatch, p.RequiresRhMatch, p.RequiresRetype, p.Isbt128ProductCode, p.DefaultChargeCode,
            p.StorageRequirements, p.IssueRules, p.ReturnRules, p.ModificationRules, p.Version, p.IsActive, assigned,
            p.RhPositiveRetypeTestId, pos?.Code, pos?.Name,
            p.RhNegativeRetypeTestId, neg?.Code, neg?.Name,
            abo, rh)
        {
            AllowMixedAboPool = p.AllowMixedAboPool
        };
    }

    private async Task<IReadOnlyList<ProductAboCompatibility>> LoadAboAsync(CancellationToken ct) =>
        _aboCompatibilities is null ? [] : await _aboCompatibilities.ListAsync(ct);

    private async Task<IReadOnlyList<ProductRhCompatibility>> LoadRhAsync(CancellationToken ct) =>
        _rhCompatibilities is null ? [] : await _rhCompatibilities.ListAsync(ct);

    private static RuleResult? ValidateRequestedGrid(SaveProductDefinitionRequest req)
    {
        if (req.AboCompatibilities is null && req.RhCompatibilities is null)
        {
            return null;
        }

        var policy = PolicyFromRequest(req);
        return policy.IsComplete
            ? null
            : RuleResult.HardStop(
                "PRODUCT.ABORH.INCOMPLETE",
                "ABO/Rh compatibility must include every patient and unit pair, including Rh for male, female, and unknown or other.");
    }

    private static ProductAboRhPolicy PolicyFromRequest(SaveProductDefinitionRequest req) =>
        new(
            (req.AboCompatibilities ?? []).Select(c => new ProductAboRhPolicy.AboCell(c.PatientAbo, c.UnitAbo, c.IsAllowed)),
            (req.RhCompatibilities ?? []).Select(c => new ProductAboRhPolicy.RhCell(c.SexGroup, c.PatientRh, c.UnitRh, c.IsAllowed)));

    private async Task ApplyGridsAsync(long productId, SaveProductDefinitionRequest req, CancellationToken ct)
    {
        if (_aboCompatibilities is null || _rhCompatibilities is null)
        {
            return;
        }

        ProductAboRhPolicy policy;
        if (req.AboCompatibilities is null && req.RhCompatibilities is null)
        {
            var hasRows = await _aboCompatibilities.AnyAsync(a => a.ProductTypeId == productId, ct)
                || await _rhCompatibilities.AnyAsync(r => r.ProductTypeId == productId, ct);
            if (hasRows)
            {
                return;
            }

            policy = StandardProductAboRhPolicy.For(req.ComponentClass);
        }
        else
        {
            policy = PolicyFromRequest(req);
        }

        await UpsertAboAsync(productId, policy, ct);
        await UpsertRhAsync(productId, policy, ct);
    }

    private async Task UpsertAboAsync(long productId, ProductAboRhPolicy policy, CancellationToken ct)
    {
        foreach (var cell in policy.AboCells)
        {
            var row = await _aboCompatibilities!.FirstOrDefaultAsync(
                a => a.ProductTypeId == productId && a.PatientAbo == cell.PatientAbo && a.UnitAbo == cell.UnitAbo, ct);
            if (row is null)
            {
                await _aboCompatibilities.AddAsync(new ProductAboCompatibility
                {
                    ProductTypeId = productId,
                    PatientAbo = cell.PatientAbo,
                    UnitAbo = cell.UnitAbo,
                    IsAllowed = cell.IsAllowed
                }, ct);
            }
            else
            {
                row.IsAllowed = cell.IsAllowed;
            }
        }
    }

    private async Task UpsertRhAsync(long productId, ProductAboRhPolicy policy, CancellationToken ct)
    {
        foreach (var cell in policy.RhCells)
        {
            var row = await _rhCompatibilities!.FirstOrDefaultAsync(
                r => r.ProductTypeId == productId
                     && r.SexGroup == cell.SexGroup
                     && r.PatientRh == cell.PatientRh
                     && r.UnitRh == cell.UnitRh, ct);
            if (row is null)
            {
                await _rhCompatibilities.AddAsync(new ProductRhCompatibility
                {
                    ProductTypeId = productId,
                    SexGroup = cell.SexGroup,
                    PatientRh = cell.PatientRh,
                    UnitRh = cell.UnitRh,
                    IsAllowed = cell.IsAllowed
                }, ct);
            }
            else
            {
                row.IsAllowed = cell.IsAllowed;
            }
        }
    }

    private static IReadOnlyList<ProductAboCompatibilityDto> MapAbo(IEnumerable<ProductAboCompatibility> rows) =>
        rows.OrderBy(r => Array.IndexOf(StandardProductAboRhPolicy.AboGroups, r.PatientAbo))
            .ThenBy(r => Array.IndexOf(StandardProductAboRhPolicy.AboGroups, r.UnitAbo))
            .Select(r => new ProductAboCompatibilityDto(r.PatientAbo, r.UnitAbo, r.IsAllowed))
            .ToList();

    private static IReadOnlyList<ProductRhCompatibilityDto> MapRh(IEnumerable<ProductRhCompatibility> rows) =>
        rows.OrderBy(r => r.PatientRh)
            .ThenBy(r => r.UnitRh)
            .ThenBy(r => r.SexGroup)
            .Select(r => new ProductRhCompatibilityDto(r.SexGroup, r.PatientRh, r.UnitRh, r.IsAllowed))
            .ToList();

    private async Task<EvaluationResult<ProductDefinitionDto>?> RejectUnauthorizedEvalAsync(
        string permissionCode,
        Func<bool, RuleResult> evaluate,
        CancellationToken ct)
    {
        if (_permissionEvaluator is null)
        {
            return null;
        }

        var allowed = await _permissionEvaluator.HasPermissionAsync(
            CurrentUser.UserName, permissionCode, ct);
        var auth = evaluate(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? EvaluationResult<ProductDefinitionDto>.Blocked(new RuleEvaluation([auth]))
            : null;
    }

    private async Task<OperationResult<ProductDefinitionDto>?> RejectUnauthorizedAsync(
        string permissionCode,
        Func<bool, RuleResult> evaluate,
        CancellationToken ct)
    {
        if (_permissionEvaluator is null)
        {
            return null;
        }

        var allowed = await _permissionEvaluator.HasPermissionAsync(
            CurrentUser.UserName, permissionCode, ct);
        var auth = evaluate(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? OperationResult<ProductDefinitionDto>.Fail(auth.Message)
            : null;
    }
}
