using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

public sealed record SaveDeviationPlanRequest(string? Owner, string? RootCause, DateOnly? DueOn, DateOnly? EffectivenessDueOn);

public sealed record AddDeviationTaskRequest(string Description, string AssignedTo, DateOnly DueOn);

public sealed record RecordEffectivenessRequest(bool Effective, string Notes);

public sealed record DeviationTaskDto(long Id, string Description, string AssignedTo, DateOnly DueOn, bool IsOpen, bool IsLate, DateTime? CompletedUtc, string? CompletedBy, string? Note);

public sealed record DeviationPlanDto(
    long DeviationId, string Title, DeviationStatus Status, string? Owner, string? RootCause, DateOnly? DueOn, DateOnly? EffectivenessDueOn,
    EffectivenessResult Effectiveness, string? EffectivenessNotes, string? EffectivenessCheckedBy, DateTime? EffectivenessCheckedUtc,
    string? Overdue, IReadOnlyList<DeviationTaskDto> Tasks);

/// <summary>The corrective action on a deviation: who owns it, why it happened, what is being done, and whether it worked.</summary>
public sealed class DeviationCapaService(
    IRepository<Deviation> deviations, IRepository<DeviationTask> tasks, IRepository<Domain.Entities.Identity.User> users, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    private DateOnly Today => FacilityTime.Day(clock.UtcNow);

    public async Task<IReadOnlyList<DeviationPlanDto>> ListAsync(CancellationToken ct = default)
    {
        var all = await deviations.ListAsync(ct);
        var byDeviation = (await tasks.ListAsync(ct)).ToLookup(t => t.DeviationId);
        return all.Select(d => ToDto(d, byDeviation[d.Id])).ToList();
    }

    public async Task<IReadOnlyList<DeviationPlanDto>> ListOverdueAsync(CancellationToken ct = default) => (await ListAsync(ct)).Where(p => p.Overdue is not null).ToList();

    public async Task<OperationResult<Deviation>> SavePlanAsync(long id, SaveDeviationPlanRequest request, CancellationToken ct = default)
    {
        var row = await deviations.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<Deviation>.Fail("Deviation not found.");
        var owner = Optional.Text(request.Owner);
        if (owner is not null && owner != row.AssignedTo && !await IsUserAsync(owner, ct)) return OperationResult<Deviation>.Fail("The owner must be an active user.");
        (row.AssignedTo, row.RootCause, row.DueOn, row.EffectivenessDueOn) = (owner, Optional.Text(request.RootCause), request.DueOn, request.EffectivenessDueOn);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Deviation>.Ok(row);
    }

    public async Task<OperationResult<DeviationTask>> AddTaskAsync(long id, AddDeviationTaskRequest request, CancellationToken ct = default)
    {
        var row = await deviations.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<DeviationTask>.Fail("Deviation not found.");
        if (row.Status == DeviationStatus.Closed) return OperationResult<DeviationTask>.Fail("This deviation is closed. Reopen it to add a task.");
        if (string.IsNullOrWhiteSpace(request.Description)) return OperationResult<DeviationTask>.Fail("Enter what needs doing.");
        var assignee = Optional.Text(request.AssignedTo);
        if (assignee is null || !await IsUserAsync(assignee, ct)) return OperationResult<DeviationTask>.Fail("Choose the active user who will do it.");
        var task = new DeviationTask { DeviationId = id, Description = request.Description.Trim(), AssignedTo = assignee, DueOn = request.DueOn };
        await tasks.AddAsync(task, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DeviationTask>.Ok(task);
    }

    /// <summary>Finishes a task, or cancels it with a reason.</summary>
    public async Task<OperationResult<DeviationTask>> EndTaskAsync(long taskId, bool cancel, string? note, CancellationToken ct = default)
    {
        var task = await tasks.GetByIdAsync(taskId, ct);
        if (task is null) return OperationResult<DeviationTask>.Fail("Task not found.");
        if (!DeviationCapaRule.IsOpen(task)) return OperationResult<DeviationTask>.Fail("This task is already finished.");
        if (Optional.Text(note) is not { } text) return OperationResult<DeviationTask>.Fail(cancel ? "Enter why the task is cancelled." : "Enter what was done.");
        if (cancel) (task.CancelledUtc, task.CancelReason) = (clock.UtcNow, text);
        else (task.CompletedUtc, task.CompletedBy, task.CompletionNote) = (clock.UtcNow, currentUser.UserName, text);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DeviationTask>.Ok(task);
    }

    /// <summary>Records whether the action worked. When it did not, the deviation goes back to corrective action.</summary>
    public async Task<OperationResult<Deviation>> RecordEffectivenessAsync(long id, RecordEffectivenessRequest request, CancellationToken ct = default)
    {
        var row = await deviations.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<Deviation>.Fail("Deviation not found.");
        if (row.Status != DeviationStatus.Closed) return OperationResult<Deviation>.Fail("Close the deviation first. The check looks at what happened after that.");
        if (row.Effectiveness != EffectivenessResult.NotChecked) return OperationResult<Deviation>.Fail("The effectiveness check is already recorded.");
        if (Optional.Text(request.Notes) is not { } notes) return OperationResult<Deviation>.Fail("Enter what you looked at.");
        (row.EffectivenessNotes, row.EffectivenessCheckedBy, row.EffectivenessCheckedUtc) = (notes, currentUser.UserName, clock.UtcNow);
        if (request.Effective)
        {
            row.Effectiveness = EffectivenessResult.Effective;
        }
        else
        {
            (row.Effectiveness, row.Status, row.ClosedBy, row.ClosedUtc, row.EffectivenessDueOn) = (EffectivenessResult.NotEffective, DeviationStatus.CorrectiveAction, null, null, null);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Deviation>.Ok(row);
    }

    private Task<bool> IsUserAsync(string userName, CancellationToken ct) => users.AnyAsync(u => u.UserName == userName && u.IsActive && !u.IsServiceAccount, ct);

    private DeviationPlanDto ToDto(Deviation d, IEnumerable<DeviationTask> rows)
    {
        var list = rows.OrderBy(t => t.DueOn).ThenBy(t => t.Id).ToList();
        return new(d.Id, d.Title, d.Status, d.AssignedTo, d.RootCause, d.DueOn, d.EffectivenessDueOn, d.Effectiveness, d.EffectivenessNotes, d.EffectivenessCheckedBy, d.EffectivenessCheckedUtc,
            DeviationCapaRule.Overdue(d, list, Today),
            list.Select(t => new DeviationTaskDto(t.Id, t.Description, t.AssignedTo, t.DueOn, DeviationCapaRule.IsOpen(t), DeviationCapaRule.IsOpen(t) && t.DueOn < Today,
                t.CompletedUtc, t.CompletedBy, t.CompletionNote ?? (t.CancelReason is null ? null : $"Cancelled: {t.CancelReason}"))).ToList());
    }
}
