using System.Text.Json;
using System.Text.Json.Serialization;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Audit;
using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;

namespace BloodBankLIS.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Blood Bank LIS. Stamps audit metadata and
/// writes append-only <see cref="AuditEvent"/> rows for every entity insert/update/
/// delete within the same transaction as the change (see docs/architecture.md 4.1).
/// </summary>
public class BloodBankDbContext : DbContext, IUnitOfWork
{
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    private static readonly JsonSerializerOptions AuditJsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public BloodBankDbContext(DbContextOptions<BloodBankDbContext> options, IClock clock, ICurrentUser currentUser)
        : base(options)
    {
        _clock = clock;
        _currentUser = currentUser;
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Encounter> Encounters => Set<Encounter>();
    public DbSet<OrderingLocation> OrderingLocations => Set<OrderingLocation>();
    public DbSet<BloodSupplier> BloodSuppliers => Set<BloodSupplier>();
    public DbSet<BloodDelivery> BloodDeliveries => Set<BloodDelivery>();
    public DbSet<BloodDeliveryLine> BloodDeliveryLines => Set<BloodDeliveryLine>();
    public DbSet<OrderingProvider> OrderingProviders => Set<OrderingProvider>();
    public DbSet<Specimen> Specimens => Set<Specimen>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<OrderSpecimen> OrderSpecimens => Set<OrderSpecimen>();
    public DbSet<TestResult> TestResults => Set<TestResult>();
    public DbSet<PatientBloodTypeHistory> PatientBloodTypeHistory => Set<PatientBloodTypeHistory>();
    public DbSet<AntibodyHistory> AntibodyHistory => Set<AntibodyHistory>();
    public DbSet<AntigenProfile> AntigenProfiles => Set<AntigenProfile>();
    public DbSet<AntibodyPanelManufacturer> AntibodyPanelManufacturers => Set<AntibodyPanelManufacturer>();
    public DbSet<AntibodyPanelLot> AntibodyPanelLots => Set<AntibodyPanelLot>();
    public DbSet<AntibodyPanelCell> AntibodyPanelCells => Set<AntibodyPanelCell>();
    public DbSet<AntibodyPanelCellAntigen> AntibodyPanelCellAntigens => Set<AntibodyPanelCellAntigen>();
    public DbSet<AntibodyIdentificationWorkup> AntibodyIdentificationWorkups => Set<AntibodyIdentificationWorkup>();
    public DbSet<AntibodyIdentificationWorkupLot> AntibodyIdentificationWorkupLots => Set<AntibodyIdentificationWorkupLot>();
    public DbSet<AntibodyIdentificationReaction> AntibodyIdentificationReactions => Set<AntibodyIdentificationReaction>();
    public DbSet<AntibodyIdentificationFinding> AntibodyIdentificationFindings => Set<AntibodyIdentificationFinding>();
    public DbSet<UnitBloodAttribute> UnitBloodAttributes => Set<UnitBloodAttribute>();
    public DbSet<BloodUnit> BloodUnits => Set<BloodUnit>();
    public DbSet<ProductRetypeResult> ProductRetypeResults => Set<ProductRetypeResult>();
    public DbSet<ProductType> ProductTypes => Set<ProductType>();
    public DbSet<ProductAboCompatibility> ProductAboCompatibilities => Set<ProductAboCompatibility>();
    public DbSet<ProductRhCompatibility> ProductRhCompatibilities => Set<ProductRhCompatibility>();
    public DbSet<InventoryLocation> InventoryLocations => Set<InventoryLocation>();
    public DbSet<InventoryStatusHistory> InventoryStatusHistory => Set<InventoryStatusHistory>();
    public DbSet<Crossmatch> Crossmatches => Set<Crossmatch>();
    public DbSet<Allocation> Allocations => Set<Allocation>();
    public DbSet<Issue> Issues => Set<Issue>();
    public DbSet<Return> Returns => Set<Return>();
    public DbSet<TransfusionEvent> TransfusionEvents => Set<TransfusionEvent>();
    public DbSet<ReactionInvestigation> ReactionInvestigations => Set<ReactionInvestigation>();
    public DbSet<SpecialTransfusionRequirement> SpecialTransfusionRequirements => Set<SpecialTransfusionRequirement>();
    public DbSet<SpecialRequirementDefinition> SpecialRequirementDefinitions => Set<SpecialRequirementDefinition>();
    public DbSet<PatientIdentifier> PatientIdentifiers => Set<PatientIdentifier>();
    public DbSet<PatientMerge> PatientMerges => Set<PatientMerge>();
    public DbSet<PatientDuplicateDismissal> PatientDuplicateDismissals => Set<PatientDuplicateDismissal>();
    public DbSet<RhigEvaluation> RhigEvaluations => Set<RhigEvaluation>();
    public DbSet<RhigLot> RhigLots => Set<RhigLot>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<EquipmentCheck> EquipmentChecks => Set<EquipmentCheck>();
    public DbSet<EquipmentCheckRecord> EquipmentCheckRecords => Set<EquipmentCheckRecord>();
    public DbSet<SpecimenStorageEvent> SpecimenStorageEvents => Set<SpecimenStorageEvent>();
    public DbSet<PatientMergeMove> PatientMergeMoves => Set<PatientMergeMove>();
    public DbSet<LookbackNotification> LookbackNotifications => Set<LookbackNotification>();
    public DbSet<Deviation> Deviations => Set<Deviation>();
    public DbSet<ShiftHandoff> ShiftHandoffs => Set<ShiftHandoff>();
    public DbSet<DatElutionWorkup> DatElutionWorkups => Set<DatElutionWorkup>();
    public DbSet<DatElutionEluateFinding> DatElutionEluateFindings => Set<DatElutionEluateFinding>();
    public DbSet<MtpActivation> MtpActivations => Set<MtpActivation>();
    public DbSet<MtpPackDefinition> MtpPackDefinitions => Set<MtpPackDefinition>();
    public DbSet<TransportContainer> TransportContainers => Set<TransportContainer>();
    public DbSet<MtpPackRecord> MtpPackRecords => Set<MtpPackRecord>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<Override> Overrides => Set<Override>();
    public DbSet<InterfaceEndpoint> InterfaceEndpoints => Set<InterfaceEndpoint>();
    public DbSet<InterfaceFieldMapping> InterfaceFieldMappings => Set<InterfaceFieldMapping>();
    public DbSet<InterfaceValueTranslation> InterfaceValueTranslations => Set<InterfaceValueTranslation>();
    public DbSet<InterfaceUnmappedValue> InterfaceUnmappedValues => Set<InterfaceUnmappedValue>();
    public DbSet<Hl7MessageLog> Hl7Messages => Set<Hl7MessageLog>();
    public DbSet<InterfaceErrorQueueItem> InterfaceErrorQueue => Set<InterfaceErrorQueueItem>();
    public DbSet<PrintJob> PrintJobs => Set<PrintJob>();
    public DbSet<LabelLayout> LabelLayouts => Set<LabelLayout>();
    public DbSet<SpecimenLabelDesign> SpecimenLabelDesigns => Set<SpecimenLabelDesign>();
    public DbSet<DowntimeEpisode> DowntimeEpisodes => Set<DowntimeEpisode>();
    public DbSet<PtagIdentifier> PtagIdentifiers => Set<PtagIdentifier>();
    public DbSet<PdfPrinter> PdfPrinters => Set<PdfPrinter>();
    public DbSet<ZebraPrinter> ZebraPrinters => Set<ZebraPrinter>();
    public DbSet<ChargeCode> ChargeCodes => Set<ChargeCode>();
    public DbSet<ChargeRule> ChargeRules => Set<ChargeRule>();
    public DbSet<BillingEvent> BillingEvents => Set<BillingEvent>();
    public DbSet<TestServiceBilling> TestServiceBillings => Set<TestServiceBilling>();
    public DbSet<ProductBilling> ProductBillings => Set<ProductBilling>();
    public DbSet<ActionDefinition> ActionDefinitions => Set<ActionDefinition>();
    public DbSet<ActionBilling> ActionBillings => Set<ActionBilling>();
    public DbSet<OrderAction> OrderActions => Set<OrderAction>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<ElectronicSignature> ElectronicSignatures => Set<ElectronicSignature>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    // Admin configuration
    public DbSet<ConfigurationChangeHistory> ConfigurationChangeHistory => Set<ConfigurationChangeHistory>();
    public DbSet<BloodAttributeDefinition> BloodAttributeDefinitions => Set<BloodAttributeDefinition>();
    public DbSet<SpecimenTypeDefinition> SpecimenTypeDefinitions => Set<SpecimenTypeDefinition>();
    public DbSet<TestDefinition> TestDefinitions => Set<TestDefinition>();
    public DbSet<SubtestDefinition> SubtestDefinitions => Set<SubtestDefinition>();
    public DbSet<PhaseDefinition> PhaseDefinitions => Set<PhaseDefinition>();
    public DbSet<TestGrouper> TestGroupers => Set<TestGrouper>();
    public DbSet<ReflexRule> ReflexRules => Set<ReflexRule>();
    public DbSet<RuleDefinition> RuleDefinitions => Set<RuleDefinition>();
    public DbSet<RuleExecutionLog> RuleExecutionLogs => Set<RuleExecutionLog>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductAttributeAssignment> ProductAttributeAssignments => Set<ProductAttributeAssignment>();
    public DbSet<ExceptionDefinition> ExceptionDefinitions => Set<ExceptionDefinition>();
    public DbSet<CodedCommentDefinition> CodedCommentDefinitions => Set<CodedCommentDefinition>();
    public DbSet<OrderCancellationReason> OrderCancellationReasons => Set<OrderCancellationReason>();
    public DbSet<UnitDiscardReason> UnitDiscardReasons => Set<UnitDiscardReason>();
    public DbSet<SpecimenRejectionReason> SpecimenRejectionReasons => Set<SpecimenRejectionReason>();
    public DbSet<ReactionCatalogEntry> ReactionCatalogEntries => Set<ReactionCatalogEntry>();
    public DbSet<TransfusionIndicationCriterion> TransfusionIndicationCriteria => Set<TransfusionIndicationCriterion>();
    public DbSet<CrossmatchSettings> CrossmatchSettings => Set<CrossmatchSettings>();
    public DbSet<ReactionWorkupSettings> ReactionWorkupSettings => Set<ReactionWorkupSettings>();
    public DbSet<ExpirationModificationCode> ExpirationModificationCodes => Set<ExpirationModificationCode>();
    public DbSet<AutoThawProduct> AutoThawProducts => Set<AutoThawProduct>();
    public DbSet<AutoThawRequest> AutoThawRequests => Set<AutoThawRequest>();
    public DbSet<ModificationRule> ModificationRules => Set<ModificationRule>();
    public DbSet<UnitModification> UnitModifications => Set<UnitModification>();
    public DbSet<UnitModificationUnit> UnitModificationUnits => Set<UnitModificationUnit>();
    public DbSet<Reagent> Reagents => Set<Reagent>();
    public DbSet<ReagentLot> ReagentLots => Set<ReagentLot>();
    public DbSet<ReagentDailyQc> ReagentDailyQcs => Set<ReagentDailyQc>();
    public DbSet<TestResultReagentLot> TestResultReagentLots => Set<TestResultReagentLot>();
    public DbSet<TestResultEquipment> TestResultEquipment => Set<TestResultEquipment>();
    public DbSet<StorageTemperatureReading> StorageTemperatureReadings => Set<StorageTemperatureReading>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<RecentItem> RecentItems => Set<RecentItem>();
    public DbSet<PatientTransplant> PatientTransplants => Set<PatientTransplant>();
    public DbSet<HistoricalImportRow> HistoricalImportRows => Set<HistoricalImportRow>();
    public DbSet<BenchAssignment> BenchAssignments => Set<BenchAssignment>();
    public DbSet<AntibodyTiter> AntibodyTiters => Set<AntibodyTiter>();
    public DbSet<ReferenceSendOut> ReferenceSendOuts => Set<ReferenceSendOut>();
    public DbSet<CriticalResultDefinition> CriticalResultDefinitions => Set<CriticalResultDefinition>();
    public DbSet<CriticalResultNotice> CriticalResultNotices => Set<CriticalResultNotice>();
    public DbSet<OrderSet> OrderSets => Set<OrderSet>();
    public DbSet<SurgicalCase> SurgicalCases => Set<SurgicalCase>();

    public DbSet<BloodPickupRequest> BloodPickupRequests => Set<BloodPickupRequest>();

    public DbSet<TransfusionVital> TransfusionVitals => Set<TransfusionVital>();

    public DbSet<InventoryCount> InventoryCounts => Set<InventoryCount>();

    public DbSet<InventoryCountScan> InventoryCountScans => Set<InventoryCountScan>();

    public DbSet<InventoryCountLine> InventoryCountLines => Set<InventoryCountLine>();

    public DbSet<DerivativeProduct> DerivativeProducts => Set<DerivativeProduct>();

    public DbSet<DerivativeLot> DerivativeLots => Set<DerivativeLot>();

    public DbSet<DerivativeMove> DerivativeMoves => Set<DerivativeMove>();

    public DbSet<DeviationTask> DeviationTasks => Set<DeviationTask>();

    public DbSet<CompetencyDefinition> CompetencyDefinitions => Set<CompetencyDefinition>();

    public DbSet<CompetencyAssignment> CompetencyAssignments => Set<CompetencyAssignment>();

    public DbSet<CompetencyRecord> CompetencyRecords => Set<CompetencyRecord>();

    public DbSet<ReagentLotComparison> ReagentLotComparisons => Set<ReagentLotComparison>();

    public DbSet<QualityTarget> QualityTargets => Set<QualityTarget>();

    public DbSet<HemovigilanceTerm> HemovigilanceTerms => Set<HemovigilanceTerm>();

    public DbSet<ReportSchedule> ReportSchedules => Set<ReportSchedule>();

    public DbSet<StoredReport> StoredReports => Set<StoredReport>();

    public DbSet<RecordNote> RecordNotes => Set<RecordNote>();

    public DbSet<Announcement> Announcements => Set<Announcement>();

    public DbSet<AnnouncementReceipt> AnnouncementReceipts => Set<AnnouncementReceipt>();

    public DbSet<StaffTask> StaffTasks => Set<StaffTask>();

    public DbSet<RecordFile> RecordFiles => Set<RecordFile>();

    public DbSet<RecordFileContent> RecordFileContents => Set<RecordFileContent>();

    public DbSet<AccessKey> AccessKeys => Set<AccessKey>();

    public DbSet<TransfusionConsent> TransfusionConsents => Set<TransfusionConsent>();

    public DbSet<CordBloodWorkup> CordBloodWorkups => Set<CordBloodWorkup>();

    public DbSet<GenotypeReport> GenotypeReports => Set<GenotypeReport>();

    public DbSet<GenotypeFinding> GenotypeFindings => Set<GenotypeFinding>();

    public DbSet<PlateletResponse> PlateletResponses => Set<PlateletResponse>();

    public DbSet<PatientLabValue> PatientLabValues => Set<PatientLabValue>();

    public DbSet<TransfusionCarePlan> TransfusionCarePlans => Set<TransfusionCarePlan>();

    public DbSet<AdsorptionWorkup> AdsorptionWorkups => Set<AdsorptionWorkup>();

    public DbSet<SpecimenRejection> SpecimenRejections => Set<SpecimenRejection>();

    public DbSet<DowntimeEntry> DowntimeEntries => Set<DowntimeEntry>();

    public DbSet<PreparationTask> PreparationTasks => Set<PreparationTask>();

    public DbSet<OverrideReview> OverrideReviews => Set<OverrideReview>();

    public DbSet<StorageShelf> StorageShelves => Set<StorageShelf>();

    public DbSet<UnitOffer> UnitOffers => Set<UnitOffer>();

    public DbSet<DeliveryDiscrepancy> DeliveryDiscrepancies => Set<DeliveryDiscrepancy>();

    public DbSet<StandingOrder> StandingOrders => Set<StandingOrder>();

    public DbSet<StandingOrderLine> StandingOrderLines => Set<StandingOrderLine>();

    public DbSet<ProductCost> ProductCosts => Set<ProductCost>();

    public DbSet<SupplyItem> SupplyItems => Set<SupplyItem>();

    public DbSet<SupplyLot> SupplyLots => Set<SupplyLot>();

    public DbSet<SupplyMove> SupplyMoves => Set<SupplyMove>();

    public DbSet<MonitorDevice> MonitorDevices => Set<MonitorDevice>();

    public DbSet<TemperatureImport> TemperatureImports => Set<TemperatureImport>();

    public DbSet<ModificationRun> ModificationRuns => Set<ModificationRun>();

    public DbSet<ModificationRunUnit> ModificationRunUnits => Set<ModificationRunUnit>();

    public DbSet<Procedure> Procedures => Set<Procedure>();

    public DbSet<ProcedureVersion> ProcedureVersions => Set<ProcedureVersion>();

    public DbSet<ProcedureReader> ProcedureReaders => Set<ProcedureReader>();

    public DbSet<ProcedureReceipt> ProcedureReceipts => Set<ProcedureReceipt>();

    public DbSet<ProficiencySurvey> ProficiencySurveys => Set<ProficiencySurvey>();

    public DbSet<ProficiencyResult> ProficiencyResults => Set<ProficiencyResult>();

    public DbSet<InspectionForm> InspectionForms => Set<InspectionForm>();

    public DbSet<InspectionQuestion> InspectionQuestions => Set<InspectionQuestion>();

    public DbSet<Inspection> Inspections => Set<Inspection>();

    public DbSet<InspectionAnswer> InspectionAnswers => Set<InspectionAnswer>();

    public DbSet<HeldChange> HeldChanges => Set<HeldChange>();

    public DbSet<SetupSignOff> SetupSignOffs => Set<SetupSignOff>();

    public DbSet<ChartAccess> ChartAccesses => Set<ChartAccess>();

    public DbSet<AccessReview> AccessReviews => Set<AccessReview>();

    public DbSet<AccessReviewItem> AccessReviewItems => Set<AccessReviewItem>();

    public DbSet<RestoreTest> RestoreTests => Set<RestoreTest>();

    public DbSet<AuditChainCheck> AuditChainChecks => Set<AuditChainCheck>();

    public DbSet<DerivativeDispense> DerivativeDispenses => Set<DerivativeDispense>();
    public DbSet<DatabaseBackup> DatabaseBackups => Set<DatabaseBackup>();
    public DbSet<SupplierOrder> SupplierOrders => Set<SupplierOrder>();
    public DbSet<SupplierOrderLine> SupplierOrderLines => Set<SupplierOrderLine>();
    public DbSet<MinimumStockLevel> MinimumStockLevels => Set<MinimumStockLevel>();

    // ISBT 128 component identity / lookups / workflow
    public DbSet<BloodComponentRawScan> BloodComponentRawScans => Set<BloodComponentRawScan>();
    public DbSet<BloodComponentSpecialTest> BloodComponentSpecialTests => Set<BloodComponentSpecialTest>();
    public DbSet<BloodComponentScanSession> BloodComponentScanSessions => Set<BloodComponentScanSession>();
    public DbSet<BloodComponentScanSessionLine> BloodComponentScanSessionLines => Set<BloodComponentScanSessionLine>();
    public DbSet<IsbtAboRhdCode> IsbtAboRhdCodes => Set<IsbtAboRhdCode>();
    public DbSet<IsbtProductCode> IsbtProductCodes => Set<IsbtProductCode>();
    public DbSet<IsbtCollectionType> IsbtCollectionTypes => Set<IsbtCollectionType>();
    public DbSet<IsbtDataStructure> IsbtDataStructures => Set<IsbtDataStructure>();
    public DbSet<BloodComponentCompatibilityDecision> BloodComponentCompatibilityDecisions => Set<BloodComponentCompatibilityDecision>();
    public DbSet<BloodComponentIdentityCorrection> BloodComponentIdentityCorrections => Set<BloodComponentIdentityCorrection>();
    public DbSet<BloodComponentException> BloodComponentExceptions => Set<BloodComponentException>();
    public DbSet<CompatibilityRuleVersion> CompatibilityRuleVersions => Set<CompatibilityRuleVersion>();
    public DbSet<CompatibilityRule> CompatibilityRules => Set<CompatibilityRule>();
    public DbSet<InstrumentInterface> InstrumentInterfaces => Set<InstrumentInterface>();
    public DbSet<InstrumentConnection> InstrumentConnections => Set<InstrumentConnection>();
    public DbSet<InstrumentFieldMapping> InstrumentFieldMappings => Set<InstrumentFieldMapping>();
    public DbSet<InstrumentTestMapping> InstrumentTestMappings => Set<InstrumentTestMapping>();
    public DbSet<InstrumentValueTranslation> InstrumentValueTranslations => Set<InstrumentValueTranslation>();
    public DbSet<InstrumentInterfaceRule> InstrumentInterfaceRules => Set<InstrumentInterfaceRule>();
    public DbSet<InstrumentMessageLog> InstrumentMessages => Set<InstrumentMessageLog>();
    public DbSet<InstrumentInterfaceLog> InstrumentInterfaceLogs => Set<InstrumentInterfaceLog>();
    public DbSet<ReportDefinition> ReportDefinitions => Set<ReportDefinition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BloodBankDbContext).Assembly);

        // RowVersion concurrency: native rowversion on SQL Server, plain column elsewhere
        // (e.g. SQLite used by integration tests) so the model is provider-portable.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            var rowVersion = modelBuilder.Entity(entityType.ClrType).Property(nameof(BaseEntity.RowVersion));
            if (Database.IsSqlServer())
            {
                rowVersion.IsRowVersion();
            }
            else
            {
                rowVersion.IsConcurrencyToken(false);
            }
        }

        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RejectAuditEventMutations();
        await StampOverrideAuthorizersAsync(cancellationToken);
        ApplyAuditMetadata();
        var captures = CaptureAuditEntries();

        if (captures.Count == 0)
        {
            return await PersistWithAuditHashAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // If a transaction is already in progress (e.g. a multi-step workflow), reuse it.
        if (Database.CurrentTransaction is not null)
        {
            var inner = await PersistWithAuditHashAsync(acceptAllChangesOnSuccess, cancellationToken);
            AppendAuditEvents(captures);
            await PersistWithAuditHashAsync(acceptAllChangesOnSuccess, cancellationToken);
            return inner;
        }

        var strategy = Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            var result = await PersistWithAuditHashAsync(acceptAllChangesOnSuccess, cancellationToken);
            AppendAuditEvents(captures);
            await PersistWithAuditHashAsync(acceptAllChangesOnSuccess, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        // Route synchronous saves through the async pipeline to keep one audit path.
        return SaveChangesAsync(acceptAllChangesOnSuccess).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Records, on each new override, how its typed authorizer matched the active provider and user
    /// directory at that moment. Done here so every service that records an override is covered.
    /// </summary>
    private async Task StampOverrideAuthorizersAsync(CancellationToken cancellationToken)
    {
        var pending = ChangeTracker.Entries<Override>()
            .Where(e => e.State == EntityState.Added && e.Entity.AuthorizerMatch is null)
            .Select(e => e.Entity)
            .ToList();
        if (pending.Count == 0)
        {
            return;
        }

        var providers = (await OrderingProviders.AsNoTracking()
                .Where(p => p.IsActive)
                .Select(p => new { p.ProviderId, p.Name, p.SourceSystem })
                .ToListAsync(cancellationToken))
            .Select(p => new AuthorizerDirectoryRule.Entry(p.ProviderId, p.Name, OutsideProviderRule.IsOutside(p.SourceSystem)))
            .ToList();
        var users = (await Users.AsNoTracking()
                .Where(u => u.IsActive && !u.IsServiceAccount)
                .Select(u => new { u.UserName, u.DisplayName })
                .ToListAsync(cancellationToken))
            .Select(u => new AuthorizerDirectoryRule.Entry(u.UserName, u.DisplayName))
            .ToList();
        foreach (var row in pending)
        {
            var match = AuthorizerDirectoryRule.Match(row.AuthorizedBy, providers, users);
            row.AuthorizerMatch = match.Match;
            row.AuthorizerReference = match.Reference;
        }
    }

    private void RejectAuditEventMutations()
    {
        foreach (var entry in ChangeTracker.Entries<AuditEvent>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                throw new InvalidOperationException("AuditEvent records are append-only and cannot be updated or deleted.");
            }
        }
    }

    private void ApplyAuditMetadata()
    {
        var now = _clock.UtcNow;
        var user = _currentUser.UserName;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted
                && IsStrictAppendOnly(entry.Entity.GetType()))
            {
                throw new InvalidOperationException(
                    $"{entry.Entity.GetType().Name} records are append-only and cannot be {entry.State}.");
            }

            if (entry.State == EntityState.Deleted
                && IsDeleteProtected(entry.Entity.GetType()))
            {
                throw new InvalidOperationException(
                    $"{entry.Entity.GetType().Name} records cannot be deleted.");
            }

            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedUtc = now;
                    entry.Entity.CreatedBy = user;
                    break;
                case EntityState.Modified:
                    entry.Entity.ModifiedUtc = now;
                    entry.Entity.ModifiedBy = user;
                    break;
            }
        }
    }

    private List<AuditCapture> CaptureAuditEntries()
    {
        var captures = new List<AuditCapture>();

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            var eventType = entry.State switch
            {
                EntityState.Added => (AuditEventType?)AuditEventType.Create,
                EntityState.Modified => AuditEventType.Update,
                EntityState.Deleted => AuditEventType.Delete,
                _ => null
            };

            if (eventType is null || entry.Entity is AuthSession or IUserInterfaceState or ChartAccess)
            {
                continue;
            }

            var oldValues = entry.State is EntityState.Modified or EntityState.Deleted
                ? SerializeValues(entry.OriginalValues)
                : null;

            captures.Add(new AuditCapture(entry, eventType.Value, entry.Entity.GetType().Name, oldValues));
        }

        return captures;
    }

    private async Task<int> PersistWithAuditHashAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken)
    {
        const int maxAttempts = 5;
        for (var attempt = 1; ; attempt++)
        {
            StampAuditHashChain();
            try
            {
                return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            }
            catch (DbUpdateException ex) when (attempt < maxAttempts && IsAuditHashConflict(ex))
            {
                foreach (var entry in ChangeTracker.Entries<AuditEvent>())
                {
                    if (entry.State == EntityState.Added)
                    {
                        entry.Entity.PreviousHash = null;
                        entry.Entity.RecordHash = null;
                    }
                }
            }
        }
    }

    private void StampAuditHashChain()
    {
        var pending = ChangeTracker.Entries<AuditEvent>()
            .Where(e => e.State == EntityState.Added && string.IsNullOrWhiteSpace(e.Entity.RecordHash))
            .Select(e => e.Entity)
            .ToList();
        if (pending.Count == 0)
        {
            return;
        }

        var previous = LoadPersistedChainTip();

        foreach (var evt in pending)
        {
            evt.PreviousHash = previous;
            evt.RecordHash = AuditHashChainRule.ComputeRecordHash(evt);
            previous = evt.RecordHash;
        }
    }

    /// <summary>
    /// Reads the committed (or same-transaction) tip via SQL so Added tracker
    /// rows with Id 0 cannot hide the real last hash. Newest first: the tip is the
    /// last row written, so a save does not scan the whole audit trail to find it.
    /// </summary>
    private string LoadPersistedChainTip()
    {
        var sqlite = string.Equals(
            Database.ProviderName,
            "Microsoft.EntityFrameworkCore.Sqlite",
            StringComparison.Ordinal);
        var sql = sqlite
            ? """
              SELECT a.RecordHash
              FROM AuditEvents a
              WHERE a.RecordHash IS NOT NULL AND a.RecordHash <> ''
                AND NOT EXISTS (
                    SELECT 1 FROM AuditEvents c WHERE c.PreviousHash = a.RecordHash)
              ORDER BY a.Id DESC
              LIMIT 1
              """
            : """
              SELECT TOP 1 a.RecordHash
              FROM AuditEvents a
              WHERE a.RecordHash IS NOT NULL AND a.RecordHash <> ''
                AND NOT EXISTS (
                    SELECT 1 FROM AuditEvents c WHERE c.PreviousHash = a.RecordHash)
              ORDER BY a.Id DESC
              """;

        var connection = Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            connection.Open();
        }

        try
        {
            using var command = connection.CreateCommand();
            command.Transaction = Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = sql;
            var result = command.ExecuteScalar();
            var tip = result as string ?? result?.ToString();
            return string.IsNullOrWhiteSpace(tip) ? AuditHashChainRule.GenesisPreviousHash : tip;
        }
        finally
        {
            if (openedHere)
            {
                connection.Close();
            }
        }
    }

    private static bool IsAuditHashConflict(DbUpdateException exception)
    {
        if (exception.Entries.Any(e => e.Entity is AuditEvent))
        {
            return true;
        }

        var text = exception.InnerException?.Message ?? exception.Message;
        return text.Contains("PreviousHash", StringComparison.OrdinalIgnoreCase)
            || text.Contains("RecordHash", StringComparison.OrdinalIgnoreCase)
            || text.Contains("IX_AuditEvents_PreviousHash", StringComparison.OrdinalIgnoreCase)
            || text.Contains("IX_AuditEvents_RecordHash", StringComparison.OrdinalIgnoreCase);
    }

    private void AppendAuditEvents(IEnumerable<AuditCapture> captures)
    {
        var now = _clock.UtcNow;

        foreach (var capture in captures)
        {
            var newValues = capture.EventType == AuditEventType.Delete
                ? null
                : SerializeValues(capture.Entry.CurrentValues);

            AuditEvents.Add(new AuditEvent
            {
                EventType = capture.EventType,
                EntityType = capture.EntityType,
                EntityId = ((BaseEntity)capture.Entry.Entity).Id,
                UserName = _currentUser.UserName,
                Workstation = _currentUser.Workstation,
                OccurredUtc = now,
                OldValueJson = capture.OldValues,
                NewValueJson = newValues
            });
        }
    }

    /// <summary>Never copied into the audit trail, where anyone who reads the trail could see them.</summary>
    private static readonly HashSet<string> SecretProperties =
        [nameof(User.PasswordHash), nameof(User.PinHash), nameof(AccessKey.KeyHash), nameof(User.TotpSecretProtected), nameof(User.TotpPendingSecretProtected)];

    private static string SerializeValues(PropertyValues values)
    {
        var snapshot = new Dictionary<string, object?>();
        foreach (var property in values.Properties)
        {
            // Stored files are too big for the trail, and their size and name are recorded anyway.
            if (property.Name == nameof(BaseEntity.RowVersion) || property.ClrType == typeof(byte[]))
            {
                continue;
            }

            if (SecretProperties.Contains(property.Name))
            {
                snapshot[property.Name] = values[property.Name] is null ? null : "(hidden)";
                continue;
            }

            snapshot[property.Name] = values[property.Name];
        }

        return JsonSerializer.Serialize(snapshot, AuditJsonOptions);
    }

    private static bool IsStrictAppendOnly(Type type) =>
        type == typeof(InventoryStatusHistory)
        || type == typeof(ConfigurationChangeHistory);

    private static bool IsDeleteProtected(Type type) =>
        IsStrictAppendOnly(type)
        || type == typeof(ElectronicSignature)
        || type == typeof(PatientBloodTypeHistory)
        || type == typeof(AntibodyHistory)
        || type == typeof(LookbackNotification)
        || type == typeof(ReactionInvestigation)
        || type == typeof(SpecialTransfusionRequirement)
        || type == typeof(AuthSession);

    private sealed record AuditCapture(
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry Entry,
        AuditEventType EventType,
        string EntityType,
        string? OldValues);
}
