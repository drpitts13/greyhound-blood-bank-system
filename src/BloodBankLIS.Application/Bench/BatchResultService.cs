using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Bench;

/// <summary>What the batch screens may work on. Saving and verifying stay in <see cref="ResultService"/>.</summary>
public sealed class BatchResultService
{
    private readonly TestWorklistService _worklist;
    private readonly IRepository<TestDefinition> _tests;
    private readonly IRepository<TestResult> _results;

    public BatchResultService(TestWorklistService worklist, IRepository<TestDefinition> tests, IRepository<TestResult> results)
    {
        _worklist = worklist;
        _tests = tests;
        _results = results;
    }

    /// <summary>
    /// Null when the row may be saved. The grid starts new results only: it never overwrites a value,
    /// corrects one, or carries an override.
    /// </summary>
    public async Task<string?> NotAllowedReasonAsync(SaveTestResultRequest row, CancellationToken ct = default)
    {
        var code = row.TestCode.Trim().ToUpperInvariant();
        var test = (await _tests.ListAsync(t => t.IsActive && t.Code == code, ct)).OrderByDescending(t => t.Version).FirstOrDefault();
        if (test is null) return $"{code} is not an active test.";
        if (BatchResultRule.NotInBatchReason(test.ResultValueType, test.ContributesToUnitBloodAttributes, test.BloodAttributeScopeKind) is { } reason) return reason;
        if (row.OverrideReason is not null || row.AuthorizedBy is not null || row.CorrectionReason is not null
            || row.HistoryResolution is not null || row.SignatureId is not null) return "Corrections and overrides are made one result at a time.";
        return await _results.AnyAsync(
            r => r.OrderId == row.OrderId && r.SpecimenId == row.SpecimenId && r.TestCode == code && r.SupersededByResultId == null && r.Status != ResultStatus.Invalidated, ct)
            ? "Someone already entered a result. Open it on the worklist."
            : null;
    }

    public async Task<IReadOnlyList<AwaitingVerificationDto>> ListAwaitingVerificationAsync(CancellationToken ct = default) =>
        (await _worklist.ListPendingGlobalAsync(ct))
        .Where(i => i.CurrentResultId is not null && i.CurrentResultStatus is ResultStatus.Entered or ResultStatus.Corrected or ResultStatus.PendingVerification)
        .Select(i => new AwaitingVerificationDto(
            i.CurrentResultId!.Value, i.PatientId, i.PatientName, i.Mrn, i.AccessionNumber, i.TestCode, i.TestName,
            i.CurrentResultValue, i.CurrentResultInterpretation, i.CurrentResultSource, i.CurrentResultEnteredBy, i.Priority, i.DueUtc,
            i.AboRhDeltaHold ? $"Decide on the chart: {i.AboRhDeltaDetail}" : i.CanEnterResults ? null : i.BlockReason))
        .ToList();
}
