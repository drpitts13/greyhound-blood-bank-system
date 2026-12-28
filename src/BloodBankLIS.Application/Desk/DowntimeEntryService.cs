using System.Text.Json;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Desk;

public sealed record OpenOutageRequest(string Description, DateTime StartedUtc, DateTime? EndedUtc = null, int? FormsUsed = null);

public sealed record CloseOutageRequest(string? Comment);

public sealed record OutageDto(long Id, string Description, DateTime StartedUtc, DateTime? EndedUtc, int? FormsUsed, string OpenedBy, int FormsEntered, int Waiting, int Unchecked, IReadOnlyList<string> OpenPoints, DateTime? ClosedUtc, string? ClosedBy, string? CloseComment);

/// <summary>One line of a paper form, as written.</summary>
public sealed record SaveDowntimeEntryRequest(
    string FormNumber, DowntimeEntryKind Kind, DateTime OccurredUtc, string UnitNumber, string PerformedBy, ComponentScanVerificationRequest? Scan = null,
    string? Mrn = null, string? DateOfBirth = null, string? SecondVerifier = null, string? Location = null, string? Comment = null,
    IssueType IssueType = IssueType.Standard, string? OverrideReason = null, string? AuthorizedBy = null,
    string? ReturnReason = null, bool TemperatureAcceptable = false, bool SealAcceptable = false, bool AppearanceAcceptable = false,
    TransfusionDisposition Disposition = TransfusionDisposition.Completed, DateTime? StopUtc = null, decimal? VolumeTransfused = null, bool ReactionSuspected = false);

public sealed record DowntimeEntryDto(long Id, long OutageId, DowntimeEntryStatus Status, SaveDowntimeEntryRequest Paper, string EnteredBy, DateTime EnteredUtc, string? Problem, DateTime? FiledUtc, long? IssueId, string? CheckedBy, DateTime? CheckedUtc, string? SetAsideReason);

