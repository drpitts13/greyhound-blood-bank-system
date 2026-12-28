using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

public sealed record SaveCompetencyRequest(string Name, string? Description, int ValidMonths, bool IsActive);

public sealed record AssignCompetencyRequest(IReadOnlyList<string> UserNames);

public sealed record RecordCompetencyRequest(long CompetencyId, string UserName, DateOnly AssessedOn, bool Passed, string? Notes);

public sealed record CompetencyDto(long Id, string Name, string? Description, int ValidMonths, bool IsActive, IReadOnlyList<string> AssignedTo);

public sealed record CompetencyStatusDto(long CompetencyId, string Competency, string UserName, string DisplayName, DueState State, DateOnly? AssessedOn, DateOnly? ExpiresOn, string? AssessedBy, bool LastFailed);

public sealed record CompetencyRecordDto(long Id, string Competency, string UserName, DateOnly AssessedOn, DateOnly? ExpiresOn, bool Passed, string AssessedBy, string? Notes, string? VoidReason);

/// <summary>
/// Staff assessments and when they expire. It tells people; it never blocks work, because the facility
/// decides what a lapsed assessment means.
/// </summary>
public sealed class CompetencyService(
    IRepository<CompetencyDefinition> definitions, IRepository<CompetencyAssignment> assignments, IRepository<CompetencyRecord> records, IRepository<User> users,
    FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow);

    public async Task<IReadOnlyList<CompetencyDto>> ListDefinitionsAsync(CancellationToken ct = default)
    {
        var assigned = (await assignments.ListAsync(ct)).ToLookup(a => a.CompetencyId, a => a.UserName);
        return (await definitions.ListAsync(ct)).OrderBy(d => d.Name).Select(d => new CompetencyDto(d.Id, d.Name, d.Description, d.ValidMonths, d.IsActive, assigned[d.Id].Order().ToList())).ToList();
    }

    /// <summary>One row for each assessment each person is assigned.</summary>
    /// <param name="userName">Only this person, or everyone when null.</param>
    public async Task<IReadOnlyList<CompetencyStatusDto>> StatusAsync(string? userName, CancellationToken ct = default)
    {
        var soon = await policy.GetDueSoonDaysAsync(ct);
        var active = (await definitions.ListAsync(d => d.IsActive, ct)).ToDictionary(d => d.Id);
        var staff = (await users.ListAsync(u => u.IsActive && !u.IsServiceAccount, ct)).ToDictionary(u => u.UserName, StringComparer.OrdinalIgnoreCase);
        var done = (await records.ListAsync(ct)).ToLookup(r => (r.CompetencyId, r.UserName.ToUpperInvariant()));
        return (await assignments.ListAsync(ct))
            .Where(a => active.ContainsKey(a.CompetencyId) && staff.ContainsKey(a.UserName) && (userName is null || string.Equals(a.UserName, userName, StringComparison.OrdinalIgnoreCase)))
            .Select(a =>
            {
                var (state, latest) = CompetencyRule.Evaluate(done[(a.CompetencyId, a.UserName.ToUpperInvariant())], Today, soon);
                return new CompetencyStatusDto(a.CompetencyId, active[a.CompetencyId].Name, a.UserName, staff[a.UserName].DisplayName, state, latest?.AssessedOn, latest?.ExpiresOn, latest?.AssessedBy, latest is { Passed: false });
            })
            .OrderByDescending(s => s.State).ThenBy(s => s.ExpiresOn ?? DateOnly.MaxValue).ThenBy(s => s.DisplayName).ThenBy(s => s.Competency).ToList();
    }

    public async Task<IReadOnlyList<CompetencyRecordDto>> HistoryAsync(string userName, CancellationToken ct = default)
    {
        var names = (await definitions.ListAsync(ct)).ToDictionary(d => d.Id, d => d.Name);
        return (await records.ListAsync(r => r.UserName == userName, ct)).OrderByDescending(r => r.AssessedOn).ThenByDescending(r => r.Id)
            .Select(r => new CompetencyRecordDto(r.Id, names.GetValueOrDefault(r.CompetencyId, "—"), r.UserName, r.AssessedOn, r.ExpiresOn, r.Passed, r.AssessedBy, r.Notes, r.VoidReason)).ToList();
    }

    public async Task<OperationResult<CompetencyDefinition>> SaveDefinitionAsync(long? id, SaveCompetencyRequest request, CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) return OperationResult<CompetencyDefinition>.Fail("Enter a name.");
        if (request.ValidMonths is < 0 or > 120) return OperationResult<CompetencyDefinition>.Fail("Enter how many months it lasts, up to 120. Use 0 when it never expires.");
        if (await definitions.AnyAsync(d => d.Name == name && d.Id != (id ?? 0), ct)) return OperationResult<CompetencyDefinition>.Fail("Another assessment has that name.");
        var row = id is null ? new CompetencyDefinition() : await definitions.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<CompetencyDefinition>.Fail("Assessment not found.");
        (row.Name, row.Description, row.ValidMonths, row.IsActive) = (name, Optional.Text(request.Description), request.ValidMonths, request.IsActive);
        if (id is null) await definitions.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CompetencyDefinition>.Ok(row);
    }

    /// <summary>Adds these people. People already assigned keep their records.</summary>
    public async Task<OperationResult<CompetencyDefinition>> AssignAsync(long id, AssignCompetencyRequest request, CancellationToken ct = default)
    {
        var row = await definitions.GetByIdAsync(id, ct);
        if (row is not { IsActive: true }) return OperationResult<CompetencyDefinition>.Fail("Choose an assessment that is in use.");
        var known = (await users.ListAsync(u => u.IsActive && !u.IsServiceAccount, ct)).Select(u => u.UserName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var already = (await assignments.ListAsync(a => a.CompetencyId == id, ct)).Select(a => a.UserName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var chosen = (request.UserNames ?? []).Select(n => n.Trim()).Where(known.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (chosen.Count == 0) return OperationResult<CompetencyDefinition>.Fail("Choose at least one person.");
        foreach (var name in chosen.Where(n => !already.Contains(n))) await assignments.AddAsync(new CompetencyAssignment { CompetencyId = id, UserName = name }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CompetencyDefinition>.Ok(row);
    }

    /// <summary>The signed-in person is the assessor, and nobody can assess themselves.</summary>
    public async Task<OperationResult<CompetencyRecord>> RecordAsync(RecordCompetencyRequest request, CancellationToken ct = default)
    {
        var definition = await definitions.GetByIdAsync(request.CompetencyId, ct);
        if (definition is null) return OperationResult<CompetencyRecord>.Fail("Assessment not found.");
        if (string.Equals(request.UserName, currentUser.UserName, StringComparison.OrdinalIgnoreCase)) return OperationResult<CompetencyRecord>.Fail("Someone else must assess you.");
        if (!await assignments.AnyAsync(a => a.CompetencyId == request.CompetencyId && a.UserName == request.UserName, ct)) return OperationResult<CompetencyRecord>.Fail("Assign this to the person first.");
        if (request.AssessedOn > Today) return OperationResult<CompetencyRecord>.Fail("The assessment date cannot be in the future.");
        if (!request.Passed && Optional.Text(request.Notes) is null) return OperationResult<CompetencyRecord>.Fail("Enter what needs more training.");
        var row = new CompetencyRecord
        {
            CompetencyId = request.CompetencyId, UserName = request.UserName, AssessedOn = request.AssessedOn, Passed = request.Passed, AssessedBy = currentUser.UserName, Notes = Optional.Text(request.Notes),
            ExpiresOn = request.Passed ? CompetencyRule.Expires(request.AssessedOn, definition.ValidMonths) : null
        };
        await records.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CompetencyRecord>.Ok(row);
    }

    public async Task<OperationResult<CompetencyRecord>> VoidAsync(long id, string? reason, CancellationToken ct = default)
    {
        var row = await records.GetByIdAsync(id, ct);
        if (row is null || row.VoidedUtc is not null) return OperationResult<CompetencyRecord>.Fail("There is no such record to remove.");
        if (Optional.Text(reason) is not { } text) return OperationResult<CompetencyRecord>.Fail("Enter a reason.");
        (row.VoidedUtc, row.VoidedBy, row.VoidReason) = (clock.UtcNow, currentUser.UserName, text);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CompetencyRecord>.Ok(row);
    }
}
