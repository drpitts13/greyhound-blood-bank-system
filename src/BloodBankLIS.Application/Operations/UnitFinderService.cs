using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Operations;

/// <param name="AntigenNegativeIds">Blood attributes the unit must be negative for.</param>
/// <param name="ProductAttributeIds">Product attributes the unit must have, such as irradiated.</param>
/// <param name="IncludeUntyped">Also list units nobody has typed for a requested antigen.</param>
public sealed record FindUnitsRequest(
    string? Mrn, long? ProductTypeId, AboGroup? Abo, RhType? RhD, IReadOnlyList<long>? AntigenNegativeIds, IReadOnlyList<long>? ProductAttributeIds, bool IncludeUntyped, ComponentClass? Component = null);

public sealed record FoundUnitDto(
    long UnitId, string UnitNumber, string ProductName, string BloodType, DateTime ExpiresUtc, string? Location, IReadOnlyList<string> Reasons, IReadOnlyList<string> Cautions);

/// <param name="Excluded">How many available units were left out, by reason.</param>
public sealed record FindUnitsResult(long? PatientId, string? PatientName, string? PatientType, IReadOnlyList<FoundUnitDto> Units, IReadOnlyList<string> Excluded, bool More);

public sealed record AntigenChoiceDto(long Id, string Name);

public sealed record FindUnitsChoices(IReadOnlyList<AntigenChoiceDto> Antigens, IReadOnlyList<AntigenChoiceDto> ProductAttributes);

