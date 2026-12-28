using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Web.Services;

public sealed record HeldChangeVm(
    long Id, string Area, string Title, string ActionName, string? Reason, string RequestedBy, DateTime RequestedUtc, HeldChangeState State,
    string? DecidedBy, DateTime? DecidedUtc, string? DecisionReason, List<FieldDifference> Differences);

public sealed record HeldChangesVm(bool IsOn, List<HeldChangeVm> Changes);

/// <param name="Kind">0 new, 1 changed, 2 only on this system.</param>
public sealed record TransferItemVm(string Id, string Area, string Type, string Key, int Kind, List<FieldDifference> Differences);

public sealed record TransferComparisonVm(string From, DateTime ExportedUtc, string ExportedBy, int Same, List<TransferItemVm> Items);

public sealed record SetupStepVm(string Key, string Group, string Title, string Why, string? Link, bool IsChecked, bool IsDone, string? Found, SetupAnswer? Answer, string? Note, string? AnsweredBy, DateTime? AnsweredUtc);

public sealed record RestoreTestVm(long Id, string FileName, DateTime BackupUtc, string Trigger, string RequestedBy, DateTime StartedUtc, DateTime? CompletedUtc, bool Passed, string Detail);

public sealed record Hl7ReadFieldVm(string Name, string Path, bool Required, string Sent, string Value);

public sealed record Hl7TrialChangeVm(string Record, string Action, List<FieldDifference> Differences);

public sealed record Hl7TrialVm(bool Accepted, string? Problem, string Ack, string? MessageType, string? Connection, bool AlreadyReceived, List<Hl7ReadFieldVm> Fields, List<Hl7TrialChangeVm> Changes);

public sealed record NamedIdVm(long Id, string Name);

public sealed record EnvironmentVm(bool Training, bool DemoAccounts, int LockMinutes);

/// <summary>What the API says about this copy of the system. Kept up to date in the background.</summary>
public sealed class SystemMode
{
    public EnvironmentVm Current { get; set; } = new(false, false, 0);
}
