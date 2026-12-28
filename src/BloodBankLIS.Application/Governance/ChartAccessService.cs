using BloodBankLIS.Application.Common;
using System.Collections.Concurrent;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Governance;

public sealed record ChartAccessDto(long Id, DateTime OpenedUtc, string UserName, string DisplayName, string? Workstation, long PatientId, string Mrn, string PatientName);

public sealed record ChartAccessReportDto(IReadOnlyList<ChartAccessDto> Rows, bool Truncated);

/// <summary>When each person last used each chart on this server. Lost at a restart, which only adds a row.</summary>
public sealed class ChartAccessMemory
{
    private readonly ConcurrentDictionary<(string User, long Patient), DateTime> _seen = new();

    /// <summary>True when this starts a new stretch of use.</summary>
    public bool Starts(string userName, long patientId, DateTime nowUtc)
    {
        var key = (userName.ToUpperInvariant(), patientId);
        var isNew = ChartAccessRule.IsNew(_seen.TryGetValue(key, out var last) ? last : null, nowUtc);
        _seen[key] = nowUtc;
        if (_seen.Count > 20_000)
            foreach (var old in _seen.Where(s => ChartAccessRule.IsNew(s.Value, nowUtc)).ToList()) _seen.TryRemove(old);
        return isNew;
    }

    public void Forget(string userName, long patientId) => _seen.TryRemove((userName.ToUpperInvariant(), patientId), out _);
}

/// <summary>Who opened which patient chart.</summary>
public sealed class ChartAccessService(
    IRepository<ChartAccess> accesses, IRepository<Patient> patients, IRepository<User> users, ChartAccessMemory memory,
    IReportDocumentRenderer renderer, IAuditWriter audit, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public const int MaxRows = 2000;

    public async Task RecordAsync(long patientId, CancellationToken ct = default)
    {
        if (!memory.Starts(currentUser.UserName, patientId, clock.UtcNow)) return;
        try
        {
            if (!await patients.AnyAsync(p => p.Id == patientId, ct)) return;
            await accesses.AddAsync(new ChartAccess { PatientId = patientId, UserName = currentUser.UserName, Workstation = currentUser.Workstation, OpenedUtc = clock.UtcNow }, ct);
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch
        {
            memory.Forget(currentUser.UserName, patientId);
            throw;
        }
    }

    public async Task<ChartAccessReportDto> ListAsync(DateOnly from, DateOnly through, string? mrn, string? userName, CancellationToken ct = default)
    {
        var (start, end) = (FacilityTime.StartOfDayUtc(from), FacilityTime.StartOfDayUtc(through.AddDays(1)));
        var (chart, person) = (Optional.Text(mrn), Optional.Text(userName));
        long? patientId = null;
        if (chart is not null)
        {
            patientId = (await patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == chart, ct))?.Id;
            if (patientId is null) return new([], false);
        }

        var rows = await accesses.PageAsync(q => q.Where(a => a.OpenedUtc >= start && a.OpenedUtc < end && (patientId == null || a.PatientId == patientId) && (person == null || a.UserName == person)).OrderByDescending(a => a.OpenedUtc), 0, MaxRows + 1, ct);
        var ids = rows.Select(r => r.PatientId).Distinct().ToList();
        var charts = (await patients.ListAsync(p => ids.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var names = (await users.ListAsync(ct)).ToDictionary(u => u.UserName, u => u.DisplayName, StringComparer.OrdinalIgnoreCase);
        return new(rows.Take(MaxRows).Select(r => new ChartAccessDto(r.Id, r.OpenedUtc, r.UserName, names.GetValueOrDefault(r.UserName, r.UserName), r.Workstation, r.PatientId,
            charts[r.PatientId].MedicalRecordNumber, $"{charts[r.PatientId].LastName}, {charts[r.PatientId].FirstName}")).ToList(), rows.Count > MaxRows);
    }

    public async Task<byte[]> PrintAsync(DateOnly from, DateOnly through, string? mrn, string? userName, CancellationToken ct = default)
    {
        var found = await ListAsync(from, through, mrn, userName, ct);
        audit.Record(AuditEventType.Export, nameof(ChartAccess), null, newValue: new { from, through, mrn, userName, Rows = found.Rows.Count });
        await unitOfWork.SaveChangesAsync(ct);
        return renderer.ToPdf($"Chart access, {from:yyyy-MM-dd} to {through:yyyy-MM-dd}", ["Opened", "Person", "Workstation", "MRN", "Patient"],
            found.Rows.Select(r => (IReadOnlyList<string?>)[r.OpenedUtc.FacilityStamp(), $"{r.DisplayName} ({r.UserName})", r.Workstation, r.Mrn, r.PatientName]).ToList(), found.Truncated);
    }
}