/// <summary>
/// Finds available units by antigen typing and product attribute and, for a patient, lists the
/// compatible ones oldest first with the reasons. It allocates nothing: every check runs again when
/// a unit is allocated and issued.
/// </summary>
public sealed class UnitFinderService(
    IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<InventoryLocation> locations, IRepository<UnitBloodAttribute> unitAttributes,
    IRepository<BloodAttributeDefinition> definitions, IRepository<ProductAttribute> attributes, IRepository<ProductAttributeAssignment> assignments,
    IRepository<Patient> patients, IRepository<PatientBloodTypeHistory> types, IRepository<SpecialTransfusionRequirement> requirements,
    IRepository<SpecialRequirementDefinition> requirementDefinitions, CompatibilityService compatibility, IClock clock)
{
    public const int Most = 50;

    /// <summary>Compatibility is checked one unit at a time, so a search stops after this many.</summary>
    public const int MostChecked = 300;

    public async Task<FindUnitsChoices> ChoicesAsync(CancellationToken ct = default) => new(
        (await definitions.ListAsync(d => d.IsActive && !d.IsDraft, ct)).OrderBy(d => d.SortOrder).ThenBy(d => d.Name, StringComparer.Ordinal).Select(d => new AntigenChoiceDto(d.Id, d.Name)).ToList(),
        (await attributes.ListAsync(a => a.IsActive, ct)).OrderBy(a => a.Name).Select(a => new AntigenChoiceDto(a.Id, a.Name)).ToList());

    public async Task<OperationResult<FindUnitsResult>> FindAsync(FindUnitsRequest request, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(request.Mrn) && request.ProductTypeId is null && request.Component is null) return OperationResult<FindUnitsResult>.Fail("Choose a component or a product for the patient.");
        Patient? patient = null;
        PatientBloodTypeHistory? type = null;
        IReadOnlyList<SpecialTransfusionRequirementRule.RequirementRef> needs = [];
        if (!string.IsNullOrWhiteSpace(request.Mrn))
        {
            var mrn = request.Mrn.Trim();
            patient = await patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
            if (patient is null) return OperationResult<FindUnitsResult>.Fail("No patient has that MRN.");
            if (patient.Status == PatientStatus.Merged) return OperationResult<FindUnitsResult>.Fail("That record was merged. Use the patient's current MRN.");
            type = await types.FirstOrDefaultAsync(t => t.PatientId == patient.Id && t.IsCurrent, ct);
            if (type is null) return OperationResult<FindUnitsResult>.Fail("This patient has no current ABO/Rh type, so units cannot be matched. Clear the MRN to search stock only.");
            var byId = (await requirementDefinitions.ListAsync(ct)).ToDictionary(d => d.Id);
            needs = (await requirements.ListAsync(r => r.PatientId == patient.Id && r.IsActive, ct)).Select(r => IssuingService.ToRequirementRef(r, byId)).ToList();
        }

        var now = clock.UtcNow;
        var antigenIds = (request.AntigenNegativeIds ?? []).Distinct().ToList();
        var catalog = (await definitions.ListAsync(ct)).ToDictionary(d => d.Id);
        var productOf = (await products.ListAsync(ct)).ToDictionary(p => p.Id);
        var attributeOf = (await attributes.ListAsync(a => a.IsActive, ct)).ToDictionary(a => a.Id);
        var attributesByProduct = (await assignments.ListAsync(a => a.IsActive, ct)).Where(a => attributeOf.ContainsKey(a.ProductAttributeId)).ToLookup(a => a.ProductTypeId, a => a.ProductAttributeId);
        var wanted = (request.ProductAttributeIds ?? []).Distinct().ToList();
        var productIds = productOf.Keys.Where(id => (request.ProductTypeId is null || id == request.ProductTypeId) && (request.Component is null || productOf[id].ComponentClass == request.Component) && wanted.All(w => attributesByProduct[id].Contains(w))).ToList();

        IQueryable<BloodUnit> Shape(IQueryable<BloodUnit> q)
        {
            q = q.Where(u => u.Status == UnitStatus.Available && u.ExpiresUtc > now && productIds.Contains(u.ProductTypeId));
            if (request.Abo is { } abo) q = q.Where(u => u.Abo == abo);
            if (request.RhD is { } rh) q = q.Where(u => u.RhD == rh);
            return q;
        }

        var total = await units.CountAsync(Shape, ct);
        var candidates = await units.PageAsync(q => Shape(q).OrderBy(u => u.ExpiresUtc).ThenBy(u => u.Id), 0, MostChecked, ct);
        var ids = candidates.Select(u => u.Id).ToList();
        var typed = (await unitAttributes.ListAsync(a => ids.Contains(a.BloodProductId) && a.AttributeKind == BloodAttributeKind.Antigen, ct)).ToLookup(a => a.BloodProductId);
        var places = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        var excluded = new Dictionary<string, int>(StringComparer.Ordinal);
        void Exclude(string reason) => excluded[reason] = excluded.GetValueOrDefault(reason) + 1;

        var found = new Dictionary<long, (UnitSuggestionRule.Facts Facts, FoundUnitDto Unit)>();
        foreach (var unit in candidates)
        {
            var product = productOf[unit.ProductTypeId];
            var reasons = new List<string>();
            var cautions = new List<string>();
            var untyped = 0;
            var positive = false;
            foreach (var id in antigenIds)
            {
                var name = catalog.GetValueOrDefault(id)?.Name ?? $"attribute {id}";
                var results = typed[unit.Id].Where(a => a.BloodAttributeDefinitionId == id).Select(a => a.Result).ToList();
                if (results.Contains(AntigenResult.Positive)) positive = true;
                else if (results.Contains(AntigenResult.Negative)) reasons.Add($"{name} negative");
                else
                {
                    untyped++;
                    cautions.Add($"Not typed for {name}");
                }
            }

            if (positive)
            {
                Exclude("positive for a requested antigen");
                continue;
            }

            if (untyped > 0 && !request.IncludeUntyped)
            {
                Exclude("not typed for a requested antigen");
                continue;
            }

            var same = false;
            var warnings = 0;
            if (patient is not null)
            {
                if (AutologousDirectedRule.EvaluateIssue(unit.DonationRestriction, unit.ReservedPatientId, patient.Id).Severity == RuleSeverity.HardStop)
                {
                    Exclude("reserved for another patient");
                    continue;
                }

                var check = await compatibility.EvaluateCompatibilityAsync(new(unit.Id, patient.Id), ct);
                if (!check.Succeeded || check.Value!.IsHardStopped)
                {
                    Exclude(check.Value?.HardStops.FirstOrDefault()?.Message.TrimEnd('.') ?? "could not be checked");
                    continue;
                }

                var codes = attributesByProduct[unit.ProductTypeId].Select(id => attributeOf[id].Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var antigens = typed[unit.Id].Where(a => catalog.ContainsKey(a.BloodAttributeDefinitionId))
                    .Select(a => new BloodAttributeCompatibilityRule.AntigenRef(catalog[a.BloodAttributeDefinitionId].Code, a.Result)).ToList();
                if (SpecialTransfusionRequirementRule.ReadyToIssueNotice(needs, codes, antigens, now) is { } unmet)
                {
                    Exclude(unmet.TrimEnd('.'));
                    continue;
                }

                same = unit.Abo == type!.Abo && unit.RhD == type.RhD;
                reasons.Insert(0, same ? "Same ABO/Rh as the patient" : $"{unit.BloodType} is compatible with {type.BloodType}");
                if (needs.Count > 0) reasons.Add("Meets the unit requirements on the chart");
                cautions.AddRange(check.Value.Warnings.Select(w => w.Message));
                warnings = check.Value.Warnings.Count;
            }

            reasons.AddRange(wanted.Where(attributeOf.ContainsKey).Select(id => attributeOf[id].Name));
            found[unit.Id] = (new(unit.Id, same, warnings, untyped, unit.ExpiresUtc), new(
                unit.Id, unit.UnitNumber, product.Name, unit.BloodType.ToString(), unit.ExpiresUtc, unit.CurrentLocationId is long place ? places.GetValueOrDefault(place) : null, reasons, cautions));
        }

        var ordered = UnitSuggestionRule.Order(found.Values.Select(f => f.Facts)).Take(Most).ToList();
        var list = ordered.Select((facts, index) =>
        {
            var unit = found[facts.UnitId].Unit;
            var days = Math.Max(0, (int)(facts.ExpiresUtc - now).TotalDays);
            var first = !ordered.Take(index).Any(o => (o.Warnings > 0, o.Untyped > 0, o.SameType) == (facts.Warnings > 0, facts.Untyped > 0, facts.SameType));
            return unit with { Reasons = [.. unit.Reasons, first ? $"Expires first in its group, in {days} days" : $"Expires in {days} days"] };
        }).ToList();
        return OperationResult<FindUnitsResult>.Ok(new(
            patient?.Id, patient is null ? null : $"{patient.LastName}, {patient.FirstName}", type?.BloodType.ToString(), list,
            excluded.OrderByDescending(e => e.Value).Select(e => $"{e.Value} left out: {e.Key}").ToList(), total > candidates.Count || found.Count > Most));
    }
}
