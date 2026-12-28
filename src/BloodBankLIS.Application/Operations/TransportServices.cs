using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Operations;

public sealed record CreatePickupRequest(string Mrn, string RequestedBy, string Destination, long? ProductTypeId, int Quantity, OrderPriority Priority, DateTime? NeededByUtc, string? Comment);

public sealed record PickupDto(
    long Id, long PatientId, string PatientName, string Mrn, string RequestedBy, string Destination, string? ProductName, int Quantity, OrderPriority Priority,
    DateTime RequestedUtc, DateTime? NeededByUtc, bool IsLate, PickupStatus Status, int UnitsReserved, DateTime? ReadyUtc, string? ReadyBy, DateTime? PickedUpUtc, string? PickedUpBy,
    string? Comment, string? CancelReason);

/// <summary>Requests from wards to collect blood. It reserves and issues nothing; the issue desk does that.</summary>
public sealed class PickupRequestService(
    IRepository<BloodPickupRequest> requests, IRepository<Patient> patients, IRepository<ProductType> products, IRepository<Allocation> allocations,
    IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    /// <summary>Open requests with the most urgent first, or the latest closed ones.</summary>
    public async Task<IReadOnlyList<PickupDto>> ListAsync(bool closed, CancellationToken ct = default)
    {
        var rows = closed
            ? await requests.PageAsync(q => q.Where(r => r.Status == PickupStatus.PickedUp || r.Status == PickupStatus.Cancelled).OrderByDescending(r => r.RequestedUtc), 0, 100, ct)
            : await requests.ListAsync(r => r.Status == PickupStatus.Waiting || r.Status == PickupStatus.Ready, ct);
        var ids = rows.Select(r => r.PatientId).Distinct().ToList();
        var people = (await patients.ListAsync(p => ids.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var names = (await products.ListAsync(ct)).ToDictionary(p => p.Id, p => p.Name);
        var reserved = (await allocations.ListAsync(a => ids.Contains(a.PatientId) && a.Status == AllocationStatus.Reserved, ct)).GroupBy(a => a.PatientId).ToDictionary(g => g.Key, g => g.Count());
        var now = clock.UtcNow;
        var mapped = rows.Select(r => new PickupDto(
            r.Id, r.PatientId, PatientText.Name(people.GetValueOrDefault(r.PatientId)), people.GetValueOrDefault(r.PatientId)?.MedicalRecordNumber ?? "—", r.RequestedBy, r.Destination,
            r.ProductTypeId is long p ? names.GetValueOrDefault(p) : null, r.Quantity, r.Priority, r.RequestedUtc, r.NeededByUtc,
            r.Status is PickupStatus.Waiting or PickupStatus.Ready && r.NeededByUtc <= now, r.Status, reserved.GetValueOrDefault(r.PatientId), r.ReadyUtc, r.ReadyBy, r.PickedUpUtc, r.PickedUpBy, r.Comment, r.CancelReason));
        return closed
            ? mapped.ToList()
            : mapped.OrderByDescending(r => TurnaroundRule.IsRush(r.Priority)).ThenBy(r => r.NeededByUtc ?? r.RequestedUtc).ToList();
    }

    public async Task<OperationResult<BloodPickupRequest>> CreateAsync(CreatePickupRequest request, CancellationToken ct = default)
    {
        var mrn = request.Mrn?.Trim() ?? string.Empty;
        var patient = mrn.Length == 0 ? null : await patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
        if (patient is null) return OperationResult<BloodPickupRequest>.Fail("No patient has that MRN.");
        if (patient.Status == PatientStatus.Merged) return OperationResult<BloodPickupRequest>.Fail("That record was merged. Use the patient's current MRN.");
        if (string.IsNullOrWhiteSpace(request.RequestedBy) || string.IsNullOrWhiteSpace(request.Destination)) return OperationResult<BloodPickupRequest>.Fail("Enter who is asking and where the blood goes.");
        if (request.Quantity is < 1 or > 100) return OperationResult<BloodPickupRequest>.Fail("Ask for 1 to 100 units.");
        if (request.ProductTypeId is long product && await products.GetByIdAsync(product, ct) is null) return OperationResult<BloodPickupRequest>.Fail("Product not found.");
        var row = new BloodPickupRequest
        {
            PatientId = patient.Id, RequestedBy = request.RequestedBy.Trim(), Destination = request.Destination.Trim(), ProductTypeId = request.ProductTypeId, Quantity = request.Quantity,
            Priority = request.Priority, RequestedUtc = clock.UtcNow, NeededByUtc = request.NeededByUtc, Comment = Optional.Text(request.Comment)
        };
        await requests.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<BloodPickupRequest>.Ok(row);
    }

    /// <param name="text">Who collected it, or why it was cancelled.</param>
    public async Task<OperationResult<BloodPickupRequest>> MoveAsync(long id, PickupStatus to, string? text, CancellationToken ct = default)
    {
        var row = await requests.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<BloodPickupRequest>.Fail("Request not found.");
        if (row.Status is PickupStatus.PickedUp or PickupStatus.Cancelled) return OperationResult<BloodPickupRequest>.Fail("This request is already closed.");
        var note = Optional.Text(text);
        switch (to)
        {
            case PickupStatus.Ready:
                (row.ReadyUtc, row.ReadyBy) = (clock.UtcNow, currentUser.UserName);
                break;
            case PickupStatus.PickedUp when note is null:
                return OperationResult<BloodPickupRequest>.Fail("Enter who collected the blood.");
            case PickupStatus.PickedUp:
                (row.PickedUpUtc, row.PickedUpBy) = (clock.UtcNow, note);
                break;
            case PickupStatus.Cancelled when note is null:
                return OperationResult<BloodPickupRequest>.Fail("Give a reason.");
            case PickupStatus.Cancelled:
                row.CancelReason = note;
                break;
            default:
                (row.ReadyUtc, row.ReadyBy) = (null, null);
                break;
        }

        row.Status = to;
        requests.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<BloodPickupRequest>.Ok(row);
    }
}

public sealed record RecordVitalsRequest(VitalStage Stage, DateTime MeasuredUtc, decimal? TemperatureC, int? Pulse, int? Systolic, int? Diastolic, int? Respirations, int? OxygenSaturation, string? Comment);

/// <param name="TemperatureChange">Difference from the last reading taken before the transfusion.</param>
public sealed record VitalsDto(
    long Id, VitalStage Stage, DateTime MeasuredUtc, decimal? TemperatureC, decimal? TemperatureChange, int? Pulse, int? Systolic, int? Diastolic, int? Respirations, int? OxygenSaturation,
    string? Comment, string RecordedBy, bool IsVoided, string? VoidReason);

public sealed class TransfusionVitalsService(IRepository<TransfusionVital> vitals, IRepository<Issue> issues, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<VitalsDto>> ListAsync(long issueId, CancellationToken ct = default)
    {
        var rows = (await vitals.ListAsync(v => v.IssueId == issueId, ct)).OrderBy(v => v.MeasuredUtc).ThenBy(v => v.Id).ToList();
        var before = rows.LastOrDefault(v => v is { Stage: VitalStage.Before, VoidedUtc: null, TemperatureC: not null })?.TemperatureC;
        return rows.Select(v => new VitalsDto(v.Id, v.Stage, v.MeasuredUtc, v.TemperatureC, v.Stage == VitalStage.Before || v.VoidedUtc is not null ? null : v.TemperatureC - before,
            v.Pulse, v.Systolic, v.Diastolic, v.Respirations, v.OxygenSaturation, v.Comment, v.RecordedBy, v.VoidedUtc is not null, v.VoidReason)).ToList();
    }

    public async Task<OperationResult<TransfusionVital>> RecordAsync(long issueId, RecordVitalsRequest r, CancellationToken ct = default)
    {
        var issue = await issues.GetByIdAsync(issueId, ct);
        if (issue is null) return OperationResult<TransfusionVital>.Fail("Issue not found.");
        if (issue.Status == IssueStatus.Returned) return OperationResult<TransfusionVital>.Fail("This unit was returned.");
        if (VitalSignsRule.Problem(r.TemperatureC, r.Pulse, r.Systolic, r.Diastolic, r.Respirations, r.OxygenSaturation) is { } problem) return OperationResult<TransfusionVital>.Fail(problem);
        if (r.MeasuredUtc > clock.UtcNow.AddMinutes(5)) return OperationResult<TransfusionVital>.Fail("The time is in the future.");
        var row = new TransfusionVital
        {
            IssueId = issueId, PatientId = issue.PatientId, Stage = r.Stage, MeasuredUtc = r.MeasuredUtc, TemperatureC = r.TemperatureC, Pulse = r.Pulse, Systolic = r.Systolic, Diastolic = r.Diastolic,
            Respirations = r.Respirations, OxygenSaturation = r.OxygenSaturation, Comment = Optional.Text(r.Comment), RecordedBy = currentUser.UserName
        };
        await vitals.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransfusionVital>.Ok(row);
    }

    public async Task<OperationResult<TransfusionVital>> VoidAsync(long issueId, long id, string? reason, CancellationToken ct = default)
    {
        var row = await vitals.GetByIdAsync(id, ct);
        if (row is null || row.IssueId != issueId || row.VoidedUtc is not null) return OperationResult<TransfusionVital>.Fail("Reading not found.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult<TransfusionVital>.Fail("Give a reason.");
        (row.VoidedUtc, row.VoidedBy, row.VoidReason) = (clock.UtcNow, currentUser.UserName, reason.Trim());
        vitals.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransfusionVital>.Ok(row);
    }
}
