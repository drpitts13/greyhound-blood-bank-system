using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Admin;

// ---- Test definitions ----

public sealed record SubtestChoiceDto(string Code, string Label, ReactionPolarity? Polarity);

public sealed record SubtestDefinitionDto(
    long Id,
    string Code,
    string Name,
    SubtestResultType ResultType,
    IReadOnlyList<SubtestChoiceDto> Choices,
    int Version,
    bool IsActive,
    bool IsDraft,
    DateTime? EffectiveUtc,
    DateTime? RetiredUtc,
    string? ChangeReason)
{
    /// <summary>
    /// Catalog list. A blank name stays the subtest id.
    /// The subtest code is not a substitute, and this label is not the stored name.
    /// </summary>
    public string NameLabel => SubtestDefinitionLabel.Name(Id, Name);
}

public sealed record SaveSubtestDefinitionRequest(
    string Code,
    string Name,
    SubtestResultType ResultType,
    IReadOnlyList<SubtestChoiceDto>? Choices,
    string? ChangeReason);

public sealed record PanelSubtestAssignmentDto(
    string SubtestCode,
    bool Required,
    int SortOrder = 0,
    IReadOnlyList<string>? PhaseCodes = null);

public sealed record InterpretationLogicRowDto(
    string InterpretationKey,
    string Label,
    IReadOnlyDictionary<string, ReactionPolarity> SubtestExpectations,
    InterpretationMatchMode MatchMode = InterpretationMatchMode.AllMatch);

public sealed record PhaseDefinitionDto(
    long Id,
    string Code,
    string Name,
    int SortOrder,
    bool IncludeInInterpretation,
    bool IsCheckCell,
    string? ValidatesPhaseCode,
    int Version,
    bool IsActive,
    bool IsDraft,
    DateTime? EffectiveUtc,
    DateTime? RetiredUtc,
    string? ChangeReason)
{
    /// <summary>
    /// Catalog list. A blank name stays the phase id.
    /// The phase code is not a substitute, and this label is not the stored name.
    /// </summary>
    public string NameLabel => PhaseDefinitionLabel.Name(Id, Name);
}

public sealed record SavePhaseDefinitionRequest(
    string Code,
    string Name,
    int SortOrder,
    bool IncludeInInterpretation,
    bool IsCheckCell,
    string? ValidatesPhaseCode,
    string? ChangeReason);

public sealed record PhaseListItemDto(
    string Code,
    string Name,
    int SortOrder,
    bool IncludeInInterpretation,
    bool IsCheckCell,
    string? ValidatesPhaseCode);

/// <summary>Legacy inline panel row; retained for backward-compatible API responses.</summary>
public sealed record PanelSubtestDefinitionDto(
    string Code,
    string Label,
    bool Required,
    int SortOrder = 0);

public sealed record TestDefinitionDto(
    long Id,
    string Code,
    string Name,
    TestCategory Category,
    ResultValueType ResultValueType,
    string? AllowedResultValues,
    IReadOnlyList<PanelSubtestAssignmentDto> PanelSubtestAssignments,
    IReadOnlyList<InterpretationLogicRowDto> InterpretationLogic,
    string? RequiredSpecimenType,
    string? TestingMethod,
    string? PerformingDepartment,
    int SortOrder,
    bool Billable,
    string? ChargeCodeMapping,
    bool VerificationRequired,
    bool ContributesToAboRhHistory,
    bool ContributesToAntibodyHistory,
    bool ContributesToCompatibility,
    IReadOnlyList<string> BloodAttributeScopeCodes,
    BloodAttributeKind? BloodAttributeScopeKind,
    bool ContributesToUnitBloodAttributes,
    int Version,
    bool IsActive,
    bool IsDraft,
    DateTime? EffectiveUtc,
    DateTime? RetiredUtc,
    string? ChangeReason,
    TestResultShapeDto? ResultShape = null,
    string? LoincCode = null)
{
    /// <summary>
    /// Catalog list. A blank name stays the test id.
    /// The test code is not a substitute, and this label is not the stored name.
    /// </summary>
    public string NameLabel => TestDefinitionLabel.Name(Id, Name);
}

