using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Bench;

public sealed record AssignTestsRequest(IReadOnlyList<long> OrderLineIds, string? AssignTo);

/// <summary>Claims, assigns and releases pending tests. An assignment never stops someone else from entering a result.</summary>
public sealed class BenchAssignmentService
{
    private readonly IRepository<BenchAssignment> _assignments;
    private readonly IRepository<OrderLine> _lines;
    private readonly IRepository<User> _users;
    private readonly IPermissionEvaluator _permissions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public BenchAssignmentService(
        IRepository<BenchAssignment> assignments, IRepository<OrderLine> lines, IRepository<User> users,
        IPermissionEvaluator permissions, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
    {
        _assignments = assignments;
        _lines = lines;
        _users = users;
        _permissions = permissions;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>A null or blank name releases the tests. Assigning to another person needs the verify permission.</summary>
    public async Task<OperationResult<BatchOutcome>> AssignAsync(AssignTestsRequest request, CancellationToken ct = default)
    {
        if (request.OrderLineIds is not { Count: > 0 and <= BatchResultRule.MostRows })
        {
            return OperationResult<BatchOutcome>.Fail($"Choose between 1 and {BatchResultRule.MostRows} tests.");
        }

        var me = _currentUser.UserName;
        var target = string.IsNullOrWhiteSpace(request.AssignTo) ? null : request.AssignTo.Trim();
        var mayManage = await _permissions.HasPermissionAsync(me, PermissionCodes.ResultVerify, ct);
        if (target is not null && !string.Equals(target, me, StringComparison.OrdinalIgnoreCase))
        {
            if (!mayManage)
            {
                return OperationResult<BatchOutcome>.Fail("You can claim tests for yourself. Assigning them to someone else needs the verify permission.");
            }

            var user = (await _users.ListAsync(u => u.IsActive, ct))
                .FirstOrDefault(u => string.Equals(u.UserName, target, StringComparison.OrdinalIgnoreCase));
            if (user is null) return OperationResult<BatchOutcome>.Fail($"{target} is not an active user.");
            target = user.UserName;
        }

        var done = 0;
        var notDone = new List<string>();
        foreach (var lineId in request.OrderLineIds.Distinct())
        {
            var line = await _lines.GetByIdAsync(lineId, ct);
            if (line is null || !line.IsActive || line.LineCategory != OrderCategory.Test)
            {
                notDone.Add($"Test {lineId} is no longer on the worklist.");
                continue;
            }

            var row = await _assignments.FirstOrDefaultAsync(a => a.OrderLineId == lineId, ct);
            var holder = row?.AssignedTo;
            var heldByOther = holder is not null && !string.Equals(holder, me, StringComparison.OrdinalIgnoreCase);
            if (heldByOther && !mayManage)
            {
                notDone.Add($"{line.LineName} is with {holder}. Ask them to release it.");
                continue;
            }

            if (row is null)
            {
                if (target is null) continue;
                row = new BenchAssignment { OrderLineId = lineId };
                await _assignments.AddAsync(row, ct);
            }
            else
            {
                _assignments.Update(row);
            }

            (row.AssignedTo, row.AssignedBy, row.AssignedUtc) = (target, me, _clock.UtcNow);
            done++;
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<BatchOutcome>.Ok(new(done, notDone));
    }

    /// <summary>Active people a test can be handed to.</summary>
    public async Task<IReadOnlyList<string>> ListStaffAsync(CancellationToken ct = default)
    {
        var names = new List<string>();
        foreach (var user in await _users.ListAsync(u => u.IsActive, ct))
        {
            if (await _permissions.HasPermissionAsync(user.UserName, PermissionCodes.ResultEnter, ct)) names.Add(user.UserName);
        }

        return names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
