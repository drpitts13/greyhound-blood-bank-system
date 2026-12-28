using BloodBankLIS.Domain.Audit;

namespace BloodBankLIS.Application.Abstractions;

/// <summary>Read-only access to append-only audit rows (no update or delete).</summary>
public interface IAuditQuery
{
    /// <summary>Every row, read from the store as it is used. The trail can be far larger than memory.</summary>
    IAsyncEnumerable<AuditEvent> ReadAllAsync();
}