public sealed record SaveTestDefinitionRequest(
    string Code,
    string Name,
    TestCategory Category,
    ResultValueType ResultValueType,
    string? AllowedResultValues,
    IReadOnlyList<PanelSubtestAssignmentDto>? PanelSubtestAssignments,
    IReadOnlyList<InterpretationLogicRowDto>? InterpretationLogic,
    string? RequiredSpecimenType,
    string? TestingMethod,
    string? PerformingDepartment,
    int SortOrder,
    bool Billable,
    string? ChargeCodeMapping,
    bool VerificationRequired,
    bool ContributesToAboRhHistory,
    bool ContributesToAntibodyHistory,
    bool ContributesToCompatibility,
    IReadOnlyList<string>? BloodAttributeScopeCodes,
    BloodAttributeKind? BloodAttributeScopeKind,
    bool ContributesToUnitBloodAttributes,
    string? ChangeReason,
    TestResultShapeDto? ResultShape = null,
    string? LoincCode = null);

/// <summary>
/// Numeric settings (units, decimal places, reportable, reference, and critical limits) and titer settings (dilution
/// series, phase, endpoint grade, scoring). Only the part matching the test's result value type is kept.
/// </summary>
public sealed record TestResultShapeDto(
    string? ResultUnits = null,
    int? DecimalPlaces = null,
    decimal? ReportableLow = null,
    decimal? ReportableHigh = null,
    decimal? ReferenceLow = null,
    decimal? ReferenceHigh = null,
    decimal? CriticalLow = null,
    decimal? CriticalHigh = null,
    int? TiterStartDilution = null,
    int? TiterEndDilution = null,
    string? TiterPhaseCode = null,
    string? TiterEndpointMinGrade = null,
    bool TiterScored = false);

// ---- Test groupers ----

public sealed record TestGrouperMemberDto(string TestCode, int SortOrder = 0);

public sealed record TestGrouperDto(
    long Id,
    string Code,
    string Name,
    IReadOnlyList<TestGrouperMemberDto> Members,
    int Version,
    bool IsActive,
    bool IsDraft,
    DateTime? EffectiveUtc,
    DateTime? RetiredUtc,
    string? ChangeReason)
{
    /// <summary>
    /// Catalog list. A blank name stays the grouper id.
    /// The grouper code is not a substitute, and this label is not the stored name.
    /// </summary>
    public string NameLabel => TestGrouperLabel.Name(Id, Name);
}

public sealed record SaveTestGrouperRequest(
    string Code,
    string Name,
    IReadOnlyList<TestGrouperMemberDto>? Members,
    string? ChangeReason);

// ---- Reflex rules ----

public sealed record ReflexRuleDto(
    long Id,
    string Code,
    string Name,
    string TriggerTestCode,
    string TriggerResultValue,
    string ReflexTestCode,
    int Version,
    bool IsActive,
    bool IsDraft,
    DateTime? EffectiveUtc,
    DateTime? RetiredUtc,
    string? ChangeReason)
{
    /// <summary>
    /// Catalog list. A blank name stays the reflex rule id.
    /// The rule code is not a substitute, and this label is not the stored name.
    /// </summary>
    public string NameLabel => ReflexRuleLabel.Name(Id, Name);
}

public sealed record SaveReflexRuleRequest(
    string Code,
    string Name,
    string TriggerTestCode,
    string TriggerResultValue,
    string ReflexTestCode,
    string? ChangeReason);

// ---- Order and test rules ----

public sealed record RuleDefinitionDto(
    long Id,
    string Code,
    string Name,
    string? Description,
    RuleLevel Level,
    int Priority,
    bool StopOnMatch,
    string ConditionExpression,
    string ActionExpression,
    int Version,
    bool IsActive,
    bool IsDraft,
    DateTime? EffectiveUtc,
    DateTime? RetiredUtc,
    string? ChangeReason);

public sealed record SaveRuleDefinitionRequest(
    string Code,
    string Name,
    string? Description,
    RuleLevel Level,
    int Priority,
    bool StopOnMatch,
    string ConditionExpression,
    string ActionExpression,
    string? ChangeReason);

public sealed record ValidateRuleRequest(
    RuleLevel Level,
    string ConditionExpression,
    string ActionExpression);

public sealed record RuleMessageDto(string Code, string Severity, string Message);

