using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Audit;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Application.Quality;
using BloodBankLIS.Application.Billing;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Desk;
using BloodBankLIS.Application.Supply;
using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Application.Inventory;
using BloodBankLIS.Application.Isbt128;
using BloodBankLIS.Application.Issuing;
using BloodBankLIS.Application.Modifications;
using BloodBankLIS.Application.Reporting;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Application.Rules;
using BloodBankLIS.Application.Services;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Application.Specimens;
using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Identity;
using BloodBankLIS.Domain.Isbt128;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Common;
using BloodBankLIS.Infrastructure.Identity;
using BloodBankLIS.Infrastructure.Isbt128;
using BloodBankLIS.Infrastructure.Persistence;
using BloodBankLIS.Infrastructure.Reporting;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BloodBankLIS.Infrastructure;

/// <summary>
/// Registers the infrastructure services (DbContext, repositories, unit of work,
/// audit writer, clock) for the composition root.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string provider = DatabaseOptions.SqlServer)
    {
        services.AddDbContext<BloodBankDbContext>(options =>
        {
            if (string.Equals(provider, DatabaseOptions.Sqlite, StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(connectionString);
            }
        });

        // The unit of work is the same scoped DbContext instance, so entity changes
        // and their audit events commit together.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<BloodBankDbContext>());
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IInterfaceFieldMappingRepository, InterfaceFieldMappingRepository>();
        services.AddScoped<IInterfaceValueTranslationRepository, InterfaceValueTranslationRepository>();
        services.AddScoped(typeof(EntityCrudService<>));
        services.AddScoped<IReportDefinitionStore, ReportDefinitionStore>();
        services.AddScoped<IReportSourceReader, EfReportSourceReader>();
        services.AddScoped<IReportSqlExecutor, AdoReportSqlExecutor>();
        services.AddScoped<ReportService>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<IAuditQuery, AuditQuery>();
        services.AddScoped<IConfigurationHistoryWriter, ConfigurationHistoryWriter>();
        services.AddScoped<IIdentityAdminStore, IdentityAdminStore>();

        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IDeliveryLineStore, DeliveryLineStore>();
        services.AddScoped<DeliveryService>();
        services.AddScoped<InventoryService>();
        services.AddScoped<UnitActivityService>();
        services.AddScoped<ProductRetypeService>();
        services.AddScoped<BloodProductModificationService>();
        services.AddScoped<ReagentQcService>();
        services.AddScoped<StorageTemperatureService>();
        services.AddScoped<StockParService>();
        services.AddScoped<UtilizationService>();
        services.AddScoped<AlertService>();
        services.AddScoped<UserPreferenceService>();
        services.AddScoped<RecordSearchService>();
        services.AddScoped<AlertScanner>();
        services.AddScoped<SupplierOrderService>();
        services.AddScoped<DatabaseBackupService>();
        services.AddScoped<TransfusionIndicationService>();
        services.AddScoped<TransfusionIndicationAdminService>();
        services.AddSingleton<IDinCheckCharacterValidator, Iso7064Mod37_2DinCheckCharacterValidator>();
        services.AddScoped<FacilityPolicyService>();
        services.AddScoped<SpecialRequirementService>();
        services.AddScoped<LookbackService>();
        services.AddScoped<ReactionInvestigationService>();
        services.AddScoped<DeviationService>();
        services.AddScoped<ShiftHandoffService>();
        services.AddScoped<SupervisorQueueService>();
        services.AddScoped<DatElutionWorkupService>();
        services.AddScoped<DowntimeReconciliationService>();
        services.AddScoped<IsbtLookupCatalog>();
        services.AddScoped<IsbtParsingService>();
        services.AddScoped<ScanSessionService>();
        services.AddScoped<ManualComponentEntryService>();
        services.AddScoped<ComponentIdentityCorrectionService>();
        services.AddScoped<CompatibilityRulesEngine>();
        services.AddScoped<PatientHistoricalAliasWriter>();
        services.AddScoped<PatientService>();
        services.AddScoped<PatientMergeService>();
        services.AddScoped<PatientTransplantService>();
        services.AddScoped<DuplicatePatientService>();
        services.AddScoped<PatientTimelineService>();
        services.AddScoped<AntibodyCardService>();
        services.AddScoped<HistoricalImportService>();
        services.AddScoped<PatientLinkedTables>();
        services.AddScoped<BenchAssignmentService>();
        services.AddScoped<AntibodyTiterService>();
        services.AddScoped<ReferenceSendOutService>();
        services.AddScoped<SpecimenStorageService>();
        services.AddScoped<TurnaroundService>();
        services.AddScoped<CriticalResultService>();
        services.AddScoped<OrderSetService>();
        services.AddScoped<SurgicalCaseService>();
        services.AddScoped<MassiveTransfusionService>();
        services.AddScoped<PickupRequestService>();
        services.AddScoped<CoolerService>();
        services.AddScoped<TransfusionVitalsService>();
        services.AddScoped<UnitFinderService>();
        services.AddScoped<InventoryCountService>();
        services.AddScoped<ParForecastService>();
        services.AddScoped<DonationListService>();
        services.AddScoped<DerivativeService>();
        services.AddScoped<DeviationCapaService>();
        services.AddScoped<EquipmentService>();
        services.AddScoped<CompetencyService>();
        services.AddScoped<ReagentTrendService>();
        services.AddScoped<QualityIndicatorService>();
        services.AddScoped<HemovigilanceService>();
        services.AddScoped<ReportScheduleService>();
        services.AddScoped<DowntimePacketService>();
        services.AddScoped<RecordLinks>();
        services.AddScoped<RecordNoteService>();
        services.AddScoped<AnnouncementService>();
        services.AddScoped<StaffTaskService>();
        services.AddScoped<RecordFileService>();
        services.AddScoped<AccessKeyService>();
        services.AddScoped<WallService>();
        services.AddScoped<ConsentService>();
        services.AddScoped<MaternalService>();
        services.AddScoped<GenotypeService>();
        services.AddScoped<LabValueService>();
        services.AddScoped<PlateletResponseService>();
        services.AddScoped<CarePlanService>();
        services.AddScoped<AdsorptionService>();
        services.AddScoped<SpecimenFollowUpService>();
        services.AddScoped<DowntimeEntryService>();
        services.AddScoped<HoldService>();
        services.AddScoped<PreparationService>();
        services.AddScoped<WardStatusService>();
        services.AddScoped<OverrideReviewService>();
        services.AddScoped<ShelfService>();
        services.AddScoped<UnitOfferService>();
        services.AddScoped<DeliveryDiscrepancyService>();
        services.AddScoped<StandingOrderService>();
        services.AddScoped<ProductCostService>();
        services.AddScoped<SupplyService>();
        services.AddScoped<TemperatureImportService>();
        services.AddScoped<ModificationRunService>();
        services.AddScoped<ProcedureService>();
        services.AddScoped<ProficiencyService>();
        services.AddScoped<InspectionService>();
        services.AddScoped<QualityWatchService>();
        services.AddScoped<TransfusionUseService>();
        services.AddScoped<WorkloadService>();
        services.AddScoped<Configuration.ConfigurationTransferService>();
        services.AddScoped<Configuration.SetupService>();
        services.AddScoped<RestoreTestService>();
        services.AddSingleton<Application.Governance.ChartAccessMemory>();
        services.AddScoped<Application.Governance.ChartAccessService>();
        services.AddScoped<Application.Governance.AccessReviewService>();
        services.AddScoped<Application.Governance.AdminWatchService>();
        services.AddScoped<AuditChainService>();
        services.AddScoped<IDiscardReader, DiscardReader>();
        services.AddScoped<IStoredReportStore, StoredReportStore>();
        services.AddScoped<BenchWorksheetService>();
        services.AddScoped<BatchResultService>();
        services.AddScoped<SpecimenService>();
        services.AddScoped<ExpiredSpecimenOrderService>();
        services.AddScoped<OrderingProviderService>();
        services.AddScoped<OrderingLocationService>();
        services.AddScoped<EncounterService>();
        services.AddScoped<RuleEngineService>();
        services.AddScoped<OrderService>();
        services.AddScoped<PatientProductHistoryService>();
        services.AddScoped<PatientTestHistoryService>();
        services.AddScoped<AutoThawService>();
        services.AddScoped<PatientAllocationService>();
        services.AddScoped<UnitAntigenTypingService>();
        services.AddScoped<ResultService>();
        services.AddScoped<TestWorklistService>();
        services.AddScoped<ImmunohematologyService>();
        services.AddScoped<AntibodyIdentificationService>();
        services.AddScoped<BloodAttributeCompatLoader>();
        services.AddScoped<AntibodyScreenCompatLoader>();
        services.AddScoped<CompatibilityService>();
        services.AddScoped<ElectronicCrossmatchEligibilityService>();
        services.AddScoped<IssuingService>();
        services.AddScoped<FinalDispositionBoardService>();
        services.AddScoped<InterfaceTransfusionService>();
        services.AddScoped<BillingService>();
        services.TryAddScoped<IBillingInterfacePublisher, NoOpBillingInterfacePublisher>();

        // Admin configuration services.
        services.AddScoped<TestDefinitionAdminService>();
        services.AddScoped<BloodAttributeAdminService>();
        services.AddScoped<SpecialRequirementAdminService>();
        services.AddScoped<AntibodyPanelLotAdminService>();
        services.AddScoped<SpecimenTypeAdminService>();
        services.AddScoped<SubtestDefinitionAdminService>();
        services.AddScoped<PhaseDefinitionAdminService>();
        services.AddScoped<TestGrouperAdminService>();
        services.AddScoped<ReflexRuleAdminService>();
        services.AddScoped<RuleDefinitionAdminService>();
        services.AddScoped<ProductAdminService>();
        services.AddScoped<ModificationRuleAdminService>();
        services.AddScoped<ExpirationModificationCodeAdminService>();
        services.AddScoped<AutoThawProductAdminService>();
        services.AddScoped<IsbtProductCodeAdminService>();
        services.TryAddSingleton<IIccbbaExtractDirectory>(sp =>
            IccbbaExtractDirectory.FromConfiguration(sp.GetService<IConfiguration>()));
        services.AddScoped<OrderingProviderAdminService>();
        services.AddScoped<OrderingLocationAdminService>();
        services.AddScoped<BloodSupplierAdminService>();
        services.AddScoped<PrinterCatalogAdminService>();
        services.AddScoped<LabelLayoutAdminService>();
        services.TryAddSingleton<IInstalledPrinterCatalog, Printing.EmptyInstalledPrinterCatalog>();
        services.AddScoped<InventoryLocationAdminService>();
        services.AddScoped<FacilityPolicyAdminService>();
        services.AddScoped<CrossmatchSettingsAdminService>();
        services.AddScoped<CrossmatchSettingsReader>();
        services.AddScoped<CrossmatchAttachmentService>();
        services.AddScoped<CompatibilityRuleAdminService>();
        services.AddScoped<ChargeCodeAdminService>();
        services.AddScoped<ChargeRuleAdminService>();
        services.AddScoped<TestServiceBillingAdminService>();
        services.AddScoped<ProductBillingAdminService>();
        services.AddScoped<ActionDefinitionAdminService>();
        services.AddScoped<ActionBillingAdminService>();
        services.AddScoped<ExceptionDefinitionAdminService>();
        services.AddScoped<CodedCommentAdminService>();
        services.AddScoped<OrderCancellationReasonAdminService>();
        services.AddScoped<UnitDiscardReasonAdminService>();
        services.AddScoped<Hl7ConfigAdminService>();
        services.AddScoped<InterfaceTranslationAdminService>();
        services.AddScoped<IInstrumentInterfaceRepository, InstrumentInterfaceRepository>();
        services.AddScoped<InstrumentInterfaceAdminService>();
        services.AddSingleton<IInstrumentRuntimeStatus, BloodBankLIS.Infrastructure.Instruments.InstrumentRuntimeStatus>();
        services.AddScoped<UserAdminService>();
        services.TryAddSingleton(new AuthSessionOptions());
        services.AddScoped<IAuthSessionService, AuthSessionService>();
        services.AddScoped<MfaService>();
        services.AddScoped<IConfigurationHistoryReader, ConfigurationHistoryReader>();

        services.AddSingleton<IClock, SystemClock>();
        // Default environment descriptor; the host (API/Web) overrides with the real one.
        services.TryAddSingleton<IEnvironmentInfo>(new StaticEnvironmentInfo());
        services.TryAddCurrentUser();

        return services;
    }

    private static void TryAddCurrentUser(this IServiceCollection services)
    {
        // Phase 1 default identity; replaced by a request-scoped resolver in the Security phase.
        services.AddScoped<ICurrentUser>(_ => new StaticCurrentUser("api-user", Environment.MachineName));
    }
}