/// <summary>
/// Files what was done on paper during an outage. Each form goes through the same issue, return, and
/// transfusion checks as live work, judged at the time on the form. A refusal is kept with the entry, so
/// nothing done on paper is lost and nothing unsafe is hidden.
/// </summary>
public sealed class DowntimeEntryService(
    IRepository<DowntimeEpisode> outages, IRepository<DowntimeEntry> entries, IRepository<BloodUnit> units, IRepository<Issue> issues, IRepository<Patient> patients,
    IssuingService issuing, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private const string NotOpen = "Open outage not found.";

    public async Task<IReadOnlyList<OutageDto>> ListAsync(CancellationToken ct = default)
    {
        var rows = (await outages.ListAsync(ct)).OrderBy(o => o.ClosedUtc is not null).ThenByDescending(o => o.StartedUtc).Take(50).ToList();
        var ids = rows.Select(o => o.Id).ToList();
        var lines = (await entries.ListAsync(e => ids.Contains(e.OutageId), ct)).ToLookup(e => e.OutageId);
        return rows.Select(o => Map(o, lines[o.Id].ToList())).ToList();
    }

    public async Task<OperationResult<DowntimeEpisode>> SaveOutageAsync(long? id, OpenOutageRequest request, CancellationToken ct = default)
    {
        if (request.FormsUsed < 0) return OperationResult<DowntimeEpisode>.Fail("The number of forms cannot be negative.");
        var others = await outages.ListAsync(o => o.Id != (id ?? 0), ct);
        if (DowntimeEpisodeRule.Validate(request.StartedUtc, request.EndedUtc, request.Description, clock.UtcNow, others) is { Count: > 0 } stops)
        {
            return OperationResult<DowntimeEpisode>.Fail(string.Join(" ", stops.Select(r => r.Message)));
        }

        DowntimeEpisode row;
        if (id is long existing)
        {
            if (await outages.GetByIdAsync(existing, ct) is not { ClosedUtc: null } found) return OperationResult<DowntimeEpisode>.Fail(NotOpen);
            if (await entries.AnyAsync(e => e.OutageId == existing && (e.OccurredUtc < request.StartedUtc || (request.EndedUtc != null && e.OccurredUtc > request.EndedUtc)), ct))
            {
                return OperationResult<DowntimeEpisode>.Fail("A form already entered falls outside those times.");
            }

            row = found;
            outages.Update(row);
        }
        else
        {
            row = new DowntimeEpisode { CreatedUtc = clock.UtcNow, CreatedBy = user.UserName };
            await outages.AddAsync(row, ct);
        }

        if (request.EndedUtc != row.EndedUtc) row.EndedBy = request.EndedUtc is null ? null : user.UserName;
        (row.Description, row.StartedUtc, row.EndedUtc, row.FormsUsed) = (request.Description.Trim(), request.StartedUtc, request.EndedUtc, request.FormsUsed);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DowntimeEpisode>.Ok(row);
    }

    /// <summary>Unfiled and unchecked entries always stop it. A difference in the number of forms needs a comment.</summary>
    public async Task<OperationResult<DowntimeEpisode>> CloseAsync(long id, string? comment, CancellationToken ct = default)
    {
        if (await outages.GetByIdAsync(id, ct) is not { ClosedUtc: null } row) return OperationResult<DowntimeEpisode>.Fail(NotOpen);
        var lines = await entries.ListAsync(e => e.OutageId == id, ct);
        var points = DowntimeEntryRule.OpenPoints(row, lines);
        var formsDiffer = row.FormsUsed is { } used && used != DowntimeEntryRule.FormsEntered(lines);
        var why = Optional.Text(comment);
        if (points.Count > (formsDiffer && why is not null ? 1 : 0)) return OperationResult<DowntimeEpisode>.Fail(string.Join(" ", points) + (formsDiffer && points.Count == 1 ? " Explain the difference to close it." : ""));
        (row.ClosedUtc, row.ClosedBy, row.CloseComment) = (clock.UtcNow, user.UserName, why);
        outages.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DowntimeEpisode>.Ok(row);
    }

    public async Task<IReadOnlyList<DowntimeEntryDto>> EntriesAsync(long outageId, CancellationToken ct = default) =>
        (await entries.ListAsync(e => e.OutageId == outageId, ct)).OrderBy(e => e.Status).ThenBy(e => e.OccurredUtc).Select(Map).ToList();

    /// <summary>Keeps the form, then tries to file it. Succeeds when the form is kept, even if it could not be filed.</summary>
    public async Task<OperationResult<DowntimeEntry>> SaveAsync(long outageId, long? id, SaveDowntimeEntryRequest request, CancellationToken ct = default)
    {
        if (await outages.GetByIdAsync(outageId, ct) is not { } outage) return OperationResult<DowntimeEntry>.Fail(NotOpen);
        var row = id is long existing ? await entries.GetByIdAsync(existing, ct) : new DowntimeEntry { OutageId = outageId };
        if (row is null || row.OutageId != outageId || row.Status != DowntimeEntryStatus.Waiting) return OperationResult<DowntimeEntry>.Fail("Only an entry that is not filed yet can be changed.");

        var draft = Fill(new DowntimeEntry(), request);
        if (DowntimeEntryRule.Problem(draft, outage, clock.UtcNow) is { } problem) return OperationResult<DowntimeEntry>.Fail(problem);
        if (await entries.AnyAsync(e => e.Id != row.Id && e.OutageId == outageId && e.Status != DowntimeEntryStatus.SetAside && e.FormNumber == draft.FormNumber && e.Kind == draft.Kind && e.UnitNumber == draft.UnitNumber && e.OccurredUtc == draft.OccurredUtc, ct))
        {
            return OperationResult<DowntimeEntry>.Fail("This line of the form is already entered.");
        }

        Fill(row, request);
        (row.EnteredBy, row.EnteredUtc) = (user.UserName, clock.UtcNow);
        if (row.Id == 0) await entries.AddAsync(row, ct);
        else entries.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return await FileAsync(row.Id, ct);
    }

    /// <summary>Tries again after the reason for a refusal was dealt with, such as a crossmatch now on file.</summary>
    public async Task<OperationResult<DowntimeEntry>> FileAsync(long id, CancellationToken ct = default)
    {
        if (await entries.GetByIdAsync(id, ct) is not { Status: DowntimeEntryStatus.Waiting } row) return OperationResult<DowntimeEntry>.Fail("Entry not found, or already filed.");
        if (await outages.GetByIdAsync(row.OutageId, ct) is not { ClosedUtc: null }) return OperationResult<DowntimeEntry>.Fail(NotOpen);
        var (issueId, problem) = row.Kind switch
        {
            DowntimeEntryKind.Issue => await IssueAsync(row, ct),
            DowntimeEntryKind.Return => await ReturnAsync(row, ct),
            _ => await TransfuseAsync(row, ct)
        };
        row.Problem = problem is { Length: > 1000 } ? problem[..1000] : problem;
        if (problem is null) (row.Status, row.FiledUtc, row.IssueId) = (DowntimeEntryStatus.Filed, clock.UtcNow, issueId);
        entries.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DowntimeEntry>.Ok(row);
    }

    public async Task<OperationResult<DowntimeEntry>> CheckAsync(long id, CancellationToken ct = default)
    {
        if (await entries.GetByIdAsync(id, ct) is not { Status: DowntimeEntryStatus.Filed, CheckedUtc: null } row) return OperationResult<DowntimeEntry>.Fail("Filed entry not found, or already checked.");
        if (string.Equals(row.EnteredBy, user.UserName, StringComparison.OrdinalIgnoreCase)) return OperationResult<DowntimeEntry>.Fail("Someone other than the person who entered it must check it against the paper.");
        (row.CheckedBy, row.CheckedUtc) = (user.UserName, clock.UtcNow);
        entries.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DowntimeEntry>.Ok(row);
    }

    public async Task<OperationResult<DowntimeEntry>> SetAsideAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<DowntimeEntry>.Fail("A reason is required.");
        if (await entries.GetByIdAsync(id, ct) is not { Status: DowntimeEntryStatus.Waiting } row) return OperationResult<DowntimeEntry>.Fail("Only an entry that is not filed yet can be set aside.");
        (row.Status, row.SetAsideReason, row.Problem) = (DowntimeEntryStatus.SetAside, why, null);
        entries.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DowntimeEntry>.Ok(row);
    }

    private async Task<(long?, string?)> IssueAsync(DowntimeEntry e, CancellationToken ct)
    {
        var (unit, problem) = await FindUnitAsync(e, ct);
        if (unit is null) return (null, problem);
        if (await FindPatientAsync(e.Mrn!, ct) is not { } patient) return (null, "No active patient has that medical record number.");
        var result = await issuing.IssueUnitAsync(new IssueUnitRequest(unit.Id, patient.Id,
            PatientIdentifier1Value: e.Mrn, PatientIdentifier2Value: e.DateOfBirth, IssuedToLocation: e.Location, IssueType: e.IssueType,
            VisualInspectionAcceptable: e.AppearanceAcceptable, SecondVerifier: e.SecondVerifier, OverrideReason: e.OverrideReason, AuthorizedBy: e.AuthorizedBy,
            IssuedUtc: e.OccurredUtc, Comment: Note(e), LateEntryReason: Note(e), BackEntryDin: e.UnitNumber, VerifiedScan: Scan(e), Appearance: e.AppearanceAcceptable ? UnitAppearance.Acceptable : UnitAppearance.OtherDefect), ct, e.OccurredUtc);
        return (result.Value?.Id, result.Succeeded ? null : Why(result.Error, result.Evaluation));
    }

    private async Task<(long?, string?)> ReturnAsync(DowntimeEntry e, CancellationToken ct)
    {
        var (issue, problem) = await FindIssueAsync(e, ct);
        if (issue is null) return (null, problem);
        var result = await issuing.ReturnUnitAsync(issue.Id, new ReturnUnitRequest($"{e.ReturnReason} ({Note(e)})", e.TemperatureAcceptable, e.SealAcceptable, e.AppearanceAcceptable,
            // Anything that does not pass on paper never goes back to stock.
            Destination: e is { TemperatureAcceptable: true, SealAcceptable: true, AppearanceAcceptable: true } ? null : UnitStatus.Quarantine), ct, e.OccurredUtc);
        return (issue.Id, result.Succeeded ? null : Why(result.Error, result.Evaluation));
    }

    private async Task<(long?, string?)> TransfuseAsync(DowntimeEntry e, CancellationToken ct)
    {
        var (issue, problem) = await FindIssueAsync(e, ct);
        if (issue is null) return (null, problem);
        var result = await issuing.DocumentTransfusionAsync(issue.Id, new DocumentTransfusionRequest(e.Disposition, e.OccurredUtc, e.StopUtc, e.VolumeTransfused, e.PerformedBy, e.ReactionSuspected,
            Scan(e), e.SecondVerifier, e.Location, UnitIdentificationMethod: $"Downtime form {e.FormNumber}", PatientIdentifier1Value: e.Mrn, PatientIdentifier2Value: e.DateOfBirth, BackEntryDin: Scan(e) is null ? e.UnitNumber : null), ct, e.OccurredUtc);
        return (issue.Id, result.Succeeded ? null : Why(result.Error, result.Evaluation));
    }

    private async Task<(BloodUnit?, string?)> FindUnitAsync(DowntimeEntry e, CancellationToken ct)
    {
        var found = await units.ListAsync(u => u.UnitNumber == e.UnitNumber, ct);
        if (found.Count > 1 && Scan(e) is { } scan) found = found.Where(u => u.ProductCodeData == scan.ProductCodeData).ToList();
        return found.Count switch
        {
            1 => (found[0], null),
            0 => (null, "No unit has that number. Receive it first, or correct the number."),
            _ => (null, "More than one product has that unit number. Scan the product code from the form.")
        };
    }

    private async Task<(Issue?, string?)> FindIssueAsync(DowntimeEntry e, CancellationToken ct)
    {
        var (unit, problem) = await FindUnitAsync(e, ct);
        if (unit is null) return (null, problem);
        var open = (await issues.ListAsync(i => i.BloodProductId == unit.Id && i.Status == IssueStatus.Issued, ct)).OrderByDescending(i => i.IssuedUtc).FirstOrDefault();
        return open is null ? (null, "This unit is not on record as issued. File its issue first.")
            : open.IssuedUtc > e.OccurredUtc ? (null, "The time on the form is before the unit was issued.")
            : (open, null);
    }

    private async Task<Patient?> FindPatientAsync(string mrn, CancellationToken ct)
    {
        var patient = await patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
        return patient is not null && PatientMergeRule.EvaluateClinicalUse(patient.Status).Severity != RuleSeverity.HardStop ? patient : null;
    }

    private static string Why(string? error, RuleEvaluation? evaluation) => error
        ?? string.Join(" ", (evaluation!.IsHardStopped ? evaluation.HardStops : evaluation.Warnings).Select(r => r.Message).Distinct());

    private static string Note(DowntimeEntry e) => $"Downtime form {e.FormNumber}, done on paper by {e.PerformedBy}" + (e.Comment is null ? "" : $". {e.Comment}");

    private static ComponentScanVerificationRequest? Scan(DowntimeEntry e) => e.ScanJson is null ? null : JsonSerializer.Deserialize<ComponentScanVerificationRequest>(e.ScanJson);

    private static DowntimeEntry Fill(DowntimeEntry e, SaveDowntimeEntryRequest r)
    {
        (e.FormNumber, e.Kind, e.OccurredUtc, e.UnitNumber, e.PerformedBy) = (Optional.Text(r.FormNumber) ?? "", r.Kind, r.OccurredUtc, Optional.Text(r.UnitNumber) ?? "", Optional.Text(r.PerformedBy) ?? "");
        (e.ScanJson, e.Mrn, e.DateOfBirth, e.SecondVerifier, e.Location, e.Comment) = (r.Scan is null ? null : JsonSerializer.Serialize(r.Scan), Optional.Text(r.Mrn), Optional.Text(r.DateOfBirth), Optional.Text(r.SecondVerifier), Optional.Text(r.Location), Optional.Text(r.Comment));
        (e.IssueType, e.OverrideReason, e.AuthorizedBy) = (r.IssueType, Optional.Text(r.OverrideReason), Optional.Text(r.AuthorizedBy));
        (e.ReturnReason, e.TemperatureAcceptable, e.SealAcceptable, e.AppearanceAcceptable) = (Optional.Text(r.ReturnReason), r.TemperatureAcceptable, r.SealAcceptable, r.AppearanceAcceptable);
        (e.Disposition, e.StopUtc, e.VolumeTransfused, e.ReactionSuspected) = (r.Disposition, r.StopUtc, r.VolumeTransfused, r.ReactionSuspected);
        return e;
    }

    private static DowntimeEntryDto Map(DowntimeEntry e) => new(e.Id, e.OutageId, e.Status,
        new SaveDowntimeEntryRequest(e.FormNumber, e.Kind, e.OccurredUtc, e.UnitNumber, e.PerformedBy, Scan(e), e.Mrn, e.DateOfBirth, e.SecondVerifier, e.Location, e.Comment,
            e.IssueType, e.OverrideReason, e.AuthorizedBy, e.ReturnReason, e.TemperatureAcceptable, e.SealAcceptable, e.AppearanceAcceptable, e.Disposition, e.StopUtc, e.VolumeTransfused, e.ReactionSuspected),
        e.EnteredBy, e.EnteredUtc, e.Problem, e.FiledUtc, e.IssueId, e.CheckedBy, e.CheckedUtc, e.SetAsideReason);

    private static OutageDto Map(DowntimeEpisode o, IReadOnlyCollection<DowntimeEntry> lines) => new(o.Id, o.Description, o.StartedUtc, o.EndedUtc, o.FormsUsed, o.CreatedBy,
        DowntimeEntryRule.FormsEntered(lines), lines.Count(e => e.Status == DowntimeEntryStatus.Waiting), lines.Count(e => e.Status == DowntimeEntryStatus.Filed && e.CheckedUtc is null),
        o.ClosedUtc is null ? DowntimeEntryRule.OpenPoints(o, lines) : [], o.ClosedUtc, o.ClosedBy, o.CloseComment);
}
