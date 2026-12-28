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
        var read = new AuditChainReader();
        await foreach (var e in trail.ReadAllAsync().WithCancellation(ct))
        {
            read.Add(e);
        }

        var chain = read.Result();
        var lastGood = (await checks.PageAsync(q => q.Where(c => c.Passed).OrderByDescending(c => c.Id), 0, 1, ct)).FirstOrDefault();
        var loss = AuditTrailLossRule.Problem(lastGood, read.Hashed, read.Contains(lastGood?.TipHash));
        var row = new AuditChainCheck
        {
            CheckedUtc = clock.UtcNow, CheckedBy = currentUser.UserName, RowsChecked = read.Hashed, Passed = chain.Severity == RuleSeverity.Pass && loss is null,
            Message = chain.Severity != RuleSeverity.Pass ? chain.Message : loss ?? "Every row matches its hash and follows the one before it.",
            TipHash = read.Tip()
        };
        await checks.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return AuditChainCheckDto.From(row);
    }
}
