using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Bench;

public sealed record CreateSendOutRequest(string AccessionNumber, string LaboratoryName, string TestsRequested, DateTime SentUtc, DateTime DueUtc, string? TrackingNumber);

public sealed record SendOutArrivedRequest(DateTime ArrivedUtc, string? ReferenceNumber);

public sealed record SendOutResultRequest(string ResultText, string? ReferenceNumber);

public sealed record SendOutDto(
    long Id, long PatientId, string PatientName, string Mrn, string AccessionNumber, string LaboratoryName, string TestsRequested,
    SendOutStatus Status, DateTime SentUtc, string SentBy, DateTime DueUtc, bool IsOverdue, DateTime? ArrivedUtc,
    string? TrackingNumber, string? ReferenceNumber, DateTime? ResultedUtc, string? ResultText, string? ResultRecordedBy, string? CancelReason);

/// <summary>
/// Follows specimens sent to a reference laboratory. A recorded report stays here as text; it does
/// not change the patient's blood type, antibodies or results.
/// </summary>
public sealed class ReferenceSendOutService
{
    private readonly IRepository<ReferenceSendOut> _sendOuts;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<Patient> _patients;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public ReferenceSendOutService(
        IRepository<ReferenceSendOut> sendOuts, IRepository<Specimen> specimens, IRepository<Patient> patients,
        IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _sendOuts = sendOuts;
        _specimens = specimens;
        _patients = patients;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>Open send-outs by due date, or closed ones newest first.</summary>
    public async Task<PagedResult<SendOutDto>> ListAsync(bool open, long? patientId, int skip, int take, CancellationToken ct = default)
    {
        (skip, take) = PagedResult<SendOutDto>.Clamp(skip, take);
        IQueryable<ReferenceSendOut> Filter(IQueryable<ReferenceSendOut> q)
        {
            q = open ? q.Where(s => s.Status == SendOutStatus.Sent) : q.Where(s => s.Status != SendOutStatus.Sent);
            return patientId is long id ? q.Where(s => s.PatientId == id) : q;
        }

        var total = await _sendOuts.CountAsync(Filter, ct);
        var rows = await _sendOuts.PageAsync(
            q => open ? Filter(q).OrderBy(s => s.DueUtc).ThenBy(s => s.Id) : Filter(q).OrderByDescending(s => s.SentUtc).ThenByDescending(s => s.Id),
            skip, take, ct);
        return new(await MapAsync(rows, ct), total, skip, take);
    }

    public async Task<IReadOnlyList<SendOutDto>> ListOverdueAsync(CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        return await MapAsync(await _sendOuts.ListAsync(s => s.Status == SendOutStatus.Sent && s.DueUtc <= now, ct), ct);
    }

    public async Task<OperationResult<ReferenceSendOut>> CreateAsync(CreateSendOutRequest request, CancellationToken ct = default)
    {
        var accession = request.AccessionNumber?.Trim() ?? string.Empty;
        var specimen = accession.Length == 0 ? null : await _specimens.FirstOrDefaultAsync(s => s.AccessionNumber == accession, ct);
        if (specimen is null) return OperationResult<ReferenceSendOut>.Fail("Specimen not found.");
        if (specimen.Status != SpecimenStatus.Accepted) return OperationResult<ReferenceSendOut>.Fail($"Specimen {specimen.AccessionNumber} is {specimen.Status}. Only an accepted specimen can be sent out.");
        if (string.IsNullOrWhiteSpace(request.LaboratoryName)) return OperationResult<ReferenceSendOut>.Fail("Enter the reference laboratory.");
        if (string.IsNullOrWhiteSpace(request.TestsRequested)) return OperationResult<ReferenceSendOut>.Fail("Enter the tests requested.");
        if (request.DueUtc <= request.SentUtc) return OperationResult<ReferenceSendOut>.Fail("The due time must be after the time sent.");

        var row = new ReferenceSendOut
        {
            PatientId = specimen.PatientId,
            SpecimenId = specimen.Id,
            LaboratoryName = request.LaboratoryName.Trim(),
            TestsRequested = request.TestsRequested.Trim(),
            SentUtc = request.SentUtc,
            SentBy = _currentUser.UserName,
            DueUtc = request.DueUtc,
            TrackingNumber = Clean(request.TrackingNumber)
        };
        await _sendOuts.AddAsync(row, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ReferenceSendOut>.Ok(row);
    }

    public Task<OperationResult<ReferenceSendOut>> MarkArrivedAsync(long id, SendOutArrivedRequest request, CancellationToken ct = default) =>
        ChangeAsync(id, row =>
        {
            if (request.ArrivedUtc < row.SentUtc) return "It cannot arrive before it was sent.";
            row.ArrivedUtc = request.ArrivedUtc;
            row.ReferenceNumber = Clean(request.ReferenceNumber) ?? row.ReferenceNumber;
            return null;
        }, ct);

    public Task<OperationResult<ReferenceSendOut>> RecordResultAsync(long id, SendOutResultRequest request, CancellationToken ct = default) =>
        ChangeAsync(id, row =>
        {
            if (string.IsNullOrWhiteSpace(request.ResultText)) return "Enter what the report says.";
            row.Status = SendOutStatus.Resulted;
            row.ResultText = request.ResultText.Trim();
            row.ReferenceNumber = Clean(request.ReferenceNumber) ?? row.ReferenceNumber;
            (row.ResultedUtc, row.ResultRecordedBy) = (_clock.UtcNow, _currentUser.UserName);
            return null;
        }, ct);

    public Task<OperationResult<ReferenceSendOut>> CancelAsync(long id, string? reason, CancellationToken ct = default) =>
        ChangeAsync(id, row =>
        {
            if (string.IsNullOrWhiteSpace(reason)) return "Enter a reason.";
            (row.Status, row.CancelReason) = (SendOutStatus.Cancelled, reason.Trim());
            return null;
        }, ct);

    private async Task<OperationResult<ReferenceSendOut>> ChangeAsync(long id, Func<ReferenceSendOut, string?> change, CancellationToken ct)
    {
        var row = await _sendOuts.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<ReferenceSendOut>.Fail("Send-out not found.");
        if (row.Status != SendOutStatus.Sent) return OperationResult<ReferenceSendOut>.Fail($"This send-out is already {row.Status.ToString().ToLowerInvariant()}.");
        if (change(row) is { } problem) return OperationResult<ReferenceSendOut>.Fail(problem);
        _sendOuts.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ReferenceSendOut>.Ok(row);
    }

    private async Task<IReadOnlyList<SendOutDto>> MapAsync(IReadOnlyList<ReferenceSendOut> rows, CancellationToken ct)
    {
        var patientIds = rows.Select(r => r.PatientId).Distinct().ToList();
        var specimenIds = rows.Select(r => r.SpecimenId).Distinct().ToList();
        var patients = (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var specimens = (await _specimens.ListAsync(s => specimenIds.Contains(s.Id), ct)).ToDictionary(s => s.Id);
        var now = _clock.UtcNow;
        return rows.Select(r => new SendOutDto(
            r.Id, r.PatientId, PatientText.Name(patients.GetValueOrDefault(r.PatientId)), patients.GetValueOrDefault(r.PatientId)?.MedicalRecordNumber ?? "\u2014",
            specimens.GetValueOrDefault(r.SpecimenId)?.AccessionNumber ?? "\u2014", r.LaboratoryName, r.TestsRequested, r.Status, r.SentUtc, r.SentBy,
            r.DueUtc, r.Status == SendOutStatus.Sent && r.DueUtc <= now, r.ArrivedUtc, r.TrackingNumber, r.ReferenceNumber,
            r.ResultedUtc, r.ResultText, r.ResultRecordedBy, r.CancelReason)).ToList();
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}

internal static class PatientText
{
    public static string Name(Patient? patient) => patient is null ? "\u2014" : $"{patient.LastName}, {patient.FirstName}";
}
