using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Compliance;

/// <summary>Reads facility policy keys with AABB/FDA defaults when unset.</summary>
public sealed class FacilityPolicyService
{
    private readonly IRepository<SystemSetting> _settings;

    public FacilityPolicyService(IRepository<SystemSetting> settings)
    {
        _settings = settings;
    }

    public async Task<int> GetIntAsync(string key, int defaultValue, CancellationToken ct = default)
    {
        var row = await _settings.FirstOrDefaultAsync(s => s.Key == key, ct);
        return row is not null && int.TryParse(row.Value, out var parsed) ? parsed : defaultValue;
    }

    public async Task<bool> GetBoolAsync(string key, bool defaultValue, CancellationToken ct = default)
    {
        var row = await _settings.FirstOrDefaultAsync(s => s.Key == key, ct);
        return row is not null && bool.TryParse(row.Value, out var parsed) ? parsed : defaultValue;
    }

    public async Task<string> GetTextAsync(string key, string defaultValue, CancellationToken ct = default) =>
        (await _settings.FirstOrDefaultAsync(s => s.Key == key, ct))?.Value ?? defaultValue;

    public Task<int> GetSpecimenAlloHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.SpecimenAlloimmunizationHours, SpecimenValidityPolicy.DefaultAlloimmunizationRiskHours, ct);

    public Task<int> GetSpecimenStandardHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.SpecimenStandardHours, SpecimenValidityPolicy.DefaultStandardHours, ct);

    public Task<int> GetSpecimenLookbackDaysAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.SpecimenLookbackDays, SpecimenValidityPolicy.DefaultLookbackDays, ct);

    public Task<bool> GetRequireSecondVerifierAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireSecondVerifier, false, ct);

    public Task<bool> GetRequireWardReceiptAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireWardReceipt, true, ct);

    public Task<int> GetRetrospectiveCrossmatchDueHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.RetrospectiveCrossmatchDueHours, 24, ct);

    public Task<int> GetInTransitDueHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.InTransitDueHours, 4, ct);

    public Task<int> GetReturnToAvailableMinutesAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.ReturnToAvailableMinutes, ReturnReissueRule.DefaultReturnToAvailableMinutes, ct);

    public Task<bool> GetRequireQuarantineReleaseVerifierAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireQuarantineReleaseVerifier, true, ct);

    public Task<bool> GetRequireReceiveVisualInspectionAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireReceiveVisualInspection, true, ct);

    public Task<bool> GetRequireReceiveVerifierAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireReceiveVerifier, false, ct);

    public Task<bool> GetRequireReceiveTemperatureAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireReceiveTemperature, true, ct);

    public Task<bool> GetRequireDiscardVerifierAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireDiscardVerifier, true, ct);

    public Task<bool> GetRequireDirectedConversionVerifierAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireDirectedConversionVerifier, true, ct);

    public Task<int> GetExpectedArrivalDueHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.ExpectedArrivalDueHours, 24, ct);

    public Task<int> GetNearExpiryWarningHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.NearExpiryWarningHours, 24, ct);

    public Task<bool> GetBlockSelfVerifyAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.BlockSelfVerify, false, ct);

    public Task<bool> GetBlockAboSelfVerifyAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.BlockAboSelfVerify, true, ct);

    public Task<int> GetSignatureValidityMinutesAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.SignatureValidityMinutes, 15, ct);

    public Task<int> GetRetentionYearsAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.RetentionYears, 10, ct);

    public Task<bool> GetBlockResultsWhenReagentQcOpenAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.BlockResultsWhenReagentQcOpen, false, ct);

    public Task<int> GetFinalDispositionDueHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.FinalDispositionDueHours, FinalDispositionDueRule.DefaultDueHours, ct);

    public Task<bool> GetRequireModificationSupplyLotAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireModificationSupplyLot, false, ct);

    public Task<bool> GetRequirePrivilegedMfaAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequirePrivilegedMfa, false, ct);

    public Task<bool> GetMfaEnabledAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.MfaEnabled, false, ct);

    public Task<bool> GetRequireAllUsersMfaAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireAllUsersMfa, false, ct);

    public Task<int> GetExcursionQuarantineMinutesAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.ExcursionQuarantineMinutes, 30, ct);

    public Task<bool> GetPbmEvaluateOrdersAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.PbmEvaluateOrders, false, ct);

    public Task<bool> GetPbmRequireJustificationAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.PbmRequireJustification, false, ct);

    public Task<bool> GetHistoricalImportSecondReviewerAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.HistoricalImportSecondReviewer, true, ct);

    public Task<int> GetStatTurnaroundMinutesAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.StatTurnaroundMinutes, TurnaroundRule.DefaultStatMinutes, ct);

    public Task<int> GetRoutineTurnaroundMinutesAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.RoutineTurnaroundMinutes, TurnaroundRule.DefaultRoutineMinutes, ct);

    public Task<int> GetForecastDaysAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.ForecastDays, ParForecastRule.DefaultDaysOfHistory, ct);

    public Task<int> GetParCoverDaysAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.ParCoverDays, ParForecastRule.DefaultDaysOfStock, ct);

    public Task<int> GetDueSoonDaysAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.DueSoonDays, DueRule.DefaultSoonDays, ct);

    public Task<int> GetDowntimePacketHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.DowntimePacketHours, 12, ct);

    public Task<int> GetPasswordMinLengthAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.PasswordMinLength, PasswordRule.DefaultMinLength, ct);

    public Task<int> GetAuditCheckHoursAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.AuditCheckHours, 24, ct);

    public Task<int> GetInterfaceQueueAlertMinutesAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.InterfaceQueueAlertMinutes, 30, ct);

    public Task<int> GetSpecimenRetentionDaysAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.SpecimenRetentionDays, SpecimenRetentionRule.DefaultDays, ct);

    public Task<bool> GetAllowElectronicCrossmatchAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.AllowElectronicCrossmatch, false, ct);

    public Task<bool> GetRequireSecondAboForCellularIssueAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.RequireSecondAboForCellularIssue, true, ct);

    public Task<bool> GetUncrossmatchedCellularMustBeGroupOAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.UncrossmatchedCellularMustBeGroupO, true, ct);

    public Task<bool> GetUncrossmatchedONegForChildbearingAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.UncrossmatchedONegForChildbearing, true, ct);

    public Task<int> GetChildbearingAgeYearsAsync(CancellationToken ct = default) =>
        GetIntAsync(FacilityPolicyKeys.ChildbearingAgeYears, 50, ct);

    public async Task<AntibodyIdentificationPolicy> GetAntibodyIdentificationPolicyAsync(CancellationToken ct = default)
    {
        var dosageAware = await GetBoolAsync(FacilityPolicyKeys.AntibodyIdDosageAware, true, ct);
        var minHom = await GetIntAsync(FacilityPolicyKeys.AntibodyIdMinHomozygousExclusions, 1, ct);
        var minHet = await GetIntAsync(FacilityPolicyKeys.AntibodyIdMinHeterozygousExclusions, 2, ct);
        var requireReview = await GetBoolAsync(FacilityPolicyKeys.AntibodyIdRequireSupervisorReview, true, ct);
        var blockSelf = await GetBoolAsync(FacilityPolicyKeys.AntibodyIdBlockSelfReview, true, ct);
        return new AntibodyIdentificationPolicy(
            dosageAware,
            Math.Clamp(minHom, 1, 5),
            Math.Clamp(minHet, 1, 5),
            requireReview,
            blockSelf,
            AntibodyIdentificationPolicy.DefaultDosageSensitiveCodes);
    }

    public Task<bool> GetProductChargeOnTransfuseAsync(CancellationToken ct = default) =>
        GetBoolAsync(FacilityPolicyKeys.ProductChargeOnTransfuse, false, ct);
}
