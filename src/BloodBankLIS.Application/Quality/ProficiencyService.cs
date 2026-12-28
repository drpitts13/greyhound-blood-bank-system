using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

public sealed record SaveSurveyRequest(string Provider, string Name, DateOnly ReceivedOn, DateOnly DueOn, string? Notes);

public sealed record SaveProficiencyResultRequest(string Sample, string TestName, string TestedBy, DateOnly? TestedOn, string? Result);

public sealed record JudgeResultRequest(long ResultId, string? Expected, bool Acceptable, string? Note);

public sealed record EvaluateSurveyRequest(DateOnly EvaluatedOn, IReadOnlyList<JudgeResultRequest> Results);

public sealed record ProficiencyResultDto(long Id, string Sample, string TestName, string TestedBy, DateOnly? TestedOn, string? Result, string? Expected, bool? Acceptable, string? Note);

public sealed record SurveyDto(long Id, string Provider, string Name, DateOnly ReceivedOn, DateOnly DueOn, string? Notes, DateOnly? SubmittedOn, string? SubmittedBy, DateOnly? EvaluatedOn, string? EvaluatedBy, long? DeviationId, DueState State, IReadOnlyList<ProficiencyResultDto> Results);

/// <summary>Surveys from an outside proficiency program. The program judges the results, and staff enter its answer.</summary>
public sealed class ProficiencyService(
    IRepository<ProficiencySurvey> surveys, IRepository<ProficiencyResult> results, IRepository<Deviation> deviations, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private DateOnly Today => FacilityTime.Day(clock.UtcNow);

    public async Task<IReadOnlyList<SurveyDto>> ListAsync(CancellationToken ct = default)
    {
        var soon = await policy.GetDueSoonDaysAsync(ct);
        var lines = (await results.ListAsync(ct)).ToLookup(r => r.ProficiencySurveyId);
        return (await surveys.ListAsync(ct)).OrderBy(s => s.SubmittedOn is not null).ThenBy(s => s.SubmittedOn is null ? s.DueOn : DateOnly.MinValue).ThenByDescending(s => s.DueOn).ThenByDescending(s => s.Id)
            .Select(s => new SurveyDto(s.Id, s.Provider, s.Name, s.ReceivedOn, s.DueOn, s.Notes, s.SubmittedOn, s.SubmittedBy, s.EvaluatedOn, s.EvaluatedBy, s.DeviationId, s.SubmittedOn is null ? DueRule.State(s.DueOn, Today, soon) : DueState.Current,
                lines[s.Id].OrderBy(r => r.Sample).ThenBy(r => r.TestName).Select(r => new ProficiencyResultDto(r.Id, r.Sample, r.TestName, r.TestedBy, r.TestedOn, r.Result, r.Expected, r.Acceptable, r.EvaluationNote)).ToList())).ToList();
    }

    public async Task<OperationResult<ProficiencySurvey>> SaveAsync(long? id, SaveSurveyRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Provider) || string.IsNullOrWhiteSpace(request.Name)) return OperationResult<ProficiencySurvey>.Fail("Enter the program and the survey.");
        if (request.DueOn < request.ReceivedOn) return OperationResult<ProficiencySurvey>.Fail("The due day is before the day it arrived.");
        var row = id is null ? new ProficiencySurvey() : await surveys.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<ProficiencySurvey>.Fail("Survey not found.");
        if (row.SubmittedOn is not null) return OperationResult<ProficiencySurvey>.Fail("The results were already submitted.");
        (row.Provider, row.Name, row.ReceivedOn, row.DueOn, row.Notes) = (request.Provider.Trim(), request.Name.Trim(), request.ReceivedOn, request.DueOn, Optional.Text(request.Notes));
        if (id is null) await surveys.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProficiencySurvey>.Ok(row);
    }

    /// <summary>Adds a sample, or enters its result. Fixed once the survey is submitted.</summary>
    public async Task<OperationResult<ProficiencyResult>> SaveResultAsync(long surveyId, long? id, SaveProficiencyResultRequest request, CancellationToken ct = default)
    {
        if (await surveys.GetByIdAsync(surveyId, ct) is not { SubmittedOn: null }) return OperationResult<ProficiencyResult>.Fail("Choose a survey that is not submitted yet.");
        if (new[] { request.Sample, request.TestName, request.TestedBy }.Any(string.IsNullOrWhiteSpace)) return OperationResult<ProficiencyResult>.Fail("Enter the sample, the test, and who tests it.");
        if (request.TestedOn > Today) return OperationResult<ProficiencyResult>.Fail("The test day cannot be in the future.");
        var (sample, test) = (request.Sample.Trim(), request.TestName.Trim());
        if (await results.AnyAsync(r => r.ProficiencySurveyId == surveyId && r.Sample == sample && r.TestName == test && r.Id != (id ?? 0), ct)) return OperationResult<ProficiencyResult>.Fail("That sample and test are already listed.");
        var row = id is null ? new ProficiencyResult { ProficiencySurveyId = surveyId } : await results.GetByIdAsync(id.Value, ct);
        if (row is null || row.ProficiencySurveyId != surveyId) return OperationResult<ProficiencyResult>.Fail("Sample not found.");
        (row.Sample, row.TestName, row.TestedBy, row.TestedOn, row.Result) = (sample, test, request.TestedBy.Trim(), request.TestedOn, Optional.Text(request.Result));
        if (id is null) await results.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProficiencyResult>.Ok(row);
    }

    public async Task<OperationResult<ProficiencySurvey>> SubmitAsync(long id, CancellationToken ct = default)
    {
        var row = await surveys.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<ProficiencySurvey>.Fail("Survey not found.");
        if (ProficiencyRule.SubmitProblem(row, await results.ListAsync(r => r.ProficiencySurveyId == id, ct)) is { } problem) return OperationResult<ProficiencySurvey>.Fail(problem);
        (row.SubmittedOn, row.SubmittedBy) = (Today, user.UserName);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProficiencySurvey>.Ok(row);
    }

    /// <summary>Enters what the program said about each sample. One deviation covers every result it did not accept.</summary>
    public async Task<OperationResult<ProficiencySurvey>> EvaluateAsync(long id, EvaluateSurveyRequest request, CancellationToken ct = default)
    {
        var row = await surveys.GetByIdAsync(id, ct);
        if (row is not { SubmittedOn: not null, EvaluatedOn: null }) return OperationResult<ProficiencySurvey>.Fail("Choose a submitted survey with no evaluation yet.");
        if (request.EvaluatedOn < row.SubmittedOn || request.EvaluatedOn > Today) return OperationResult<ProficiencySurvey>.Fail("Enter the day of the evaluation, after the results were submitted.");
        var judged = (request.Results ?? []).GroupBy(r => r.ResultId).ToDictionary(g => g.Key, g => g.Last());
        var ids = (await results.ListAsync(r => r.ProficiencySurveyId == id, ct)).Select(r => r.Id).ToList();
        if (ids.Any(r => !judged.ContainsKey(r))) return OperationResult<ProficiencySurvey>.Fail("Say whether each result was accepted.");
        var missed = new List<string>();
        foreach (var key in ids)
        {
            var line = (await results.GetByIdAsync(key, ct))!;
            var answer = judged[key];
            (line.Expected, line.Acceptable, line.EvaluationNote) = (Optional.Text(answer.Expected), answer.Acceptable, Optional.Text(answer.Note));
            if (!answer.Acceptable) missed.Add($"{line.Sample}, {line.TestName}: we reported {line.Result}{(line.Expected is null ? "" : $", expected {line.Expected}")}. Tested by {line.TestedBy}.");
        }

        (row.EvaluatedOn, row.EvaluatedBy) = (request.EvaluatedOn, user.UserName);
        if (missed.Count > 0)
        {
            var deviation = new Deviation
            {
                Title = $"Proficiency result not accepted: {row.Provider} {row.Name}", Description = string.Join("\n", missed), Severity = DeviationSeverity.Major,
                ContextType = nameof(ProficiencySurvey), ContextId = row.Id, ReportedBy = user.UserName, ReportedUtc = clock.UtcNow
            };
            await deviations.AddAsync(deviation, ct);
            await unitOfWork.SaveChangesAsync(ct);
            row.DeviationId = deviation.Id;
        }

        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ProficiencySurvey>.Ok(row);
    }
}
