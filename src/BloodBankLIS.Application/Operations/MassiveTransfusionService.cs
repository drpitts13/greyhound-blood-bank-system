using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Operations;

public sealed record StartMtpRequest(string Mrn, string Location, string? Contact);

public sealed record MtpPackDto(long Id, string Name, int SortOrder, int RedCells, int Plasma, int Platelets, int Cryo, string? Comment, bool IsActive)
{
    public string Contents => MassiveTransfusionService.Describe(RedCells, Plasma, Platelets, Cryo);
}

public sealed record SaveMtpPackRequest(string Name, int SortOrder, int RedCells, int Plasma, int Platelets, int Cryo, string? Comment, bool IsActive);

public sealed record MtpRoundDto(
    long Id, int Number, string PackName, string Contents, DateTime RequestedUtc, string RequestedBy, DateTime? ReadyUtc, string? ReadyBy,
    DateTime? SentUtc, string? SentBy, DateTime? CancelledUtc, string? CancelReason);

/// <summary>Units issued to the patient during the event and not returned.</summary>
public sealed record MtpTotalsDto(int RedCells, int Plasma, int Platelets, int Cryo, int WholeBlood, int Other);

public sealed record MtpEventDto(
    long Id, long PatientId, string PatientName, string Mrn, string? BloodType, string Location, string? Contact, DateTime StartedUtc, string StartedBy,
    DateTime? EndedUtc, string? EndedBy, string? EndReason, MtpTotalsDto Issued, IReadOnlyList<MtpRoundDto> Rounds);

