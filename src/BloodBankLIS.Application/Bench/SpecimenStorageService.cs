using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Bench;

public sealed record StoreSpecimenRequest(string AccessionNumber, string Rack, string Position);

public sealed record StoredSpecimenDto(
    long SpecimenId, long PatientId, string PatientName, string Mrn, string AccessionNumber, string SpecimenType, SpecimenStatus Status,
    string Rack, string Position, DateTime StoredUtc, string StoredBy, DateTime? RetrievedUtc, string? RetrievedBy,
    DateTime DiscardFromUtc, bool DiscardDue);

/// <summary>Rack positions for specimens, taking them out, and the list that may be discarded.</summary>
public sealed class SpecimenStorageService
{
    private readonly IRepository<SpecimenStorage> _storage;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Issue> _issues;
    private readonly FacilityPolicyService _policy;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public SpecimenStorageService(
        IRepository<SpecimenStorage> storage, IRepository<Specimen> specimens, IRepository<Patient> patients, IRepository<Issue> issues,
        FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _storage = storage;
        _specimens = specimens;
        _patients = patients;
        _issues = issues;
        _policy = policy;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>Specimens in a rack or checked out. Text matches the rack, accession, name or MRN.</summary>
    public async Task<IReadOnlyList<StoredSpecimenDto>> ListAsync(string? search, bool discardDueOnly, CancellationToken ct = default)
    {
        var rows = await _storage.ListAsync(s => s.DiscardedUtc == null, ct);
        var ids = rows.Select(r => r.SpecimenId).ToList();
        var specimens = (await _specimens.ListAsync(s => ids.Contains(s.Id), ct)).ToDictionary(s => s.Id);
        var patientIds = specimens.Values.Select(s => s.PatientId).Distinct().ToList();
        var patients = (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var lastIssue = await LastIssuesAsync(patientIds, ct);
        var days = await _policy.GetSpecimenRetentionDaysAsync(ct);
        var now = _clock.UtcNow;
        var text = search?.Trim() ?? string.Empty;
        return rows
            .Where(r => specimens.ContainsKey(r.SpecimenId))
            .Select(r =>
            {
                var s = specimens[r.SpecimenId];
                var p = patients.GetValueOrDefault(s.PatientId);
                var from = SpecimenRetentionRule.DiscardFrom(s.CollectedUtc, s.ExpiresUtc, lastIssue.GetValueOrDefault(s.PatientId), days);
                return new StoredSpecimenDto(s.Id, s.PatientId, PatientText.Name(p), p?.MedicalRecordNumber ?? "\u2014", s.AccessionNumber, s.SpecimenType,
                    s.Status, r.Rack, r.Position, r.StoredUtc, r.StoredBy, r.RetrievedUtc, r.RetrievedBy, from, from <= now);
            })
            .Where(d => !discardDueOnly || d.DiscardDue)
            .Where(d => text.Length == 0 || new[] { d.Rack, d.AccessionNumber, d.PatientName, d.Mrn }.Any(v => v.Contains(text, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(d => d.Rack, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.Position.Length).ThenBy(d => d.Position, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Puts a specimen in a position. Moving it, or putting it back, is the same action.</summary>
    public async Task<OperationResult<SpecimenStorage>> StoreAsync(StoreSpecimenRequest request, CancellationToken ct = default)
    {
        var accession = request.AccessionNumber?.Trim() ?? string.Empty;
        var specimen = accession.Length == 0
            ? null
            : await _specimens.FirstOrDefaultAsync(s => s.AccessionNumber == accession || s.Barcode == accession, ct);
        if (specimen is null) return OperationResult<SpecimenStorage>.Fail("Specimen not found.");
        var rack = request.Rack?.Trim().ToUpperInvariant() ?? string.Empty;
        var position = request.Position?.Trim().ToUpperInvariant() ?? string.Empty;
        if (rack.Length == 0 || position.Length == 0) return OperationResult<SpecimenStorage>.Fail("Enter a rack and a position.");
        if (specimen.Status is SpecimenStatus.Collected) return OperationResult<SpecimenStorage>.Fail($"Receive {specimen.AccessionNumber} before storing it.");

        var occupant = await _storage.FirstOrDefaultAsync(
            s => s.Rack == rack && s.Position == position && s.DiscardedUtc == null && s.RetrievedUtc == null && s.SpecimenId != specimen.Id, ct);
        if (occupant is not null)
        {
            var other = await _specimens.GetByIdAsync(occupant.SpecimenId, ct);
            return OperationResult<SpecimenStorage>.Fail($"{rack} {position} already holds {other?.AccessionNumber}.");
        }

        var row = await _storage.FirstOrDefaultAsync(s => s.SpecimenId == specimen.Id, ct);
        if (row?.DiscardedUtc is not null) return OperationResult<SpecimenStorage>.Fail($"{specimen.AccessionNumber} was discarded on {row.DiscardedUtc:yyyy-MM-dd}.");
        if (row is null)
        {
            row = new SpecimenStorage { SpecimenId = specimen.Id };
            await _storage.AddAsync(row, ct);
        }
        else
        {
            _storage.Update(row);
        }

        (row.Rack, row.Position, row.StoredUtc, row.StoredBy) = (rack, position, _clock.UtcNow, _currentUser.UserName);
        (row.RetrievedUtc, row.RetrievedBy) = (null, null);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SpecimenStorage>.Ok(row);
    }

    public async Task<OperationResult<SpecimenStorage>> RetrieveAsync(long specimenId, CancellationToken ct = default)
    {
        var row = await _storage.FirstOrDefaultAsync(s => s.SpecimenId == specimenId && s.DiscardedUtc == null, ct);
        if (row is null) return OperationResult<SpecimenStorage>.Fail("Specimen not found in storage.");
        if (row.RetrievedUtc is not null) return OperationResult<SpecimenStorage>.Fail($"{row.RetrievedBy} already took it out.");
        (row.RetrievedUtc, row.RetrievedBy) = (_clock.UtcNow, _currentUser.UserName);
        _storage.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<SpecimenStorage>.Ok(row);
    }

    /// <summary>Records the physical discard. A specimen still inside the retention time is left alone.</summary>
    public async Task<OperationResult<BatchOutcome>> DiscardAsync(IReadOnlyList<long> specimenIds, CancellationToken ct = default)
    {
        if (specimenIds is not { Count: > 0 }) return OperationResult<BatchOutcome>.Fail("Choose at least one specimen.");
        var due = (await ListAsync(null, false, ct)).ToDictionary(d => d.SpecimenId);
        var done = 0;
        var notDone = new List<string>();
        foreach (var id in specimenIds.Distinct())
        {
            if (!due.TryGetValue(id, out var item))
            {
                notDone.Add($"Specimen {id} is not in storage.");
                continue;
            }

            if (!item.DiscardDue)
            {
                notDone.Add($"{item.AccessionNumber} must be kept until {item.DiscardFromUtc:yyyy-MM-dd HH:mm} UTC.");
                continue;
            }

            var row = await _storage.FirstOrDefaultAsync(s => s.SpecimenId == id, ct);
            (row!.DiscardedUtc, row.DiscardedBy) = (_clock.UtcNow, _currentUser.UserName);
            _storage.Update(row);
            done++;
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<BatchOutcome>.Ok(new(done, notDone));
    }

    private async Task<Dictionary<long, DateTime?>> LastIssuesAsync(IReadOnlyList<long> patientIds, CancellationToken ct) =>
        (await _issues.ListAsync(i => patientIds.Contains(i.PatientId), ct))
        .GroupBy(i => i.PatientId)
        .ToDictionary(g => g.Key, g => (DateTime?)g.Max(i => i.IssuedUtc));
}
