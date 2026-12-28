using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Reporting;

public enum TransfusionGrouping
{
    Provider = 0,
    Location = 1
}

/// <param name="LastValues">The latest hemoglobin, platelet count, and other kept values before the transfusion, with their time.</param>
public sealed record TransfusionUseRowDto(DateTime GivenUtc, string Mrn, string Patient, string UnitNumber, string Product, string OtherGroup, IReadOnlyList<string> LastValues, bool Emergency, bool Reaction);

public sealed record TransfusionUseGroupDto(string Name, int Patients, int Units, int RedCells, int Plasma, int Platelets, int Other, int Emergency, int Reactions, IReadOnlyList<TransfusionUseRowDto> Rows);

/// <summary>What each provider or service transfused in a period, to hand to them. It counts and lists, and judges nothing.</summary>
public sealed class TransfusionUseService(
    IRepository<TransfusionEvent> transfusions, IRepository<Issue> issues, IRepository<Order> orders, IRepository<OrderingLocation> locations, IRepository<OrderingProvider> providers, IRepository<Patient> patients,
    IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<PatientLabValue> values, IReportDocumentRenderer renderer, IAuditWriter audit, IUnitOfWork unitOfWork)
{
    /// <summary>An older value is not shown, since it says little about why this unit was given.</summary>
    public const int ValueHours = 72;

    public async Task<IReadOnlyList<TransfusionUseGroupDto>> GetAsync(DateOnly from, DateOnly through, TransfusionGrouping grouping, CancellationToken ct = default)
    {
        var (start, end) = (FacilityTime.StartOfDayUtc(from), FacilityTime.StartOfDayUtc(through.AddDays(1)));
        // Outcomes are written down at or after the transfusion, sometimes days later from paper.
        var given = (await transfusions.ListAsync(t => t.CreatedUtc >= start.AddDays(-1), ct)).Where(t => UtilizationRule.CountsAsTransfused(t.FinalDisposition))
            .Select(t => (Event: t, When: t.StartUtc ?? t.StopUtc ?? t.CreatedUtc)).Where(x => x.When >= start && x.When < end).ToList();
        var issueIds = given.Select(x => x.Event.IssueId).Distinct().ToList();
        var issued = (await issues.ListAsync(i => issueIds.Contains(i.Id), ct)).ToDictionary(i => i.Id);
        var orderIds = issued.Values.Where(i => i.OrderId != null).Select(i => i.OrderId!.Value).Distinct().ToList();
        var ordered = (await orders.ListAsync(o => orderIds.Contains(o.Id), ct)).ToDictionary(o => o.Id);
        var places = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        var doctors = (await providers.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var patientIds = given.Select(x => x.Event.PatientId).Distinct().ToList();
        var people = (await patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var unitIds = given.Select(x => x.Event.BloodProductId).Distinct().ToList();
        var blood = (await units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id);
        var types = (await products.ListAsync(ct)).ToDictionary(p => p.Id);
        var oldest = start.AddHours(-ValueHours);
        var lab = (await values.ListAsync(v => patientIds.Contains(v.PatientId) && v.CollectedUtc >= oldest && v.CollectedUtc < end, ct)).ToLookup(v => v.PatientId);

        return given.Select(x =>
        {
            var issue = issued.GetValueOrDefault(x.Event.IssueId);
            var order = issue?.OrderId is long orderId ? ordered.GetValueOrDefault(orderId) : null;
            var provider = order is null ? UtilizationService.NoOrder
                : order.OrderingProviderId is long id && doctors.TryGetValue(id, out var name) ? name
                : string.IsNullOrWhiteSpace(order.OrderingProvider) ? UtilizationService.NoProvider : order.OrderingProvider.Trim();
            var place = order is null ? UtilizationService.NoOrder : places.GetValueOrDefault(order.OrderingLocationId, UtilizationService.NoOrder);
            var unit = blood.GetValueOrDefault(x.Event.BloodProductId);
            var product = unit is null ? null : types.GetValueOrDefault(unit.ProductTypeId);
            var person = people.GetValueOrDefault(x.Event.PatientId);
            var before = lab[x.Event.PatientId].Where(v => v.CollectedUtc <= x.When && v.CollectedUtc >= x.When.AddHours(-ValueHours)).GroupBy(v => v.Code)
                .Select(g => g.OrderByDescending(v => v.CollectedUtc).First()).OrderBy(v => v.Code)
                .Select(v => $"{v.Name} {v.Value:0.##}{(v.Unit is null ? "" : $" {v.Unit}")}, {v.CollectedUtc.FacilityText()}").ToList();
            var row = new TransfusionUseRowDto(x.When, person?.MedicalRecordNumber ?? "—", person is null ? "—" : $"{person.LastName}, {person.FirstName}", unit?.UnitNumber ?? "—", product?.Name ?? "—",
                grouping == TransfusionGrouping.Provider ? place : provider, before, issue?.IssueType == IssueType.EmergencyRelease, x.Event.ReactionSuspected);
            return (Group: grouping == TransfusionGrouping.Provider ? provider : place, x.Event.PatientId, Class: product?.ComponentClass ?? ComponentClass.Other, Row: row);
        }).GroupBy(x => x.Group, StringComparer.OrdinalIgnoreCase).Select(g => new TransfusionUseGroupDto(g.Key, g.Select(x => x.PatientId).Distinct().Count(), g.Count(),
            g.Count(x => x.Class is ComponentClass.RedBloodCells or ComponentClass.WholeBlood), g.Count(x => x.Class == ComponentClass.Plasma), g.Count(x => x.Class == ComponentClass.Platelets),
            g.Count(x => x.Class is not (ComponentClass.RedBloodCells or ComponentClass.WholeBlood or ComponentClass.Plasma or ComponentClass.Platelets)),
            g.Count(x => x.Row.Emergency), g.Count(x => x.Row.Reaction), g.Select(x => x.Row).OrderBy(r => r.GivenUtc).ToList())).OrderByDescending(g => g.Units).ThenBy(g => g.Name).ToList();
    }

    /// <summary>One group as a PDF to hand over. Printing patient details is written to the audit trail.</summary>
    public async Task<byte[]?> PrintAsync(DateOnly from, DateOnly through, TransfusionGrouping grouping, string name, CancellationToken ct = default)
    {
        if ((await GetAsync(from, through, grouping, ct)).FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)) is not { } group) return null;
        var title = $"Transfusions for {group.Name}, {from:yyyy-MM-dd} to {through:yyyy-MM-dd}: {group.Units} units, {group.Patients} patients";
        var pdf = renderer.ToPdf(title, ["Given", "Patient", "Unit", "Product", grouping == TransfusionGrouping.Provider ? "Location" : "Provider", $"Last values within {ValueHours} hours before", "Notes"],
            group.Rows.Select(r => (IReadOnlyList<string?>)[r.GivenUtc.FacilityText(), $"{r.Mrn} {r.Patient}", r.UnitNumber, r.Product, r.OtherGroup, string.Join("; ", r.LastValues), string.Join(", ", new[] { r.Emergency ? "Emergency release" : null, r.Reaction ? "Reaction suspected" : null }.Where(n => n is not null))]).ToList(), false);
        audit.Record(AuditEventType.Export, "TransfusionUse", 0, newValue: new { group.Name, From = from, Through = through, group.Units });
        await unitOfWork.SaveChangesAsync(ct);
        return pdf;
    }
}
