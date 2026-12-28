using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Specimens;

public sealed record ExpiringSpecimenDto(long SpecimenId, string AccessionNumber, long PatientId, string PatientName, string Mrn, DateTime ExpiresUtc, IReadOnlyList<string> HeldUnits, IReadOnlyList<string> OpenOrders);

public sealed record RecollectionDto(long Id, string AccessionNumber, long PatientId, string PatientName, string Mrn, string Reason, string? Location, string? Collector, DateTime RejectedUtc, string RejectedBy, IReadOnlyList<string> OpenOrders, string? NotifiedPerson, DateTime? NotifiedUtc, string? NotifiedBy);

public sealed record RejectionCountDto(string Name, int Rejected, int Received)
{
    public decimal Percent => Received == 0 ? 0 : Math.Round(100m * Rejected / Received, 1);
}

public sealed record RejectionReportDto(int Rejected, int Received, IReadOnlyList<RejectionCountDto> ByReason, IReadOnlyList<RejectionCountDto> ByLocation, IReadOnlyList<RejectionCountDto> ByCollector);

public sealed record RejectionNotifiedRequest(string Person);

/// <summary>Specimens that need someone to act: about to expire, or rejected with no replacement yet.</summary>
public sealed class SpecimenFollowUpService(
    IRepository<Specimen> specimens, IRepository<SpecimenRejection> rejections, IRepository<Allocation> allocations, IRepository<Crossmatch> crossmatches, IRepository<OrderSpecimen> links,
    IRepository<Order> orders, IRepository<Patient> patients, IInventoryRepository inventory, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private const string NotRecorded = "Not recorded";

    public async Task<IReadOnlyList<ExpiringSpecimenDto>> ExpiringAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var until = now.AddHours(await policy.GetIntAsync(FacilityPolicyKeys.SpecimenExpiringHours, 24, ct));
        var soon = await specimens.ListAsync(s => s.Status == SpecimenStatus.Accepted && s.ExpiresUtc > now && s.ExpiresUtc <= until, ct);
        if (soon.Count == 0) return [];
        var patientIds = soon.Select(s => s.PatientId).Distinct().ToList();
        var ids = soon.Select(s => s.Id).ToList();
        var held = await allocations.ListAsync(a => a.Status == AllocationStatus.Reserved && patientIds.Contains(a.PatientId), ct);
        var matched = (await crossmatches.ListAsync(x => ids.Contains(x.SpecimenId), ct)).Select(x => (x.SpecimenId, x.BloodProductId)).ToHashSet();
        var open = await OpenOrdersAsync(ids, ct);
        var people = await PeopleAsync(patientIds, ct);
        var rows = new List<ExpiringSpecimenDto>();
        foreach (var s in soon.OrderBy(s => s.ExpiresUtc))
        {
            var units = new List<string>();
            foreach (var a in held.Where(a => a.PatientId == s.PatientId && (a.SpecimenId == s.Id || matched.Contains((s.Id, a.BloodProductId)))))
            {
                if (await inventory.GetUnitAsync(a.BloodProductId, ct) is { } unit) units.Add(unit.UnitNumber);
            }

            if (units.Count == 0 && !open[s.Id].Any()) continue;
            var p = people[s.PatientId];
            rows.Add(new ExpiringSpecimenDto(s.Id, s.AccessionNumber, s.PatientId, Name(p), p.MedicalRecordNumber, s.ExpiresUtc!.Value, units.Distinct().ToList(), open[s.Id].ToList()));
        }

        return rows;
    }

    /// <summary>Rejected specimens nobody has closed and no newer usable specimen replaces.</summary>
    public async Task<IReadOnlyList<RecollectionDto>> RecollectionsAsync(CancellationToken ct = default)
    {
        var waiting = await rejections.ListAsync(r => r.ClosedUtc == null, ct);
        if (waiting.Count == 0) return [];
        var patientIds = waiting.Select(r => r.PatientId).Distinct().ToList();
        var all = await specimens.ListAsync(s => patientIds.Contains(s.PatientId), ct);
        var byId = all.ToDictionary(s => s.Id);
        var open = await OpenOrdersAsync(waiting.Select(r => r.SpecimenId).ToList(), ct);
        var people = await PeopleAsync(patientIds, ct);
        return waiting
            .Where(r => byId.ContainsKey(r.SpecimenId) && !all.Any(s => s.PatientId == r.PatientId && s.Id > r.SpecimenId
                && s.Status is not (SpecimenStatus.Rejected or SpecimenStatus.Cancelled) && s.CollectedUtc >= byId[r.SpecimenId].CollectedUtc))
            .OrderBy(r => r.RejectedUtc)
            .Select(r => new RecollectionDto(r.Id, byId[r.SpecimenId].AccessionNumber, r.PatientId, Name(people[r.PatientId]), people[r.PatientId].MedicalRecordNumber, r.Reason,
                Optional.Text(byId[r.SpecimenId].DrawLocation), Optional.Text(byId[r.SpecimenId].Collector), r.RejectedUtc, r.RejectedBy, open[r.SpecimenId].ToList(), r.NotifiedPerson, r.NotifiedUtc, r.NotifiedBy))
            .ToList();
    }

    public async Task<OperationResult<SpecimenRejection>> NotifiedAsync(long id, string? person, CancellationToken ct = default)
    {
        if (Optional.Text(person) is not { } name) return OperationResult<SpecimenRejection>.Fail("Enter who was told.");
        if (await rejections.GetByIdAsync(id, ct) is not { ClosedUtc: null } row) return OperationResult<SpecimenRejection>.Fail("Open follow-up not found.");
        (row.NotifiedPerson, row.NotifiedUtc, row.NotifiedBy) = (name, clock.UtcNow, user.UserName);
        rejections.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SpecimenRejection>.Ok(row);
    }

    public async Task<OperationResult<SpecimenRejection>> CloseAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<SpecimenRejection>.Fail("A reason is required.");
        if (await rejections.GetByIdAsync(id, ct) is not { ClosedUtc: null } row) return OperationResult<SpecimenRejection>.Fail("Open follow-up not found.");
        (row.ClosedUtc, row.ClosedBy, row.CloseReason) = (clock.UtcNow, user.UserName, why);
        rejections.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SpecimenRejection>.Ok(row);
    }

    /// <summary>Counted by collection time, so each percentage compares specimens of the same period.</summary>
    public async Task<RejectionReportDto> ReportAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        var all = await specimens.ListAsync(s => s.CollectedUtc >= fromUtc && s.CollectedUtc < toUtc && s.Status != SpecimenStatus.Cancelled, ct);
        var rejected = all.Where(s => s.Status == SpecimenStatus.Rejected).ToList();
        return new RejectionReportDto(rejected.Count, all.Count,
            rejected.GroupBy(s => SpecimenRejectionRule.CountAs(s.RejectionReason)).Select(g => new RejectionCountDto(g.Key, g.Count(), rejected.Count)).OrderByDescending(c => c.Rejected).ThenBy(c => c.Name, StringComparer.Ordinal).ToList(),
            By(s => s.DrawLocation), By(s => s.Collector));

        List<RejectionCountDto> By(Func<Specimen, string?> field) => all
            .GroupBy(s => Optional.Text(field(s)) ?? NotRecorded, StringComparer.OrdinalIgnoreCase)
            .Select(g => new RejectionCountDto(g.Key, g.Count(s => s.Status == SpecimenStatus.Rejected), g.Count()))
            .Where(c => c.Rejected > 0).OrderByDescending(c => c.Rejected).ThenBy(c => c.Name, StringComparer.Ordinal).ToList();
    }

    private async Task<ILookup<long, string>> OpenOrdersAsync(IReadOnlyCollection<long> specimenIds, CancellationToken ct)
    {
        var rows = await links.ListAsync(l => specimenIds.Contains(l.SpecimenId), ct);
        var orderIds = rows.Select(l => l.OrderId).Distinct().ToList();
        var open = (await orders.ListAsync(o => orderIds.Contains(o.Id) && o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Discontinued, ct)).ToDictionary(o => o.Id, o => o.OrderNumber);
        return rows.Where(l => open.ContainsKey(l.OrderId)).ToLookup(l => l.SpecimenId, l => open[l.OrderId]);
    }

    private async Task<Dictionary<long, Patient>> PeopleAsync(IReadOnlyCollection<long> ids, CancellationToken ct) => (await patients.ListAsync(p => ids.Contains(p.Id), ct)).ToDictionary(p => p.Id);

    private static string Name(Patient p) => $"{p.LastName}, {p.FirstName}";
}
