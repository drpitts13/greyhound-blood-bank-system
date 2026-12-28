using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Bench;

public sealed record CriticalResultDto(
    string SourceType, long SourceId, long PatientId, string PatientName, string Mrn, string RuleName, string Detail, DateTime ResultUtc, string? ResultBy, int FailedAttempts);

public sealed record RecordNoticeRequest(string SourceType, long SourceId, string RuleName, CriticalNoticeOutcome Outcome, string? PersonNotified, bool ReadBackConfirmed, DateTime? NotifiedUtc, string? Comment);

public sealed record CriticalNoticeDto(
    long Id, long PatientId, string PatientName, string Mrn, string RuleName, CriticalNoticeOutcome Outcome, string? PersonNotified, bool ReadBackConfirmed,
    DateTime NotifiedUtc, string NotifiedBy, string? Comment, int? MinutesFromResult);

public sealed record SaveCriticalDefinitionRequest(string Name, CriticalRuleKind Kind, string? TestCode, string? ResultText, bool IsActive);

public sealed record CriticalDefinitionDto(long Id, string Name, CriticalRuleKind Kind, string? TestCode, string? ResultText, bool IsActive);

/// <summary>Lists results on the facility's critical list that nobody has called yet, and records the calls.</summary>
public sealed class CriticalResultService
{
    private const string ResultSourceType = nameof(TestResult);
    private const string CrossmatchSourceType = nameof(Crossmatch);