public sealed record RuleValidationDto(
    bool IsValid,
    IReadOnlyList<RuleMessageDto> HardStops,
    IReadOnlyList<RuleMessageDto> Warnings,
    IReadOnlyList<string> ParsedActions);

public sealed record RuleAttributeDto(
    string Path,
    string Kind,
    string Description,
    string Example,
    string AvailableTo);

public sealed record RuleFunctionDto(
    string Name,
    string Kind,
    string Description,
    string Example,
    string AvailableTo);

public sealed record RuleActionDto(
    string Name,
    string Description,
    string Example,
    string AvailableTo);

public sealed record RuleOperatorDto(
    string Symbol,
    string Description,
    string Example);

/// <summary>Everything the rule authoring UI needs to describe one level's vocabulary.</summary>
public sealed record RuleVocabularyDto(
    RuleLevel Level,
    IReadOnlyList<RuleAttributeDto> Attributes,
    IReadOnlyList<RuleFunctionDto> Functions,
    IReadOnlyList<RuleActionDto> Actions);

/// <summary>
/// The complete authoring reference across both levels, generated from the rule catalog so
/// the help can never describe a vocabulary the engine does not actually support.
/// </summary>
public sealed record RuleHelpDto(
    IReadOnlyList<RuleAttributeDto> Attributes,
    IReadOnlyList<RuleFunctionDto> Functions,
    IReadOnlyList<RuleOperatorDto> Operators,
    IReadOnlyList<RuleActionDto> Actions);

// ---- Products ----

public sealed record ProductDefinitionDto(
    long Id,
    string ProductCode,
    string Name,
    ComponentClass ComponentClass,
    string? Category,
    int? DefaultShelfLifeHours,
    bool RequiresCrossmatch,
    bool RequiresAboMatch,
    bool RequiresRhMatch,
    bool RequiresRetype,
    string? Isbt128ProductCode,
    string? DefaultChargeCode,
    string? StorageRequirements,
    string? IssueRules,
    string? ReturnRules,
    string? ModificationRules,
    int Version,
    bool IsActive,
    IReadOnlyList<ProductAttributeAssignmentDto> Attributes,
    long? RhPositiveRetypeTestId = null,
    string? RhPositiveRetypeTestCode = null,
    string? RhPositiveRetypeTestName = null,
    long? RhNegativeRetypeTestId = null,
    string? RhNegativeRetypeTestCode = null,
    string? RhNegativeRetypeTestName = null,
    IReadOnlyList<ProductAboCompatibilityDto>? AboCompatibilities = null,
    IReadOnlyList<ProductRhCompatibilityDto>? RhCompatibilities = null)
{
    /// <summary>Units may be pooled across ABO/Rh (mixed-ABO pooling phase 3; cryoprecipitate only, OCD-094).</summary>
    public bool AllowMixedAboPool { get; init; }

    /// <summary>
    /// Charge-rule choice. The facility product code stays so the trigger key can be selected.
    /// A blank name stays the product id. The ISBT code is not used as the name.
    /// </summary>
    public string ChoiceLabel => ProductTypeLabel.ForChoice(Id, ProductCode, Name);

    /// <summary>
    /// Catalog list. A blank name stays the product id.
    /// The product code is not a substitute, and this label is not the stored name.
    /// </summary>
    public string NameLabel => ProductTypeLabel.Name(Id, Name);
}

public sealed record ProductAttributeAssignmentDto(long AttributeId, string Code, string Name, bool IsRequired);

public sealed record ProductAboCompatibilityDto(AboGroup PatientAbo, AboGroup UnitAbo, bool IsAllowed);

public sealed record ProductRhCompatibilityDto(
    RhCompatibilitySex SexGroup,
    RhType PatientRh,
    RhType UnitRh,
    bool IsAllowed);

public sealed record SaveProductDefinitionRequest(
    string ProductCode,
    string Name,
    ComponentClass ComponentClass,
    string? Category,
    int? DefaultShelfLifeHours,
    bool RequiresCrossmatch,
    bool RequiresAboMatch,
    bool RequiresRhMatch,
    bool RequiresRetype,
    string? Isbt128ProductCode,
    string? DefaultChargeCode,
    string? StorageRequirements,
    string? IssueRules,
    string? ReturnRules,
    string? ModificationRules,
    IReadOnlyList<ProductAttributeSelection>? Attributes,
    string? ChangeReason,
    long? RhPositiveRetypeTestId = null,
    long? RhNegativeRetypeTestId = null,
    IReadOnlyList<ProductAboCompatibilityDto>? AboCompatibilities = null,
    IReadOnlyList<ProductRhCompatibilityDto>? RhCompatibilities = null,
    bool AllowMixedAboPool = false);

