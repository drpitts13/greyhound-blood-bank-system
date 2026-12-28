using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Compliance;

public sealed record DowntimeReconciliationSnapshot(
    DateTime GeneratedUtc,
    int UnresolvedInterfaceErrors,
    int PendingOutboundHl7,
    int OpenIssues,
    int PendingRetrospectiveCrossmatches,
    int HashedAuditRows,
    int UnhashedAuditRows,
    string AuditChainCode,
    string AuditChainMessage,
    // OCD-054: paper issues entered after downtime whose transfusion (and ward receipt) are still to be entered.
    int BackEntriesAwaitingTransfusion = 0,
    int BackEntriesAwaitingWardReceipt = 0,
    // Failed instrument messages not yet replayed successfully or resolved: results that did not file.
    int OpenInstrumentFailures = 0,
    // Results entered (often from paper) and waiting for a second person to verify; of these, due before the specimen expires.
    int ResultsAwaitingVerification = 0,
    int ResultsVerifyBeforeExpiry = 0,
    // Reservations past their end time, still holding a unit for a patient.
    int ReservationsLapsed = 0,
    // Paper forms not filed yet, or filed and not checked by a second person.
    int PaperFormsOpen = 0);

/// <summary>
/// Aggregates existing queues for post-downtime review. Does not file paper
/// records (see DowntimeEntryService), invent a facility SOP, or purge data.
/// </summary>
public sealed class DowntimeReconciliationService
{
    private readonly IRepository<InterfaceErrorQueueItem> _errors;
    private readonly IRepository<Hl7MessageLog> _hl7;
    private readonly IRepository<Issue> _issues;
    private readonly IAuditQuery _audit;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IPermissionEvaluator? _permissions;
    private readonly IRepository<DowntimeEntry>? _paper;
    private readonly IRepository<InstrumentMessageLog>? _instrumentMessages;
    private readonly TestWorklistService? _tests;
    private readonly IssuingService? _issuing;

    public DowntimeReconciliationService(
        IRepository<InterfaceErrorQueueItem> errors,
        IRepository<Hl7MessageLog> hl7,
        IRepository<Issue> issues,
        IAuditQuery audit,
        IClock clock,
        ICurrentUser currentUser,
        IPermissionEvaluator? permissions = null,
        IRepository<DowntimeEntry>? paper = null,
        IRepository<InstrumentMessageLog>? instrumentMessages = null,
        TestWorklistService? tests = null,
        IssuingService? issuing = null)
    {
        _tests = tests;
        _issuing = issuing;
        _instrumentMessages = instrumentMessages;
        _errors = errors;
        _hl7 = hl7;
        _issues = issues;
        _audit = audit;
        _clock = clock;
        _currentUser = currentUser;
        _permissions = permissions;
        _paper = paper;
    }

    public async Task<EvaluationResult<DowntimeReconciliationSnapshot>> GetSnapshotAsync(
        CancellationToken ct = default)
    {
        if (_permissions is not null)
        {
            var allowed = await _permissions.HasPermissionAsync(
                _currentUser.UserName, PermissionCodes.AuditRead, ct);
            var auth = DowntimeReconciliationAuthorizationRule.Evaluate(allowed);
            if (auth.Severity == RuleSeverity.HardStop)
            {
                return EvaluationResult<DowntimeReconciliationSnapshot>.Blocked(new RuleEvaluation([auth]));
            }
        }

        var errors = await _errors.ListAsync(e => !e.Resolved, ct);
        var outbound = await _hl7.ListAsync(
            m => m.Direction == Hl7Direction.Outbound
                && (m.Status == Hl7MessageStatus.Received
                    || m.Status == Hl7MessageStatus.Errored
                    || m.Status == Hl7MessageStatus.Sending
                    || m.Status == Hl7MessageStatus.Nacked),
            ct);
        var openIssues = await _issues.ListAsync(i => i.Status == IssueStatus.Issued, ct);
        var openBackEntries = openIssues.Where(i => i.DowntimeBackEntry).ToList();
        // Pass 183: counted as the Retrospective board lists them; a returned unit's issue is not pending (the snapshot
        // read 3 beside the board's 2 because a returned issue was counted).
        var retro = await _issues.ListAsync(
            i => i.TestsIncompleteAtIssue
                 && i.CrossmatchStatus != CrossmatchClinicalStatus.Compatible
                 && i.RetrospectiveCrossmatchCompletedUtc == null
                 && i.Status != IssueStatus.Returned,
            ct);
        var instrumentFailures = _instrumentMessages is null
            ? 0
            : (await _instrumentMessages.ListAsync(m => m.Status == InstrumentMessageStatus.Failed && m.ResolvedUtc == null, ct)).Count;
        var pendingTests = _tests is null
            ? Array.Empty<TestWorkItemDto>()
            : await _tests.ListPendingGlobalAsync(ct);
        var ready = _issuing is null
            ? Array.Empty<ReadyToIssueWorkItemDto>()
            : await _issuing.ListReadyToIssueAllocationsAsync(ct);
        var trail = new AuditChainReader();
        await foreach (var e in _audit.ReadAllAsync().WithCancellation(ct))
        {
            trail.Add(e);
        }

        var chain = trail.Result();

        var snapshot = new DowntimeReconciliationSnapshot(
            _clock.UtcNow,
            errors.Count,
            outbound.Count,
            openIssues.Count,
            retro.Count,
            trail.Hashed,
            trail.Unhashed,
            chain.Code,
            chain.Message,
            openBackEntries.Count,
            openBackEntries.Count(i => i.WardReceivedUtc is null),
            instrumentFailures,
            pendingTests.Count(t => t.AwaitsVerification),
            PendingTestAttentionRule.CountVerifyBeforeExpiry(pendingTests),
            ReadyToIssueAttentionRule.CountReservationLapsed(ready, _clock.UtcNow),
            _paper is null ? 0 : (await _paper.ListAsync(e => e.Status == DowntimeEntryStatus.Waiting || (e.Status == DowntimeEntryStatus.Filed && e.CheckedUtc == null), ct)).Count);

        return EvaluationResult<DowntimeReconciliationSnapshot>.Ok(snapshot, new RuleEvaluation([chain]));
    }
}
