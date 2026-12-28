using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

/// <param name="Questions">One question on each line.</param>
public sealed record SaveInspectionFormRequest(string Name, int IntervalDays, DateOnly? NextDueOn, bool IsActive, string Questions);

public sealed record StartInspectionRequest(string? Area);

public sealed record SaveInspectionAnswerRequest(InspectionResult? Result, string? Note);

public sealed record InspectionAnswerDto(long Id, string Question, InspectionResult? Result, string? Note, long? DeviationId);

public sealed record InspectionDto(long Id, long FormId, string Form, string? Area, DateTime StartedUtc, string StartedBy, DateTime? FinishedUtc, string? FinishedBy, string? CancelReason, int Findings, IReadOnlyList<InspectionAnswerDto> Answers);

public sealed record InspectionFormDto(long Id, string Name, int IntervalDays, DateOnly? NextDueOn, bool IsActive, DueState State, IReadOnlyList<string> Questions);

public sealed record InspectionBoardDto(IReadOnlyList<InspectionFormDto> Forms, IReadOnlyList<InspectionDto> Inspections);

/// <summary>Self-inspection checklists the facility writes. Each finding opens its own deviation when the inspection is finished.</summary>
public sealed class InspectionService(
    IRepository<InspectionForm> forms, IRepository<InspectionQuestion> questions, IRepository<Inspection> inspections, IRepository<InspectionAnswer> answers, IRepository<Deviation> deviations,
    FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private DateOnly Today => FacilityTime.Day(clock.UtcNow);

    public async Task<IReadOnlyList<InspectionFormDto>> ListFormsAsync(CancellationToken ct = default)
    {
        var soon = await policy.GetDueSoonDaysAsync(ct);
        var asked = (await questions.ListAsync(q => q.IsActive, ct)).ToLookup(q => q.InspectionFormId);
        return (await forms.ListAsync(ct)).OrderBy(f => !f.IsActive).ThenBy(f => f.NextDueOn ?? DateOnly.MaxValue).ThenBy(f => f.Name)
            .Select(f => new InspectionFormDto(f.Id, f.Name, f.IntervalDays, f.NextDueOn, f.IsActive, f is { IsActive: true, NextDueOn: { } due } ? DueRule.State(due, Today, soon) : DueState.Current, asked[f.Id].OrderBy(q => q.SortOrder).Select(q => q.Text).ToList())).ToList();
    }

    /// <summary>Open inspections, and those finished or cancelled in the last two years.</summary>
    public async Task<InspectionBoardDto> GetAsync(CancellationToken ct = default)
    {
        var list = await ListFormsAsync(ct);
        var since = clock.UtcNow.AddYears(-2);
        var rows = await inspections.ListAsync(i => i.StartedUtc >= since || (i.FinishedUtc == null && i.CancelReason == null), ct);
        var ids = rows.Select(r => r.Id).ToList();
        var lines = (await answers.ListAsync(a => ids.Contains(a.InspectionId), ct)).ToLookup(a => a.InspectionId);
        var names = list.ToDictionary(f => f.Id, f => f.Name);
        return new(list, rows.OrderBy(i => i.FinishedUtc is not null || i.CancelReason is not null).ThenByDescending(i => i.StartedUtc)
            .Select(i => new InspectionDto(i.Id, i.InspectionFormId, names.GetValueOrDefault(i.InspectionFormId, "—"), i.Area, i.StartedUtc, i.StartedBy, i.FinishedUtc, i.FinishedBy, i.CancelReason, lines[i.Id].Count(a => a.Result == InspectionResult.Finding),
                lines[i.Id].OrderBy(a => a.SortOrder).Select(a => new InspectionAnswerDto(a.Id, a.Question, a.Result, a.Note, a.DeviationId)).ToList())).ToList());
    }

    public async Task<OperationResult<InspectionForm>> SaveFormAsync(long? id, SaveInspectionFormRequest request, CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var wanted = InspectionRule.Questions(request.Questions);
        if (name.Length == 0 || wanted.Count == 0) return OperationResult<InspectionForm>.Fail("Enter a name and at least one question.");
        if (wanted.Any(q => q.Length > 500)) return OperationResult<InspectionForm>.Fail("Keep each question within 500 characters.");
        if (request.IntervalDays is < 0 or > 3650) return OperationResult<InspectionForm>.Fail("Enter how many days between inspections. Use 0 for no set day.");
        if (await forms.AnyAsync(f => f.Name == name && f.Id != (id ?? 0), ct)) return OperationResult<InspectionForm>.Fail("Another checklist has that name.");
        var row = id is null ? new InspectionForm() : await forms.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<InspectionForm>.Fail("Checklist not found.");
        (row.Name, row.IntervalDays, row.IsActive) = (name, request.IntervalDays, request.IsActive);
        row.NextDueOn = request.IntervalDays == 0 ? request.NextDueOn : request.NextDueOn ?? Today;
        if (id is null) await forms.AddAsync(row, ct);
        var order = wanted.Select((q, i) => (q, i)).ToDictionary(x => x.q, x => x.i, StringComparer.Ordinal);
        foreach (var old in id is null ? [] : await questions.ListAsync(q => q.InspectionFormId == id, ct))
        {
            var tracked = (await questions.GetByIdAsync(old.Id, ct))!;
            tracked.IsActive = order.Remove(old.Text, out var at);
            if (tracked.IsActive) tracked.SortOrder = at;
        }

        foreach (var (text, at) in order) await questions.AddAsync(new InspectionQuestion { Form = row, Text = text, SortOrder = at }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<InspectionForm>.Ok(row);
    }

    public async Task<OperationResult<Inspection>> StartAsync(long formId, StartInspectionRequest request, CancellationToken ct = default)
    {
        if (await forms.GetByIdAsync(formId, ct) is not { IsActive: true }) return OperationResult<Inspection>.Fail("Choose a checklist that is in use.");
        var area = Optional.Text(request.Area);
        if (await inspections.AnyAsync(i => i.InspectionFormId == formId && i.Area == area && i.FinishedUtc == null && i.CancelReason == null, ct)) return OperationResult<Inspection>.Fail("This inspection is already open. Finish it first.");
        var row = new Inspection { InspectionFormId = formId, Area = area, StartedUtc = clock.UtcNow, StartedBy = user.UserName };
        await inspections.AddAsync(row, ct);
        foreach (var q in (await questions.ListAsync(q => q.InspectionFormId == formId && q.IsActive, ct)).OrderBy(q => q.SortOrder))
            await answers.AddAsync(new InspectionAnswer { Inspection = row, Question = q.Text, SortOrder = q.SortOrder }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Inspection>.Ok(row);
    }

    public async Task<OperationResult<InspectionAnswer>> AnswerAsync(long answerId, SaveInspectionAnswerRequest request, CancellationToken ct = default)
    {
        var row = await answers.GetByIdAsync(answerId, ct);
        if (row is null || await OpenAsync(row.InspectionId, ct) is null) return OperationResult<InspectionAnswer>.Fail("The inspection is not open.");
        (row.Result, row.Note) = (request.Result, Optional.Text(request.Note));
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<InspectionAnswer>.Ok(row);
    }

    public async Task<OperationResult<Inspection>> FinishAsync(long id, CancellationToken ct = default)
    {
        if (await OpenAsync(id, ct) is not { } row) return OperationResult<Inspection>.Fail("The inspection is not open.");
        var lines = await answers.ListAsync(a => a.InspectionId == id, ct);
        if (InspectionRule.FinishProblem(lines) is { } problem) return OperationResult<Inspection>.Fail(problem);
        var form = (await forms.GetByIdAsync(row.InspectionFormId, ct))!;
        var opened = new List<(long AnswerId, Deviation Deviation)>();
        foreach (var line in lines.Where(a => a.Result == InspectionResult.Finding).OrderBy(a => a.SortOrder))
        {
            var deviation = new Deviation
            {
                Title = $"Inspection finding: {form.Name}{(row.Area is null ? "" : $", {row.Area}")}", Description = $"{line.Question}\n{line.Note}", Severity = DeviationSeverity.Minor,
                ContextType = nameof(Inspection), ContextId = id, ReportedBy = user.UserName, ReportedUtc = clock.UtcNow
            };
            await deviations.AddAsync(deviation, ct);
            opened.Add((line.Id, deviation));
        }

        (row.FinishedUtc, row.FinishedBy) = (clock.UtcNow, user.UserName);
        if (form.IntervalDays > 0) form.NextDueOn = Today.AddDays(form.IntervalDays);
        await unitOfWork.SaveChangesAsync(ct);
        foreach (var (answerId, deviation) in opened) (await answers.GetByIdAsync(answerId, ct))!.DeviationId = deviation.Id;
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Inspection>.Ok(row);
    }

    public async Task<OperationResult<Inspection>> CancelAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (await OpenAsync(id, ct) is not { } row) return OperationResult<Inspection>.Fail("The inspection is not open.");
        if (Optional.Text(reason) is not { } why) return OperationResult<Inspection>.Fail("Enter a reason.");
        row.CancelReason = why;
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Inspection>.Ok(row);
    }

    private async Task<Inspection?> OpenAsync(long id, CancellationToken ct) => await inspections.GetByIdAsync(id, ct) is { FinishedUtc: null, CancelReason: null } row ? row : null;
}
