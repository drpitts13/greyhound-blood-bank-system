namespace BloodBankLIS.Application.Abstractions;

public sealed record InterfaceProblem(long? EndpointId, string Name, string Problem);

/// <param name="EndpointId">Null for messages that no endpoint has picked up yet.</param>
/// <param name="GaveUp">Out of tries. Nothing happens until someone sends them again.</param>
/// <param name="Refused">The other system answered with an error. These are not tried again by themselves.</param>
public sealed record InterfaceHealthDto(
    long? EndpointId, string Name, bool IsEnabled, int Waiting, int Retrying, int GaveUp, int Refused, DateTime? OldestWaitingUtc, DateTime? NextRetryUtc, DateTime? LastSentUtc, int SentLastDay, string? LastError, string? Problem);

/// <summary>Outbound connections that need someone's attention.</summary>
public interface IInterfaceHealth
{
    Task<IReadOnlyList<InterfaceProblem>> ListProblemsAsync(CancellationToken ct = default);
}
