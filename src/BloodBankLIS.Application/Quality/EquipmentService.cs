using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

public sealed record SaveEquipmentRequest(string AssetTag, string Name, string? SerialNumber, string? Location);

public sealed record SaveEquipmentTaskRequest(string Name, int IntervalDays, DateOnly NextDueOn, bool IsActive);

/// <param name="TaskId">The scheduled work this completes, or null for other work such as a repair.</param>
public sealed record RecordEquipmentWorkRequest(long? TaskId, string? Work, DateOnly PerformedOn, string PerformedBy, bool Passed, string? Reference, string? Notes);

public sealed record SetEquipmentStatusRequest(EquipmentStatus Status, string Reason);

public sealed record EquipmentTaskDto(long Id, string Name, int IntervalDays, DateOnly NextDueOn, bool IsActive, DueState State);

public sealed record EquipmentWorkDto(long Id, string Work, DateOnly PerformedOn, string PerformedBy, bool Passed, string? Reference, string? Notes, string RecordedBy);

public sealed record EquipmentDto(long Id, string AssetTag, string Name, string? SerialNumber, string? Location, EquipmentStatus Status, string? StatusReason, DateOnly? NextDueOn, DueState State, IReadOnlyList<EquipmentTaskDto> Tasks);

/// <summary>Equipment with its maintenance and calibration dates. The facility enters every interval.</summary>
public sealed class EquipmentService(
    IRepository<EquipmentItem> items, IRepository<EquipmentTask> tasks, IRepository<EquipmentServiceRecord> work, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow);

    public async Task<IReadOnlyList<EquipmentDto>> ListAsync(CancellationToken ct = default)
    {
        var soon = await policy.GetDueSoonDaysAsync(ct);
        var byItem = (await tasks.ListAsync(ct)).ToLookup(t => t.EquipmentId);
        return (await items.ListAsync(ct)).Select(i =>
        {
            var rows = byItem[i.Id].OrderBy(t => t.NextDueOn).Select(t => new EquipmentTaskDto(t.Id, t.Name, t.IntervalDays, t.NextDueOn, t.IsActive, t.IsActive ? DueRule.State(t.NextDueOn, Today, soon) : DueState.Current)).ToList();
            var next = i.Status == EquipmentStatus.Retired ? null : rows.FirstOrDefault(t => t.IsActive);
            return new EquipmentDto(i.Id, i.AssetTag, i.Name, i.SerialNumber, i.Location, i.Status, i.StatusReason, next?.NextDueOn, next?.State ?? DueState.Current, rows);
        }).OrderBy(e => e.Status == EquipmentStatus.Retired).ThenBy(e => e.NextDueOn ?? DateOnly.MaxValue).ThenBy(e => e.Name).ToList();
    }

    public async Task<IReadOnlyList<EquipmentWorkDto>> HistoryAsync(long id, CancellationToken ct = default) =>
        (await work.ListAsync(w => w.EquipmentId == id, ct)).OrderByDescending(w => w.PerformedOn).ThenByDescending(w => w.Id)
            .Select(w => new EquipmentWorkDto(w.Id, w.Work, w.PerformedOn, w.PerformedBy, w.Passed, w.Reference, w.Notes, w.RecordedBy)).ToList();

    public async Task<OperationResult<EquipmentItem>> SaveAsync(long? id, SaveEquipmentRequest request, CancellationToken ct = default)
    {
        var tag = request.AssetTag?.Trim().ToUpperInvariant() ?? string.Empty;
        if (tag.Length == 0 || string.IsNullOrWhiteSpace(request.Name)) return OperationResult<EquipmentItem>.Fail("Enter an asset tag and a name.");
        if (await items.AnyAsync(i => i.AssetTag == tag && i.Id != (id ?? 0), ct)) return OperationResult<EquipmentItem>.Fail("Another item has that asset tag.");
        var row = id is null ? new EquipmentItem() : await items.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<EquipmentItem>.Fail("Equipment not found.");
        (row.AssetTag, row.Name, row.SerialNumber, row.Location) = (tag, request.Name.Trim(), Optional.Text(request.SerialNumber), Optional.Text(request.Location));
        if (id is null) await items.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<EquipmentItem>.Ok(row);
    }

    public async Task<OperationResult<EquipmentTask>> SaveTaskAsync(long equipmentId, long? taskId, SaveEquipmentTaskRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return OperationResult<EquipmentTask>.Fail("Name the work, such as Calibration.");
        if (request.IntervalDays is < 1 or > 3660) return OperationResult<EquipmentTask>.Fail("Enter how many days between each time, from 1 to 3660.");
        if (await items.GetByIdAsync(equipmentId, ct) is null) return OperationResult<EquipmentTask>.Fail("Equipment not found.");
        var row = taskId is null ? new EquipmentTask { EquipmentId = equipmentId } : await tasks.GetByIdAsync(taskId.Value, ct);
        if (row is null || row.EquipmentId != equipmentId) return OperationResult<EquipmentTask>.Fail("Scheduled work not found.");
        (row.Name, row.IntervalDays, row.NextDueOn, row.IsActive) = (request.Name.Trim(), request.IntervalDays, request.NextDueOn, request.IsActive);
        if (taskId is null) await tasks.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<EquipmentTask>.Ok(row);
    }

    /// <summary>Records work. A pass moves the next due date. A failure takes the item out of service and leaves the work due.</summary>
    public async Task<OperationResult<EquipmentServiceRecord>> RecordAsync(long id, RecordEquipmentWorkRequest request, CancellationToken ct = default)
    {
        var item = await items.GetByIdAsync(id, ct);
        if (item is null) return OperationResult<EquipmentServiceRecord>.Fail("Equipment not found.");
        if (EquipmentRule.RecordProblem(item, request.PerformedOn, Today) is { } problem) return OperationResult<EquipmentServiceRecord>.Fail(problem);
        if (string.IsNullOrWhiteSpace(request.PerformedBy)) return OperationResult<EquipmentServiceRecord>.Fail("Enter who did the work.");
        var task = request.TaskId is null ? null : await tasks.GetByIdAsync(request.TaskId.Value, ct);
        if (request.TaskId is not null && task?.EquipmentId != id) return OperationResult<EquipmentServiceRecord>.Fail("Scheduled work not found.");
        var name = task?.Name ?? Optional.Text(request.Work);
        if (name is null) return OperationResult<EquipmentServiceRecord>.Fail("Enter what was done.");
        var notes = Optional.Text(request.Notes);
        if (!request.Passed && notes is null) return OperationResult<EquipmentServiceRecord>.Fail("Enter what failed.");

        var row = new EquipmentServiceRecord
        {
            EquipmentId = id, TaskId = task?.Id, Work = name, PerformedOn = request.PerformedOn, PerformedBy = request.PerformedBy.Trim(), Passed = request.Passed,
            Reference = Optional.Text(request.Reference), Notes = notes, RecordedBy = currentUser.UserName, RecordedUtc = clock.UtcNow
        };
        await work.AddAsync(row, ct);
        if (!request.Passed) (item.Status, item.StatusReason) = (EquipmentStatus.OutOfService, $"{name} failed: {notes}");
        else if (task is not null) task.NextDueOn = EquipmentRule.NextDue(request.PerformedOn, task.IntervalDays);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<EquipmentServiceRecord>.Ok(row);
    }

    public async Task<OperationResult<EquipmentItem>> SetStatusAsync(long id, SetEquipmentStatusRequest request, CancellationToken ct = default)
    {
        var item = await items.GetByIdAsync(id, ct);
        if (item is null) return OperationResult<EquipmentItem>.Fail("Equipment not found.");
        if (item.Status == request.Status) return OperationResult<EquipmentItem>.Fail("It already has that status.");
        if (Optional.Text(request.Reason) is not { } reason) return OperationResult<EquipmentItem>.Fail("Enter a reason.");
        (item.Status, item.StatusReason) = (request.Status, reason);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<EquipmentItem>.Ok(item);
    }
}
