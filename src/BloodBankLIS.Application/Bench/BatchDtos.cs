using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Bench;

/// <summary>What happened to each item of a request that covers many.</summary>
public sealed record BatchOutcome(int Done, IReadOnlyList<string> NotDone);

public sealed record BatchVerifyItem(long ResultId, string? SeenValue);

public sealed record BatchVerifyRequest(IReadOnlyList<BatchVerifyItem> Items);

public sealed record BatchItemResult(long Id, bool Succeeded, string Message);

public sealed record AwaitingVerificationDto(
    long ResultId, long PatientId, string PatientName, string Mrn, string? AccessionNumber, string TestCode, string TestName,
    string? Value, string? Interpretation, ResultSource? Source, string? EnteredBy, OrderPriority Priority, DateTime? DueUtc, string? Hold);
