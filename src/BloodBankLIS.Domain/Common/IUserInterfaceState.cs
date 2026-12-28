namespace BloodBankLIS.Domain.Common;

/// <summary>
/// Marks a row that only remembers how one user likes the screens (preferences, recently
/// opened records). It carries no clinical or configuration meaning, so saving it does
/// not write audit events. Never put this on anything a clinical action depends on.
/// </summary>
public interface IUserInterfaceState;
