using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Reporting;

/// <param name="Folder">Where to put a second copy, so it can be read while the app is down. Null keeps it only in the app.</param>
public sealed record DowntimePacketOptions(string? Folder);

public sealed record DowntimePatient(
    string Name, string Mrn, DateOnly DateOfBirth, string? BloodType, IReadOnlyList<string> Antibodies, IReadOnlyList<string> Requirements, IReadOnlyList<string> Specimens, IReadOnlyList<string> Reserved);

public sealed record DowntimeUnit(string UnitNumber, string BloodType, string Product, string Location, DateTime ExpiresUtc, string? OnlyFor);

public sealed record DowntimePacketModel(DateTime BuiltUtc, IReadOnlyList<DowntimePatient> Patients, IReadOnlyList<DowntimeUnit> Units);

public interface IDowntimePacketRenderer
{
    byte[] ToPdf(DowntimePacketModel model);
}

public sealed record DowntimePacketStatusDto(int EveryHours, string? CopyFolder, IReadOnlyList<StoredReportDto> Files);

/// <summary>
/// A printable packet for working while the app is down: patients with current work, units on the shelf,
/// and blank forms. It is a record as of one moment and replaces no check.
/// </summary>
public sealed class DowntimePacketService(
    IRepository<Patient> patients, IRepository<PatientBloodTypeHistory> types, IRepository<AntibodyHistory> antibodies, IRepository<SpecialTransfusionRequirement> requirements,
    IRepository<Specimen> specimens, IRepository<Allocation> allocations, IRepository<Order> orders, IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<InventoryLocation> locations,
    IDowntimePacketRenderer renderer, IStoredReportStore files, FacilityPolicyService policy, DowntimePacketOptions options, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public const int KeepCount = 5;

    private static readonly OrderStatus[] ClosedOrders = [OrderStatus.Completed, OrderStatus.Cancelled, OrderStatus.Discontinued];
    private static readonly UnitStatus[] OnShelf = [UnitStatus.Available, UnitStatus.Allocated, UnitStatus.Assigned, UnitStatus.Crossmatched, UnitStatus.Selected];

    public async Task<DowntimePacketStatusDto> StatusAsync(CancellationToken ct = default) =>
        new(await policy.GetDowntimePacketHoursAsync(ct), options.Folder, (await files.ListAsync(StoredReportKind.DowntimePacket, KeepCount, ct)).Select(StoredReportDto.From).ToList());

    public async Task<bool> IsDueAsync(CancellationToken ct = default)
    {
        var hours = await policy.GetDowntimePacketHoursAsync(ct);
        if (hours <= 0) return false;
        var last = (await files.ListAsync(StoredReportKind.DowntimePacket, 1, ct)).FirstOrDefault();
        return last is null || last.RunUtc.AddHours(hours) <= clock.UtcNow;
    }

    public async Task<OperationResult<StoredReportDto>> BuildAsync(CancellationToken ct = default)
    {
        var model = await ModelAsync(ct);
        var pdf = renderer.ToPdf(model);
        var row = new StoredReport
        {
            Kind = StoredReportKind.DowntimePacket, Name = "Downtime packet", FileName = $"downtime-packet-{model.BuiltUtc:yyyyMMdd-HHmmss}.pdf", ContentType = "application/pdf", Content = pdf, SizeBytes = pdf.Length,
            RunUtc = model.BuiltUtc, RunBy = currentUser.UserName
        };
        await files.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await files.PruneAsync(StoredReportKind.DowntimePacket, null, KeepCount, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return CopyToFolder(row) is { } problem
            ? OperationResult<StoredReportDto>.Fail($"The packet is saved in the app, but the copy for the folder failed: {problem}")
            : OperationResult<StoredReportDto>.Ok(StoredReportDto.From(row));
    }

    /// <summary>One fixed name, replaced each time, so staff always open the same file.</summary>
    private string? CopyToFolder(StoredReport row)
    {
        if (string.IsNullOrWhiteSpace(options.Folder)) return null;
        try
        {
            Directory.CreateDirectory(options.Folder);
            var target = Path.Combine(options.Folder, "downtime-packet.pdf");
            File.WriteAllBytes(target + ".new", row.Content);
            File.Move(target + ".new", target, overwrite: true);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ex.Message;
        }
    }

    public async Task<DowntimePacketModel> ModelAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var live = await specimens.ListAsync(s => s.ExpiresUtc > now && (s.Status == SpecimenStatus.Received || s.Status == SpecimenStatus.Accepted || s.Status == SpecimenStatus.Collected), ct);
        var reserved = await allocations.ListAsync(a => a.Status == AllocationStatus.Reserved, ct);
        var open = await orders.ListAsync(o => !ClosedOrders.Contains(o.Status), ct);
        var ids = live.Select(s => s.PatientId).Concat(reserved.Select(a => a.PatientId)).Concat(open.Select(o => o.PatientId)).ToHashSet().ToList();

        var type = (await types.ListAsync(t => ids.Contains(t.PatientId) && t.IsCurrent, ct)).ToLookup(t => t.PatientId);
        var found = (await antibodies.ListAsync(a => ids.Contains(a.PatientId), ct)).ToLookup(a => a.PatientId);
        var needs = (await requirements.ListAsync(r => ids.Contains(r.PatientId) && r.IsActive, ct)).Where(r => SpecialRequirementCatalog.IsClinicallyActive(r.IsActive, r.EffectiveUtc, r.ExpiresUtc, now)).ToLookup(r => r.PatientId);
        var reservedIds = reserved.Select(a => a.BloodProductId).ToHashSet().ToList();
        var stock = (await units.ListAsync(u => OnShelf.Contains(u.Status) || reservedIds.Contains(u.Id), ct)).ToDictionary(u => u.Id);
        var product = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var place = (await locations.ListAsync(ct)).ToDictionary(l => l.Id, l => l.Name);
        string Product(BloodUnit u) => product.GetValueOrDefault(u.ProductTypeId, "—");

        var people = (await patients.ListAsync(p => ids.Contains(p.Id) && p.Status != PatientStatus.Merged, ct)).OrderBy(p => p.LastName).ThenBy(p => p.FirstName).Select(p => new DowntimePatient(
            $"{p.LastName}, {p.FirstName}", p.MedicalRecordNumber, p.DateOfBirth,
            type[p.Id].FirstOrDefault() is { BloodType.IsKnown: true } t ? t.BloodType.ToString() : null,
            // Every antibody ever recorded is listed. One that is past or only suspected says so.
            found[p.Id].GroupBy(a => a.AntibodySpecificity, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.Any(a => a.IsActive && a.Status != AntibodyStatus.Suspected) ? g.Key : g.Any(a => a.IsActive) ? $"{g.Key} (suspected)" : $"{g.Key} (past)").ToList(),
            needs[p.Id].Select(r => r.AntigenCode is null ? r.RequirementType.ToString() : $"{r.RequirementType}: {r.AntigenCode}").Distinct().Order().ToList(),
            live.Where(s => s.PatientId == p.Id).OrderBy(s => s.ExpiresUtc).Select(s => $"{s.AccessionNumber} until {s.ExpiresUtc:yyyy-MM-dd HH:mm}").ToList(),
            reserved.Where(a => a.PatientId == p.Id && stock.ContainsKey(a.BloodProductId)).Select(a => $"{stock[a.BloodProductId].UnitNumber} {Product(stock[a.BloodProductId])}").Order().ToList())).ToList();

        // A unit held for someone must not be handed to anyone else because the paper did not say so.
        var holders = reserved.ToLookup(a => a.BloodProductId, a => a.PatientId);
        var holderIds = stock.Values.Select(u => u.ReservedPatientId).OfType<long>().Concat(reserved.Select(a => a.PatientId)).ToHashSet().ToList();
        var mrn = (await patients.ListAsync(p => holderIds.Contains(p.Id), ct)).ToDictionary(p => p.Id, p => p.MedicalRecordNumber);
        string? OnlyFor(BloodUnit u) => string.Join(", ", holders[u.Id].Concat(u.ReservedPatientId is long who ? [who] : []).Distinct().Select(id => mrn.GetValueOrDefault(id, "another patient"))) is { Length: > 0 } text ? text
            : u.DonationRestriction == DonationRestriction.Allogeneic ? null : $"{u.DonationRestriction}, patient not recorded";

        return new(now, people, stock.Values.Where(u => OnShelf.Contains(u.Status) && u.ExpiresUtc > now)
            .Select(u => new DowntimeUnit(u.UnitNumber, u.BloodType.ToString(), Product(u), u.CurrentLocationId is long id ? place.GetValueOrDefault(id, "—") : "—", u.ExpiresUtc, OnlyFor(u)))
            .OrderBy(u => u.Product).ThenBy(u => u.BloodType).ThenBy(u => u.ExpiresUtc).ToList());
    }
}
