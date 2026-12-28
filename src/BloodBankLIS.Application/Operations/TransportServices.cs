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

public sealed record SaveCoolerRequest(string Code, string? Description, decimal HoldHours, DateOnly? ValidatedThrough, bool IsActive);

public sealed record SendCoolerRequest(string Destination);

public sealed record ReturnCoolerRequest(bool TemperatureAcceptable, string? Comment);

public sealed record CoolerUnitDto(long UnitId, string UnitNumber, long PatientId, string PatientName, IssueStatus Status);

public sealed record CoolerDto(
    long Id, string Code, string? Description, decimal HoldHours, DateOnly? ValidatedThrough, bool IsActive, string? SendProblem,
    long? TripId, string? Destination, DateTime? SentUtc, string? SentBy, DateTime? DueUtc, bool IsOverdue, IReadOnlyList<CoolerUnitDto> Contents);

public sealed record CoolerTripDto(long Id, string CoolerCode, string Destination, DateTime SentUtc, string SentBy, DateTime DueUtc, DateTime? ReturnedUtc, string? ReturnedBy, bool? TemperatureAcceptable, string? Comment);

/// <summary>
/// Where each transport cooler is and when it must be back. The hold time is the one the facility
/// validated. What is inside comes from the cooler named when each unit was issued.
/// </summary>
public sealed class CoolerService(
    IRepository<TransportCooler> coolers, IRepository<CoolerTrip> trips, IRepository<Issue> issues, IRepository<BloodUnit> units, IRepository<Patient> patients,
    IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<CoolerDto>> ListAsync(CancellationToken ct = default)
    {
        var all = await coolers.ListAsync(ct);
        var open = (await trips.ListAsync(t => t.ReturnedUtc == null, ct)).ToDictionary(t => t.CoolerId);
        var codes = all.Select(c => c.Code).ToList();
        var last = (await trips.ListAsync(t => t.ReturnedUtc != null, ct)).GroupBy(t => t.CoolerId).ToDictionary(g => g.Key, g => g.Max(t => t.ReturnedUtc!.Value));
        var issued = await issues.ListAsync(i => i.CoolerId != null && codes.Contains(i.CoolerId), ct);
        var unitIds = issued.Select(i => i.BloodProductId).Distinct().ToList();
        var numbers = (await units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id, u => u.UnitNumber);
        var patientIds = issued.Select(i => i.PatientId).Distinct().ToList();
        var people = (await patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var now = clock.UtcNow;
        return all.OrderBy(c => c.Code).Select(c =>
        {
            var trip = open.GetValueOrDefault(c.Id);
            // Units are usually packed just before the cooler leaves, so everything since its last return belongs to this trip.
            // A cooler that never came back starts from when it was set up, so old free-text codes do not show.
            var since = last.GetValueOrDefault(c.Id, c.CreatedUtc.AddDays(-1));
            var contents = issued.Where(i => string.Equals(i.CoolerId, c.Code, StringComparison.OrdinalIgnoreCase) && i.IssuedUtc > since)
                .Select(i => new CoolerUnitDto(i.BloodProductId, numbers.GetValueOrDefault(i.BloodProductId, "—"), i.PatientId, PatientText.Name(people.GetValueOrDefault(i.PatientId)), i.Status)).ToList();
            return new CoolerDto(c.Id, c.Code, c.Description, c.HoldHours, c.ValidatedThrough, c.IsActive, CoolerRule.SendProblem(c, trip is not null, DateOnly.FromDateTime(now)),
                trip?.Id, trip?.Destination, trip?.SentUtc, trip?.SentBy, trip?.DueUtc, trip?.DueUtc <= now, contents);
        }).ToList();
    }

    public async Task<IReadOnlyList<CoolerTripDto>> HistoryAsync(CancellationToken ct = default)
    {
        var codes = (await coolers.ListAsync(ct)).ToDictionary(c => c.Id, c => c.Code);
        return (await trips.PageAsync(q => q.OrderByDescending(t => t.SentUtc), 0, 100, ct))
            .Select(t => new CoolerTripDto(t.Id, codes.GetValueOrDefault(t.CoolerId, "—"), t.Destination, t.SentUtc, t.SentBy, t.DueUtc, t.ReturnedUtc, t.ReturnedBy, t.TemperatureAcceptable, t.Comment)).ToList();
    }

    public async Task<OperationResult<TransportCooler>> SaveAsync(long? id, SaveCoolerRequest request, CancellationToken ct = default)
    {
        var code = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (code.Length == 0) return OperationResult<TransportCooler>.Fail("Enter the cooler's code.");
        if (request.HoldHours is <= 0 or > 240) return OperationResult<TransportCooler>.Fail("Enter the validated hours, up to 240.");
        if (await coolers.AnyAsync(c => c.Code == code && c.Id != (id ?? 0), ct)) return OperationResult<TransportCooler>.Fail("Another cooler has that code.");
        var row = id is null ? new TransportCooler() : await coolers.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<TransportCooler>.Fail("Cooler not found.");
        if (id is not null && row.Code != code && await trips.AnyAsync(t => t.CoolerId == row.Id, ct)) return OperationResult<TransportCooler>.Fail("This cooler has been used, so its code cannot change. Add a new one.");
        (row.Code, row.Description, row.HoldHours, row.ValidatedThrough, row.IsActive) = (code, Optional.Text(request.Description), request.HoldHours, request.ValidatedThrough, request.IsActive);
        if (id is null) await coolers.AddAsync(row, ct);
        else coolers.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransportCooler>.Ok(row);
    }

    public async Task<OperationResult<CoolerTrip>> SendAsync(long id, SendCoolerRequest request, CancellationToken ct = default)
    {
        var cooler = await coolers.GetByIdAsync(id, ct);
        if (cooler is null) return OperationResult<CoolerTrip>.Fail("Cooler not found.");
        var now = clock.UtcNow;
        if (CoolerRule.SendProblem(cooler, await trips.AnyAsync(t => t.CoolerId == id && t.ReturnedUtc == null, ct), DateOnly.FromDateTime(now)) is { } problem) return OperationResult<CoolerTrip>.Fail(problem);
        if (string.IsNullOrWhiteSpace(request.Destination)) return OperationResult<CoolerTrip>.Fail("Enter where the cooler is going.");
        var trip = new CoolerTrip { CoolerId = id, Destination = request.Destination.Trim(), SentUtc = now, SentBy = currentUser.UserName, DueUtc = CoolerRule.Due(now, cooler.HoldHours) };
        await trips.AddAsync(trip, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CoolerTrip>.Ok(trip);
    }

    public async Task<OperationResult<CoolerTrip>> ReturnAsync(long tripId, ReturnCoolerRequest request, CancellationToken ct = default)
    {
        var trip = await trips.GetByIdAsync(tripId, ct);
        if (trip is null || trip.ReturnedUtc is not null) return OperationResult<CoolerTrip>.Fail("This cooler is not out.");
        if (!request.TemperatureAcceptable && string.IsNullOrWhiteSpace(request.Comment)) return OperationResult<CoolerTrip>.Fail("Say what was found and what was done with the contents.");
        (trip.ReturnedUtc, trip.ReturnedBy, trip.TemperatureAcceptable, trip.Comment) = (clock.UtcNow, currentUser.UserName, request.TemperatureAcceptable, Optional.Text(request.Comment));
        trips.Update(trip);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CoolerTrip>.Ok(trip);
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