/// <summary>
/// The massive transfusion board: who has an event running, which packs were asked for, and what has
/// been issued. It issues nothing. Pack contents come only from what the facility entered.
/// </summary>
public sealed class MassiveTransfusionService(
    IRepository<MassiveTransfusionEvent> events, IRepository<MtpRound> rounds, IRepository<MtpPackDefinition> packs, IRepository<Patient> patients,
    IRepository<PatientBloodTypeHistory> types, IRepository<Issue> issues, IRepository<BloodUnit> units, IRepository<ProductType> products,
    IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public static string Describe(int redCells, int plasma, int platelets, int cryo)
    {
        var parts = new (int Count, string Name)[] { (redCells, "red cells"), (plasma, "plasma"), (platelets, "platelets"), (cryo, "cryo") }
            .Where(p => p.Count > 0).Select(p => $"{p.Count} {p.Name}");
        return string.Join(", ", parts);
    }

    public async Task<IReadOnlyList<MtpEventDto>> ListAsync(bool ended, CancellationToken ct = default)
    {
        var rows = ended
            ? await events.PageAsync(q => q.Where(e => e.EndedUtc != null).OrderByDescending(e => e.StartedUtc), 0, 50, ct)
            : await events.ListAsync(e => e.EndedUtc == null, ct);
        var ids = rows.Select(r => r.Id).ToList();
        var patientIds = rows.Select(r => r.PatientId).Distinct().ToList();
        var people = (await patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var current = (await types.ListAsync(t => patientIds.Contains(t.PatientId) && t.IsCurrent, ct)).GroupBy(t => t.PatientId).ToDictionary(g => g.Key, g => g.First());
        var allRounds = (await rounds.ListAsync(r => ids.Contains(r.EventId), ct)).ToLookup(r => r.EventId);
        var issued = await issues.ListAsync(i => patientIds.Contains(i.PatientId) && i.Status != IssueStatus.Returned, ct);
        var unitIds = issued.Select(i => i.BloodProductId).Distinct().ToList();
        var typeOf = (await units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id, u => u.ProductTypeId);
        var classOf = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.ComponentClass);

        return rows.OrderByDescending(r => r.StartedUtc).Select(e =>
        {
            var counts = issued
                .Where(i => i.PatientId == e.PatientId && i.IssuedUtc >= e.StartedUtc && (e.EndedUtc is null || i.IssuedUtc <= e.EndedUtc))
                .Select(i => typeOf.TryGetValue(i.BloodProductId, out var type) && classOf.TryGetValue(type, out var c) ? c : ComponentClass.Other)
                .GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());
            int Of(ComponentClass c) => counts.GetValueOrDefault(c);
            var person = people.GetValueOrDefault(e.PatientId);
            return new MtpEventDto(
                e.Id, e.PatientId, PatientText.Name(person), person?.MedicalRecordNumber ?? "—", current.GetValueOrDefault(e.PatientId)?.BloodType.ToString(),
                e.Location, e.Contact, e.StartedUtc, e.StartedBy, e.EndedUtc, e.EndedBy, e.EndReason,
                new(Of(ComponentClass.RedBloodCells), Of(ComponentClass.Plasma), Of(ComponentClass.Platelets), Of(ComponentClass.Cryoprecipitate), Of(ComponentClass.WholeBlood),
                    Of(ComponentClass.Granulocytes) + Of(ComponentClass.Other)),
                allRounds[e.Id].OrderByDescending(r => r.Number).Select(r => new MtpRoundDto(
                    r.Id, r.Number, r.PackName, Describe(r.RedCells, r.Plasma, r.Platelets, r.Cryo), r.RequestedUtc, r.RequestedBy, r.ReadyUtc, r.ReadyBy,
                    r.SentUtc, r.SentBy, r.CancelledUtc, r.CancelReason)).ToList());
        }).ToList();
    }

    public async Task<OperationResult<MassiveTransfusionEvent>> StartAsync(StartMtpRequest request, CancellationToken ct = default)
    {
        var mrn = request.Mrn?.Trim() ?? string.Empty;
        var patient = mrn.Length == 0 ? null : await patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
        if (patient is null) return OperationResult<MassiveTransfusionEvent>.Fail("No patient has that MRN.");
        if (patient.Status == PatientStatus.Merged) return OperationResult<MassiveTransfusionEvent>.Fail("That record was merged. Use the patient's current MRN.");
        if (string.IsNullOrWhiteSpace(request.Location)) return OperationResult<MassiveTransfusionEvent>.Fail("Enter where the patient is.");
        if (await events.AnyAsync(e => e.PatientId == patient.Id && e.EndedUtc == null, ct)) return OperationResult<MassiveTransfusionEvent>.Fail("This patient already has an event running.");
        var row = new MassiveTransfusionEvent
        {
            PatientId = patient.Id, StartedUtc = clock.UtcNow, StartedBy = currentUser.UserName, Location = request.Location.Trim(), Contact = Optional.Text(request.Contact)
        };
        await events.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MassiveTransfusionEvent>.Ok(row);
    }

    public async Task<OperationResult<MtpRound>> RequestPackAsync(long eventId, long packId, CancellationToken ct = default)
    {
        var row = await events.GetByIdAsync(eventId, ct);
        if (row is null || row.EndedUtc is not null) return OperationResult<MtpRound>.Fail("This event is not running.");
        var pack = await packs.GetByIdAsync(packId, ct);
        if (pack is null || !pack.IsActive) return OperationResult<MtpRound>.Fail("Choose a pack that is in use.");
        var number = (await rounds.ListAsync(r => r.EventId == eventId, ct)).Select(r => r.Number).DefaultIfEmpty(0).Max() + 1;
        var round = new MtpRound
        {
            EventId = eventId, Number = number, PackName = pack.Name, RedCells = pack.RedCells, Plasma = pack.Plasma, Platelets = pack.Platelets, Cryo = pack.Cryo,
            RequestedUtc = clock.UtcNow, RequestedBy = currentUser.UserName
        };
        await rounds.AddAsync(round, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MtpRound>.Ok(round);
    }

    public async Task<OperationResult<MtpRound>> AdvanceAsync(long roundId, bool sent, CancellationToken ct = default)
    {
        var round = await rounds.GetByIdAsync(roundId, ct);
        if (round is null || round.CancelledUtc is not null || round.SentUtc is not null) return OperationResult<MtpRound>.Fail("This pack is already closed.");
        if (sent)
        {
            round.ReadyUtc ??= clock.UtcNow;
            round.ReadyBy ??= currentUser.UserName;
            (round.SentUtc, round.SentBy) = (clock.UtcNow, currentUser.UserName);
        }
        else if (round.ReadyUtc is null)
        {
            (round.ReadyUtc, round.ReadyBy) = (clock.UtcNow, currentUser.UserName);
        }

        rounds.Update(round);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MtpRound>.Ok(round);
    }

    public async Task<OperationResult<MtpRound>> CancelPackAsync(long roundId, string? reason, CancellationToken ct = default)
    {
        var round = await rounds.GetByIdAsync(roundId, ct);
        if (round is null || round.CancelledUtc is not null || round.SentUtc is not null) return OperationResult<MtpRound>.Fail("This pack is already closed.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult<MtpRound>.Fail("Give a reason.");
        (round.CancelledUtc, round.CancelReason) = (clock.UtcNow, reason.Trim());
        rounds.Update(round);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MtpRound>.Ok(round);
    }

    public async Task<OperationResult<MassiveTransfusionEvent>> EndAsync(long eventId, string? reason, CancellationToken ct = default)
    {
        var row = await events.GetByIdAsync(eventId, ct);
        if (row is null || row.EndedUtc is not null) return OperationResult<MassiveTransfusionEvent>.Fail("This event is not running.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult<MassiveTransfusionEvent>.Fail("Say who ended it and why.");
        var open = await rounds.ListAsync(r => r.EventId == eventId && r.SentUtc == null && r.CancelledUtc == null, ct);
        if (open.Count > 0) return OperationResult<MassiveTransfusionEvent>.Fail($"Send or cancel pack {string.Join(", ", open.Select(r => r.Number))} first.");
        (row.EndedUtc, row.EndedBy, row.EndReason) = (clock.UtcNow, currentUser.UserName, reason.Trim());
        events.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MassiveTransfusionEvent>.Ok(row);
    }

    public async Task<IReadOnlyList<MtpPackDto>> ListPacksAsync(CancellationToken ct = default) =>
        (await packs.ListAsync(ct)).OrderBy(p => p.SortOrder).ThenBy(p => p.Name)
        .Select(p => new MtpPackDto(p.Id, p.Name, p.SortOrder, p.RedCells, p.Plasma, p.Platelets, p.Cryo, p.Comment, p.IsActive)).ToList();

    public async Task<OperationResult<MtpPackDefinition>> SavePackAsync(long? id, SaveMtpPackRequest request, CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) return OperationResult<MtpPackDefinition>.Fail("Name the pack.");
        int[] counts = [request.RedCells, request.Plasma, request.Platelets, request.Cryo];
        if (counts.Any(c => c is < 0 or > 50) || counts.Sum() == 0) return OperationResult<MtpPackDefinition>.Fail("Enter what the pack holds, from 0 to 50 of each.");
        if ((await packs.ListAsync(ct)).Any(p => p.Id != id && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))) return OperationResult<MtpPackDefinition>.Fail("Another pack has that name.");
        var row = id is null ? new MtpPackDefinition() : await packs.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<MtpPackDefinition>.Fail("Pack not found.");
        (row.Name, row.SortOrder, row.RedCells, row.Plasma, row.Platelets, row.Cryo) = (name, request.SortOrder, request.RedCells, request.Plasma, request.Platelets, request.Cryo);
        (row.Comment, row.IsActive) = (Optional.Text(request.Comment), request.IsActive);
        if (id is null) await packs.AddAsync(row, ct);
        else packs.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MtpPackDefinition>.Ok(row);
    }
}

internal static class Optional
{
    public static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