public sealed record ProductAttributeSelection(long AttributeId, bool IsRequired);

public sealed record ProductAttributeDto(long Id, string Code, string Name, string? Description, bool IsActive);

/// <summary>Adds a product attribute (for example HbS negative) to the catalog the product form offers (loop 3 tick 185).</summary>
public sealed record CreateProductAttributeRequest(string Code, string Name, string? Description, string? ChangeReason);

// ---- Expiration modification codes ----

public sealed record ExpirationModificationCodeDto(
    long Id,
    string Code,
    int OffsetAmount,
    ExpirationOffsetUnit OffsetUnit,
    ExpirationRelativeTo RelativeTo,
    string? Description,
    int Version,
    bool IsActive)
{
    public string DisplayLabel => FormatLabel(Code, OffsetAmount, OffsetUnit, RelativeTo);

    /// <summary>Loop 3 tick 157: the offset in hours, so codes list shortest first (4H, 6H, 24H, 5D ...), not as text (14D, 24H, 28D, 3650D ...).</summary>
    public int OffsetHours => OffsetUnit == ExpirationOffsetUnit.Hours ? OffsetAmount : OffsetAmount * 24;

    /// <summary>Codes from modification first, then from collection, each shortest first.</summary>
    public static List<ExpirationModificationCodeDto> InTimeOrder(IEnumerable<ExpirationModificationCodeDto> codes) =>
        codes.OrderBy(c => c.RelativeTo == ExpirationRelativeTo.CollectionDateTime)
            .ThenBy(c => c.OffsetHours)
            .ThenBy(c => c.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static string FormatLabel(
        string code, int amount, ExpirationOffsetUnit unit, ExpirationRelativeTo relativeTo)
    {
        var unitWord = unit == ExpirationOffsetUnit.Hours
            ? (amount == 1 ? "hour" : "hours")
            : (amount == 1 ? "day" : "days");
        var from = relativeTo == ExpirationRelativeTo.ModificationDateTime ? "modification" : "collection";
        return $"{code} — {amount} {unitWord} from {from}";
    }
}

public sealed record SaveExpirationModificationCodeRequest(
    string Code,
    int OffsetAmount,
    ExpirationOffsetUnit OffsetUnit,
    ExpirationRelativeTo RelativeTo,
    string? Description,
    string? ChangeReason);

// ---- Modification rules ----

public sealed record ModificationRuleDto(
    long Id,
    string ModificationCode,
    long SourceProductTypeId,
    string SourceProductCode,
    ModificationType ModificationType,
    long TargetProductTypeId,
    string TargetProductCode,
    long ExpirationModificationCodeId,
    string ExpirationOffsetCode,
    ExpirationRelativeTo ExpirationRelativeTo,
    string? Description,
    int Version,
    bool IsActive);

public sealed record SaveModificationRuleRequest(
    string ModificationCode,
    long SourceProductTypeId,
    ModificationType ModificationType,
    long TargetProductTypeId,
    long ExpirationModificationCodeId,
    string? Description,
    string? ChangeReason);

// ---- ISBT product description codes ----

public sealed record IsbtProductCodeDto(
    long Id,
    string ProductDescriptionCode,
    string Description,
    string ComponentClass,
    string? Modifier,
    string? StorageRequirements,
    bool RequiresExtendedDivision,
    DateOnly? EffectiveDate,
    DateOnly? RetiredDate,
    string StandardVersion,
    bool IsPlaceholder,
    bool IsRetired);

public sealed record LicensedIsbtCatalogImportRequest(
    string StandardVersion,
    bool LicenseAcknowledgment,
    string? Reason,
    IReadOnlyList<LicensedIsbtProductCodeRow>? ProductCodes = null,
    IReadOnlyList<LicensedIsbtAboRhdRow>? AboRhdCodes = null);

public sealed record LicensedIsbtProductCodeRow(
    string ProductDescriptionCode,
    string Description,
    string ComponentClass = "Other",
    string? Modifier = null,
    string? StorageRequirements = null,
    bool RequiresExtendedDivision = false,
    DateOnly? EffectiveDate = null,
    DateOnly? RetiredDate = null);

public sealed record LicensedIsbtAboRhdRow(
    string Code,
    string Abo,
    string RhD,
    string? CollectionType = null,
    string? SpecialMessage = null,
    string? AdditionalPhenotype = null,
    DateOnly? EffectiveDate = null,
    DateOnly? RetiredDate = null);

public sealed record LicensedIsbtCatalogImportResult(
    string StandardVersion,
    int ProductCodesImported,
    int AboRhdCodesImported,
    int PlaceholdersReplaced);

public sealed record IccbbaExtractFileDto(
    string FileName,
    long SizeBytes,
    string Kind,
    string DirectoryPath);

public sealed record LicensedIsbtExtractImportRequest(
    string StandardVersion,
    bool LicenseAcknowledgment,
    string? Reason,
    IReadOnlyList<string>? DropFileNames = null);

public sealed record IccbbaExtractUploadFile(
    string FileName,
    string Content);

// ---- HL7 endpoints / interface setup ----

public sealed record InterfaceFieldMappingDto(
    string DataItemKey,
    string Hl7Path,
    bool IsRequired,
    string? DisplayName = null,
    string? Description = null);

public sealed record InterfaceDataItemDto(
    string Key,
    string DisplayName,
    string Description,
    string DefaultHl7Path,
    bool Required);

public sealed record InterfaceVendorDto(
    string Code,
    string Name,
    string Description,
    IReadOnlyList<InterfaceType> InterfaceTypes);

public sealed record InterfaceVendorConnectionDto(
    string? SendingApplication,
    string? SendingFacility,
    string? ReceivingApplication,
    string? ReceivingFacility);

public sealed record InterfaceVendorPresetDto(
    string VendorCode,
    string VendorName,
    InterfaceType InterfaceType,
    Hl7Direction Direction,
    InterfaceVendorConnectionDto Connection,
    IReadOnlyList<InterfaceFieldMappingDto> Mappings);

public sealed record Hl7EndpointDto(
    long Id,
    string Name,
    InterfaceType InterfaceType,
    Hl7Direction Direction,
    InterfaceTransport Transport,
    string? Host,
    int? Port,
    string? Path,
    string MessageTypes,
    string? MappingProfile,
    string? VendorCode,
    InterfaceMappingMode MappingMode,
    bool IsEnabled,
    string? Environment,
    string? SendingApplication,
    string? SendingFacility,
    string? ReceivingApplication,
    string? ReceivingFacility,
    int? AckTimeoutSeconds,
    int? MaxRetryCount,
    int? RetryDelaySeconds,
    string? MessageLoggingLevel,
    bool ReplayAllowed,
    int Version,
    IReadOnlyList<InterfaceFieldMappingDto> FieldMappings,
    Hl7TimestampConvention TimestampConvention = Hl7TimestampConvention.FacilityLocal);

public sealed record SaveHl7EndpointRequest(
    string Name,
    InterfaceType InterfaceType,
    Hl7Direction Direction,
    InterfaceTransport Transport,
    string? Host,
    int? Port,
    string? Path,
    string? MessageTypes,
    string? MappingProfile,
    string? VendorCode,
    InterfaceMappingMode MappingMode,
    string? Environment,
    string? SendingApplication,
    string? SendingFacility,
    string? ReceivingApplication,
    string? ReceivingFacility,
    int? AckTimeoutSeconds,
    int? MaxRetryCount,
    int? RetryDelaySeconds,
    string? MessageLoggingLevel,
    bool ReplayAllowed,
    IReadOnlyList<InterfaceFieldMappingDto>? FieldMappings,
    string? ChangeReason,
    Hl7TimestampConvention TimestampConvention = Hl7TimestampConvention.FacilityLocal);

public sealed record InterfaceValueTranslationDto(
    string InternalValue,
    string ExternalValue,
    InterfaceTranslationDirection Direction);

public sealed record InterfaceTranslationTableDto(
    string DataItemKey,
    string DisplayName,
    IReadOnlyList<InterfaceValueTranslationDto> Rows,
    // The scope shown: null for all interfaces, else one interface's override rows.
    long? EndpointId = null,
    // The local values this field may translate to; empty when any value is allowed.
    IReadOnlyList<InterfaceLocalValueDto>? LocalValues = null,
    // The all-interfaces rows, shown beside an interface's overrides.
    IReadOnlyList<InterfaceValueTranslationDto>? GlobalRows = null);

public sealed record SaveInterfaceTranslationsRequest(
    IReadOnlyList<InterfaceValueTranslationDto> Rows,
    string? ChangeReason,
    long? EndpointId = null);

/// <summary>A local value a field may translate to, with what it is ("Test", "Grouper", "Visit type"…).</summary>
public sealed record InterfaceLocalValueDto(string Value, string Label, string? Kind = null);

/// <summary>A translatable field for the admin list: its group and how many rows it has (all scopes).</summary>
public sealed record InterfaceTranslationFieldDto(string Key, string DisplayName, string Description, string Category, int RowCount, bool HasValueList);

/// <summary>The result of trying a value through the translations, as the interface would.</summary>
public sealed record InterfaceTranslationCheckDto(string Input, string Output, bool Translated, string? FromKey, bool FromInterfaceOverride, string? Note);

public sealed record InterfaceUnmappedValueDto(
    long Id,
    long? EndpointId,
    string? EndpointName,
    string DataItemKey,
    string DisplayName,
    string Value,
    InterfaceTranslationDirection Direction,
    DateTime FirstSeenUtc,
    DateTime LastSeenUtc,
    int Count,
    string? LastMessageControlId,
    DateTime? ResolvedUtc,
    string? ResolvedBy,
    string? ResolvedNote,
    // Set when the value came from an instrument rather than an EHR interface.
    long? InstrumentInterfaceId = null,
    string? InstrumentName = null)
{
    /// <summary>
    /// An inbound order code that is now the LIS's own test, grouper or product code, so it is used as it comes and needs
    /// no translation (end-user testing pass 204: RBC-LR and TNS were listed from messages that had processed,
    /// recorded before such codes stopped being listed in pass 147).
    /// </summary>
    public bool AlreadyLisCode { get; init; }

    /// <summary>
    /// An open inbound value that a translation saved since now covers: what it translates to (end-user testing pass 241:
    /// patient class I stayed unmapped after the seeded I → Inpatient row was added). Null otherwise.
    /// </summary>
    public string? NowTranslatedTo { get; init; }
}

// ---- Users & roles ----

public sealed record AdminUserDto(
    long Id,
    string UserName,
    string DisplayName,
    string? Email,
    bool IsActive,
    bool IsLocked,
    bool IsServiceAccount,
    DateTime? LastLoginUtc,
    IReadOnlyList<string> Roles);

public sealed record SaveUserRequest(
    string UserName,
    string DisplayName,
    string? Email,
    bool IsServiceAccount,
    IReadOnlyList<string>? Roles,
    string? ChangeReason);

public sealed record AssignRolesRequest(IReadOnlyList<string> Roles, string? ChangeReason);

/// <summary>A periodic review of who can sign in and with which roles; the note says what was checked and decided.</summary>
public sealed record RecordAccessReviewRequest(string? Note);

/// <summary>The latest recorded access review: when, by whom, the note, and how many active accounts it covered.</summary>
public sealed record AccessReviewDto(DateTime ReviewedUtc, string ReviewedBy, string Note, int ActiveAccounts);

public sealed record AdminRoleDto(long Id, string Name, string? Description, int SecurityLevel, IReadOnlyList<string> Permissions);

public sealed record SaveRoleRequest(string Name, string? Description, int SecurityLevel, IReadOnlyList<string> Permissions, string? ChangeReason);

public sealed record SetActiveRequest(bool Active, string? Reason);

public sealed record ReasonOnlyRequest(string? Reason);

public sealed record CloneRequest(string NewCode);

// ---- Change history ----

public sealed record ConfigHistoryDto(
    long Id,
    string EntityType,
    long? EntityId,
    int Version,
    ConfigChangeAction Action,
    string? OldValueJson,
    string? NewValueJson,
    string? ChangeReason,
    string ChangedBy,
    string? Workstation,
    DateTime ChangedUtc,
    string? Environment,
    bool IsDevMode);
