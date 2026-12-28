using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Audit;

public sealed record AuditChainCheckDto(long Id, DateTime CheckedUtc, string CheckedBy, int RowsChecked, bool Passed, string Message)
{
    public static AuditChainCheckDto From(AuditChainCheck c) => new(c.Id, c.CheckedUtc, c.CheckedBy, c.RowsChecked, c.Passed, c.Message);
}

public sealed record AuditChainStatusDto(int EveryHours, IReadOnlyList<AuditChainCheckDto> Checks);

/// <summary>Checks that nobody changed or removed audit rows, and keeps the outcome so the next check can compare.</summary>
public sealed class AuditChainService(IAuditQuery trail, IRepository<AuditChainCheck> checks, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    public async Task<AuditChainStatusDto> StatusAsync(CancellationToken ct = default) =>
        new(await policy.GetAuditCheckHoursAsync(ct), (await checks.PageAsync(q => q.OrderByDescending(c => c.Id), 0, 20, ct)).Select(AuditChainCheckDto.From).ToList());

    public async Task<AuditChainCheck?> LastAsync(CancellationToken ct = default) => (await checks.PageAsync(q => q.OrderByDescending(c => c.Id), 0, 1, ct)).FirstOrDefault();

    public async Task<bool> IsDueAsync(CancellationToken ct = default)
    {
        var hours = await policy.GetAuditCheckHoursAsync(ct);
        return hours > 0 && (await LastAsync(ct) is not { } last || last.CheckedUtc.AddHours(hours) <= clock.UtcNow);
    }

    public async Task<AuditChainCheckDto> CheckAsync(CancellationToken ct = default)
    {
        var hashed = (await trail.ListAsync(ct)).Where(e => !string.IsNullOrWhiteSpace(e.RecordHash)).ToList();
        var chain = AuditHashChainRule.Verify(hashed);
        var lastGood = (await checks.PageAsync(q => q.Where(c => c.Passed).OrderByDescending(c => c.Id), 0, 1, ct)).FirstOrDefault();
        var loss = AuditTrailLossRule.Problem(lastGood, hashed.Count, hashed.Any(e => e.RecordHash == lastGood?.TipHash));
        var followed = hashed.Select(e => e.PreviousHash).ToHashSet(StringComparer.Ordinal);
        var row = new AuditChainCheck
        {
            CheckedUtc = clock.UtcNow, CheckedBy = currentUser.UserName, RowsChecked = hashed.Count, Passed = chain.Severity == RuleSeverity.Pass && loss is null,
            Message = chain.Severity != RuleSeverity.Pass ? chain.Message : loss ?? "Every row matches its hash and follows the one before it.",
            TipHash = hashed.FirstOrDefault(e => !followed.Contains(e.RecordHash))?.RecordHash
        };
        await checks.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return AuditChainCheckDto.From(row);
    }
}