    private readonly IRepository<CriticalResultDefinition> _definitions;
    private readonly IRepository<CriticalResultNotice> _notices;
    private readonly IRepository<TestResult> _results;
    private readonly IRepository<Crossmatch> _crossmatches;
    private readonly IRepository<BloodUnit> _units;
    private readonly IRepository<Override> _overrides;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<TestDefinition> _tests;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public CriticalResultService(
        IRepository<CriticalResultDefinition> definitions, IRepository<CriticalResultNotice> notices, IRepository<TestResult> results,
        IRepository<Crossmatch> crossmatches, IRepository<BloodUnit> units, IRepository<Override> overrides,
        IRepository<PatientBloodTypeHistory> bloodTypes, IRepository<Patient> patients, IRepository<TestDefinition> tests,
        IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _definitions = definitions;
        _notices = notices;
        _results = results;
        _crossmatches = crossmatches;
        _units = units;
        _overrides = overrides;
        _bloodTypes = bloodTypes;
        _patients = patients;
        _tests = tests;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>Oldest first. An item leaves only when a call is confirmed or someone records why none is needed.</summary>
    public async Task<IReadOnlyList<CriticalResultDto>> ListOutstandingAsync(CancellationToken ct = default)
    {
        var found = new List<(string Type, long Id, long PatientId, string Rule, string Detail, DateTime When, string? By)>();
        foreach (var d in await _definitions.ListAsync(d => d.IsActive, ct))
        {
            switch (d.Kind)
            {
                case CriticalRuleKind.ResultEquals:
                {
                    var code = d.TestCode!.ToUpperInvariant();
                    var rows = await _results.ListAsync(
                        r => r.TestCode == code && r.Status == ResultStatus.Verified && r.SupersededByResultId == null && r.VerifiedUtc >= d.AppliesFromUtc, ct);
                    found.AddRange(rows.Where(r => CriticalResultRule.TextMatches(d.ResultText, r.Value, r.Interpretation))
                        .Select(r => (ResultSourceType, r.Id, r.PatientId, d.Name, $"{r.TestCode}: {d.ResultText}", r.VerifiedUtc!.Value, r.VerifiedBy)));
                    break;
                }

                case CriticalRuleKind.IncompatibleCrossmatch:
                {
                    var rows = await _crossmatches.ListAsync(x => x.Result == CrossmatchResult.Incompatible && x.PerformedUtc >= d.AppliesFromUtc, ct);
                    var unitIds = rows.Select(x => x.BloodProductId).Distinct().ToList();
                    var numbers = (await _units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id, u => u.UnitNumber);
                    found.AddRange(rows.Select(x => (CrossmatchSourceType, x.Id, x.PatientId, d.Name,
                        $"Unit {numbers.GetValueOrDefault(x.BloodProductId) ?? x.BloodProductId.ToString()}", x.PerformedUtc, (string?)x.PerformedBy)));
                    break;
                }

                case CriticalRuleKind.AboRhDiscrepancy:
                    found.AddRange((await FindDiscrepanciesAsync(d, ct)).Select(r => (ResultSourceType, r.Id, r.PatientId, d.Name,
                        $"Tested {ResultInterpretation.Resolve(r.Interpretation, r.Value)}, which disagrees with the record", r.VerifiedUtc ?? r.EnteredUtc ?? r.CreatedUtc, r.VerifiedBy ?? r.EnteredBy)));
                    break;
            }
        }

        if (found.Count == 0) return [];
        var ids = found.Select(f => f.Id).Distinct().ToList();
        var notices = await _notices.ListAsync(n => ids.Contains(n.SourceId), ct);
        var byItem = notices.ToLookup(n => (n.SourceType, n.SourceId, n.RuleName));
        var patientIds = found.Select(f => f.PatientId).Distinct().ToList();
        var patients = (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        return found
            .Where(f => !byItem[(f.Type, f.Id, f.Rule)].Any(n => CriticalResultRule.Closes(n.Outcome)))
            .Select(f => new CriticalResultDto(f.Type, f.Id, f.PatientId, PatientText.Name(patients.GetValueOrDefault(f.PatientId)),
                patients.GetValueOrDefault(f.PatientId)?.MedicalRecordNumber ?? "\u2014", f.Rule, f.Detail, f.When, f.By, byItem[(f.Type, f.Id, f.Rule)].Count()))
            .OrderBy(d => d.ResultUtc)
            .ToList();
    }

    public async Task<OperationResult<CriticalResultNotice>> RecordAsync(RecordNoticeRequest request, CancellationToken ct = default)
    {
        if (CriticalResultRule.NoticeProblem(request.Outcome, request.PersonNotified, request.ReadBackConfirmed, request.Comment) is { } problem)
        {
            return OperationResult<CriticalResultNotice>.Fail(problem);
        }

        var item = (await ListOutstandingAsync(ct)).FirstOrDefault(i =>
            i.SourceType == request.SourceType && i.SourceId == request.SourceId && i.RuleName == request.RuleName);
        if (item is null) return OperationResult<CriticalResultNotice>.Fail("This result is no longer waiting for a call.");
        var when = request.NotifiedUtc ?? _clock.UtcNow;
        if (when > _clock.UtcNow.AddMinutes(5)) return OperationResult<CriticalResultNotice>.Fail("The call time is in the future.");
        // The form keeps minutes, so a call in the same minute as the result is accepted.
        if (when < item.ResultUtc.AddMinutes(-1)) return OperationResult<CriticalResultNotice>.Fail("The call time is before the result.");

        var notice = new CriticalResultNotice
        {
            PatientId = item.PatientId,
            SourceType = item.SourceType,
            SourceId = item.SourceId,
            RuleName = item.RuleName,
            Outcome = request.Outcome,
            PersonNotified = Clean(request.PersonNotified),
            ReadBackConfirmed = request.Outcome == CriticalNoticeOutcome.Notified && request.ReadBackConfirmed,
            NotifiedUtc = when,
            NotifiedBy = _currentUser.UserName,
            Comment = Clean(request.Comment)
        };
        await _notices.AddAsync(notice, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CriticalResultNotice>.Ok(notice);
    }

    public async Task<PagedResult<CriticalNoticeDto>> LogAsync(int skip, int take, CancellationToken ct = default)
    {
        (skip, take) = PagedResult<CriticalNoticeDto>.Clamp(skip, take);
        var total = await _notices.CountAsync(q => q, ct);
        var rows = await _notices.PageAsync(q => q.OrderByDescending(n => n.NotifiedUtc).ThenByDescending(n => n.Id), skip, take, ct);
        var patientIds = rows.Select(r => r.PatientId).Distinct().ToList();
        var patients = (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var resultIds = rows.Where(r => r.SourceType == ResultSourceType).Select(r => r.SourceId).ToList();
        var crossmatchIds = rows.Where(r => r.SourceType == CrossmatchSourceType).Select(r => r.SourceId).ToList();
        var times = (await _results.ListAsync(r => resultIds.Contains(r.Id), ct)).ToDictionary(r => (ResultSourceType, r.Id), r => r.VerifiedUtc ?? r.EnteredUtc);
        foreach (var x in await _crossmatches.ListAsync(x => crossmatchIds.Contains(x.Id), ct)) times[(CrossmatchSourceType, x.Id)] = x.PerformedUtc;
        return new(rows.Select(n =>
        {
            var from = times.GetValueOrDefault((n.SourceType, n.SourceId));
            return new CriticalNoticeDto(n.Id, n.PatientId, PatientText.Name(patients.GetValueOrDefault(n.PatientId)),
                patients.GetValueOrDefault(n.PatientId)?.MedicalRecordNumber ?? "\u2014", n.RuleName, n.Outcome, n.PersonNotified, n.ReadBackConfirmed,
                n.NotifiedUtc, n.NotifiedBy, n.Comment, from is DateTime f ? Math.Max(0, (int)(n.NotifiedUtc - f).TotalMinutes) : null);
        }).ToList(), total, skip, take);
    }

    public async Task<IReadOnlyList<CriticalDefinitionDto>> ListDefinitionsAsync(CancellationToken ct = default) =>
        (await _definitions.ListAsync(ct)).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).Select(Map).ToList();

    public async Task<OperationResult<CriticalDefinitionDto>> SaveDefinitionAsync(long? id, SaveCriticalDefinitionRequest request, CancellationToken ct = default)
    {
        var row = id is long existing ? await _definitions.GetByIdAsync(existing, ct) : new CriticalResultDefinition();
        if (row is null) return OperationResult<CriticalDefinitionDto>.Fail("Entry not found.");
        var name = request.Name?.Trim() ?? string.Empty;
        var equals = request.Kind == CriticalRuleKind.ResultEquals;
        var draft = new CriticalResultDefinition
        {
            Name = name,
            Kind = request.Kind,
            TestCode = equals ? Clean(request.TestCode)?.ToUpperInvariant() : null,
            ResultText = equals ? Clean(request.ResultText) : null
        };
        if (CriticalResultRule.DefinitionProblem(draft) is { } problem) return OperationResult<CriticalDefinitionDto>.Fail(problem);
        if ((await _definitions.ListAsync(ct)).Any(d => d.Id != row.Id && string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult<CriticalDefinitionDto>.Fail($"{name} is already on the list.");
        }

        if (equals && !await _tests.AnyAsync(t => t.IsActive && t.Code == draft.TestCode, ct))
        {
            return OperationResult<CriticalDefinitionDto>.Fail($"{draft.TestCode} is not an active test.");
        }

        // Calls are filed under the name, so a name in use cannot change under them.
        if (id is not null && row.Name != name && await _notices.AnyAsync(n => n.RuleName == row.Name, ct))
        {
            return OperationResult<CriticalDefinitionDto>.Fail("Calls are filed under this name. Turn this entry off and add a new one instead.");
        }

        // A new or changed entry starts from now, so old results do not all appear at once.
        if (id is null || row.Kind != draft.Kind || row.TestCode != draft.TestCode || row.ResultText != draft.ResultText) row.AppliesFromUtc = _clock.UtcNow;
        (row.Name, row.Kind, row.TestCode, row.ResultText, row.IsActive) = (name, draft.Kind, draft.TestCode, draft.ResultText, request.IsActive);
        if (id is null) await _definitions.AddAsync(row, ct);
        else _definitions.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CriticalDefinitionDto>.Ok(Map(row));
    }

    /// <summary>
    /// Before verification, a type that disagrees with the current record. After it, one that was
    /// verified with the discrepancy override, because the record itself may have changed.
    /// </summary>
    private async Task<List<TestResult>> FindDiscrepanciesAsync(CriticalResultDefinition definition, CancellationToken ct)
    {
        var rows = await _results.ListAsync(
            r => r.TestCode == ResultService.AboRhTestCode && r.SupersededByResultId == null && r.InvalidatedUtc == null && r.EnteredUtc >= definition.AppliesFromUtc, ct);
        var verifiedIds = rows.Where(r => r.Status == ResultStatus.Verified).Select(r => r.Id).ToList();
        var overridden = (await _overrides.ListAsync(
            o => o.ContextType == nameof(TestResult) && o.RuleCode == AboRhDeltaRule.DeltaCode && verifiedIds.Contains(o.ContextId), ct)).Select(o => o.ContextId).ToHashSet();
        var patientIds = rows.Select(r => r.PatientId).Distinct().ToList();
        var current = (await _bloodTypes.ListAsync(h => patientIds.Contains(h.PatientId) && h.IsCurrent, ct))
            .GroupBy(h => h.PatientId).ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.Id).First());
        return rows.Where(r => r.Status == ResultStatus.Verified
            ? overridden.Contains(r.Id)
            : AboRhResultValue.TryParse(r.Value, out var type)
              && AboRhDeltaRule.Evaluate(current.GetValueOrDefault(r.PatientId)?.BloodType, type).Severity == RuleSeverity.Warning).ToList();
    }

    private static CriticalDefinitionDto Map(CriticalResultDefinition d) => new(d.Id, d.Name, d.Kind, d.TestCode, d.ResultText, d.IsActive);

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
