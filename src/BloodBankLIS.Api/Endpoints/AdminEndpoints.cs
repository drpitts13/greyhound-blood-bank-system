using BloodBankLIS.Api.Approval;
using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Application.Printing;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Printing.Delivery;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>
/// Admin configuration endpoints (versioned, validated, audited). All routes are
/// permission-gated: reads require <c>admin.config.view</c>; writes require the
/// area-specific manage permission; activation requires <c>admin.config.activate</c>.
/// </summary>
public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        MapTests(app);
        MapBloodAttributes(app);
        MapSpecialRequirements(app);
        MapAntibodyPanelLots(app);
        MapSpecimenTypes(app);
        MapSubtests(app);
        MapPhases(app);
        MapTestGroupers(app);
        MapReflexRules(app);
        MapRules(app);
        MapProducts(app);
        MapModificationRules(app);
        MapExpirationModificationCodes(app);
        MapAutoThawProducts(app);
        MapIsbtProductCodes(app);
        MapProviders(app);
        MapLocations(app);
        MapBloodSuppliers(app);
        MapInventoryLocations(app);
        MapFacilityPolicies(app);
        MapCrossmatchSettings(app);
        MapReactionWorkupSettings(app);
        MapChargeCodes(app);
        MapChargeRules(app);
        MapTestServiceBillings(app);
        MapProductBillings(app);
        MapActions(app);
        MapActionBillings(app);
        MapExceptions(app);
        MapCodedComments(app);
        MapOrderCancellationReasons(app);
        MapUnitDiscardReasons(app);
        MapSpecimenRejectionReasons(app);
        MapReactionCatalog(app);
        MapCompatibilityRules(app);
        MapHl7(app);
        MapInstruments(app);
        MapPrinters(app);
        MapLabelLayouts(app);
        MapSpecimenLabelDesigns(app);
        MapUsersAndRoles(app);
        MapHistory(app);
    }

    private static void MapTests(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/tests").WithMetadata(new HoldForApproval("Tests")).WithTags("Admin: Tests").RequireAuthenticatedUser();

        group.MapGet("", async (TestDefinitionAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, TestDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Test definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveTestDefinitionRequest req, TestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPut("/{id:long}", async (long id, SaveTestDefinitionRequest req, TestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, TestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, TestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/clone", async (long id, CloneRequest req, TestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.CloneAsync(id, req.NewCode, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);
    }

    private static void MapBloodAttributes(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/blood-attributes").WithMetadata(new HoldForApproval("Clinical rules")).WithTags("Admin: Blood Attributes").RequireAuthenticatedUser();

        group.MapGet("", async (BloodAttributeAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, BloodAttributeAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Blood attribute definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveBloodAttributeDefinitionRequest req, BloodAttributeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveBloodAttributeDefinitionRequest req, BloodAttributeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, BloodAttributeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, BloodAttributeAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapSpecialRequirements(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/special-requirements").WithMetadata(new HoldForApproval("Clinical rules")).WithTags("Admin: Special Requirements").RequireAuthenticatedUser();

        group.MapGet("", async (SpecialRequirementAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, SpecialRequirementAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Special requirement definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveSpecialRequirementDefinitionRequest req, SpecialRequirementAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveSpecialRequirementDefinitionRequest req, SpecialRequirementAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, SpecialRequirementAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, SpecialRequirementAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapAntibodyPanelLots(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/antibody-panel-lots").WithTags("Admin: Antibody Panel Lots").RequireAuthenticatedUser();

        group.MapGet("", async (AntibodyPanelLotAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        // Lots to replace soon (Cycle 707): the bench sees it on the home card too, so immuno.record may read it.
        group.MapGet("/supply", async (AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListSupplyAsync(ct)))
            .RequireAnyPermission(PermissionCodes.AdminConfigView, PermissionCodes.ImmunoRecord);

        group.MapGet("/{id:long}", async (long id, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
        {
            var lot = await svc.GetAsync(id, ct);
            return lot is null ? Results.NotFound() : Results.Ok(lot);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/manufacturers", async (AntibodyPanelLotAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListManufacturersAsync(includeInactive ?? false, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/manufacturers/{id:long}", async (long id, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
        {
            var manufacturer = await svc.GetManufacturerAsync(id, ct);
            return manufacturer is null ? Results.NotFound() : Results.Ok(manufacturer);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("/manufacturers", async (CreateAntibodyPanelManufacturerRequest request, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateManufacturerAsync(request, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/manufacturers/{id:long}", async (long id, RenameAntibodyPanelManufacturerRequest request, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.RenameManufacturerAsync(id, request, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/manufacturers/{id:long}/activate", async (long id, ReasonOnlyRequest? req, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateManufacturerAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/manufacturers/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.DeactivateManufacturerAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("", async (CreateAntibodyPanelLotRequest request, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(request, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        // Correct a lot's antigram before any workup uses it (Cycle 706).
        group.MapPut("/{id:long}/details", async (long id, UpdateAntibodyPanelLotDetailsRequest request, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateDetailsAsync(id, request, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/antigram", async (long id, CorrectAntibodyPanelLotAntigramRequest request, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CorrectAntigramAsync(id, request, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, AntibodyPanelLotAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapSpecimenTypes(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/specimen-types").WithMetadata(new HoldForApproval("Tests")).WithTags("Admin: Specimen Types").RequireAuthenticatedUser();

        group.MapGet("", async (SpecimenTypeAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, SpecimenTypeAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Specimen type definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveSpecimenTypeDefinitionRequest req, SpecimenTypeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveSpecimenTypeDefinitionRequest req, SpecimenTypeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, SpecimenTypeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, SpecimenTypeAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapSubtests(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/subtests").WithMetadata(new HoldForApproval("Tests")).WithTags("Admin: Subtests").RequireAuthenticatedUser();

        group.MapGet("", async (SubtestDefinitionAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, SubtestDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Subtest definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveSubtestDefinitionRequest req, SubtestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPut("/{id:long}", async (long id, SaveSubtestDefinitionRequest req, SubtestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, SubtestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, SubtestDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapPhases(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/phases").WithMetadata(new HoldForApproval("Tests")).WithTags("Admin: Phases").RequireAuthenticatedUser();

        group.MapGet("", async (PhaseDefinitionAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, PhaseDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Phase definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SavePhaseDefinitionRequest req, PhaseDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPut("/{id:long}", async (long id, SavePhaseDefinitionRequest req, PhaseDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, PhaseDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, PhaseDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapTestGroupers(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/test-groupers").WithMetadata(new HoldForApproval("Tests")).WithTags("Admin: Test Groupers").RequireAuthenticatedUser();

        group.MapGet("", async (TestGrouperAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, TestGrouperAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Test grouper not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveTestGrouperRequest req, TestGrouperAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPut("/{id:long}", async (long id, SaveTestGrouperRequest req, TestGrouperAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, TestGrouperAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, TestGrouperAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapReflexRules(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/reflex-rules").WithMetadata(new HoldForApproval("Clinical rules")).WithTags("Admin: Reflex Rules").RequireAuthenticatedUser();

        group.MapGet("", async (ReflexRuleAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ReflexRuleAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Reflex rule not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveReflexRuleRequest req, ReflexRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPut("/{id:long}", async (long id, SaveReflexRuleRequest req, ReflexRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, ReflexRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, ReflexRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapRules(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/rules").WithMetadata(new HoldForApproval("Clinical rules")).WithTags("Admin: Order and Test Rules").RequireAuthenticatedUser();

        group.MapGet("", async (RuleDefinitionAdminService svc, bool? includeInactive, RuleLevel? level, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, level, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        // Vocabulary and help are authoring metadata, so they are mapped before the id route.
        group.MapGet("/vocabulary", (RuleLevel? level) =>
            Results.Ok(RuleDefinitionAdminService.Vocabulary(level ?? RuleLevel.Order)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/help", () => Results.Ok(RuleDefinitionAdminService.Help()))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, RuleDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Rule not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("/validate", async (ValidateRuleRequest req, RuleDefinitionAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ValidateAsync(req, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveRuleDefinitionRequest req, RuleDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPut("/{id:long}", async (long id, SaveRuleDefinitionRequest req, RuleDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminTestsManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, RuleDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, RuleDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapProducts(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/products").WithMetadata(new HoldForApproval("Products")).WithTags("Admin: Products").RequireAuthenticatedUser();

        group.MapGet("/attributes", async (ProductAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAttributesAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("/attributes", async (CreateProductAttributeRequest req, ProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAttributeAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminProductsManage);

        group.MapGet("", async (ProductAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ProductAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Product not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveProductDefinitionRequest req, ProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminProductsManage);

        group.MapPut("/{id:long}", async (long id, SaveProductDefinitionRequest req, ProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminProductsManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, ProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, ProductAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapModificationRules(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/modification-rules").WithMetadata(new HoldForApproval("Products")).WithTags("Admin: Modification Rules").RequireAuthenticatedUser();

        group.MapGet("", async (ModificationRuleAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ModificationRuleAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Modification rule not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveModificationRuleRequest req, ModificationRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminModificationRulesManage);

        group.MapPut("/{id:long}", async (long id, SaveModificationRuleRequest req, ModificationRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminModificationRulesManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, ModificationRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, ModificationRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapExpirationModificationCodes(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/expiration-codes").WithMetadata(new HoldForApproval("Products")).WithTags("Admin: Expiration Codes").RequireAuthenticatedUser();

        group.MapGet("", async (ExpirationModificationCodeAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ExpirationModificationCodeAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Expiration modification code not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveExpirationModificationCodeRequest req, ExpirationModificationCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminModificationRulesManage);

        group.MapPut("/{id:long}", async (long id, SaveExpirationModificationCodeRequest req, ExpirationModificationCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminModificationRulesManage);

        group.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, ExpirationModificationCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, ExpirationModificationCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.DeactivateAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapIsbtProductCodes(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/isbt-product-codes").WithTags("Admin: ISBT Product Codes").RequireAuthenticatedUser();

        group.MapGet("", async (IsbtProductCodeAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        // OCD-004: read-only report of what still relies on placeholder or unknown ISBT codes.
        group.MapGet("/readiness", async (IsbtReadinessService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/extracts", (IsbtProductCodeAdminService svc) =>
            Results.Ok(svc.ListExtracts()))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("/import-licensed", async (LicensedIsbtCatalogImportRequest req, IsbtProductCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ImportLicensedAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/import-extract", async (LicensedIsbtExtractImportRequest req, IsbtProductCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ImportExtractFilesAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/import-extract-upload", async (HttpRequest http, IsbtProductCodeAdminService svc, CancellationToken ct) =>
        {
            if (!http.HasFormContentType)
                return Results.BadRequest(new { error = "Expected multipart form data." });

            var form = await http.ReadFormAsync(ct);
            var version = form["standardVersion"].ToString();
            var ack = bool.TryParse(form["licenseAcknowledgment"], out var acknowledged) && acknowledged;
            var reason = form["reason"].ToString();
            var files = new List<IccbbaExtractUploadFile>();
            foreach (var file in form.Files)
            {
                using var reader = new StreamReader(file.OpenReadStream());
                files.Add(new IccbbaExtractUploadFile(
                    file.FileName,
                    await reader.ReadToEndAsync(ct)));
            }

            return EndpointResults.FromEvaluation(
                await svc.ImportUploadedExtractsAsync(version, ack, string.IsNullOrWhiteSpace(reason) ? null : reason, files, ct),
                d => d);
        })
            .RequirePermission(PermissionCodes.AdminConfigEdit)
            .DisableAntiforgery();
    }

    private static void MapProviders(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/providers").WithTags("Admin: Providers").RequireAuthenticatedUser();

        group.MapGet("", async (OrderingProviderAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, OrderingProviderAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Provider not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveOrderingProviderRequest req, OrderingProviderAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/outside", async (AddOutsideProviderRequest req, OrderingProviderAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.AddOutsideAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.ProviderOutsideAdd);

        group.MapPut("/{id:long}", async (long id, SaveOrderingProviderRequest req, OrderingProviderAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, OrderingProviderAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, OrderingProviderAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapExceptions(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/exceptions").WithMetadata(new HoldForApproval("Clinical rules")).WithTags("Admin: Exceptions").RequireAuthenticatedUser();

        group.MapGet("", async (ExceptionDefinitionAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/by-code/{ruleCode}", async (string ruleCode, ExceptionDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetByRuleCodeAsync(ruleCode, ct);
            return dto is null ? Results.NotFound(new { error = "Exception definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ExceptionDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Exception definition not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveExceptionDefinitionRequest req, ExceptionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveExceptionDefinitionRequest req, ExceptionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ExceptionDefinitionActiveRequest? req, ExceptionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct, req?.Reason), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ExceptionDefinitionActiveRequest? req, ExceptionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct, req?.Reason), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapOrderCancellationReasons(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/order-cancellation-reasons")
            .WithTags("Admin: Order Cancellation Reasons")
            .RequireAuthenticatedUser();

        group.MapGet("", async (OrderCancellationReasonAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, OrderCancellationReasonAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Cancellation reason not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveOrderCancellationReasonRequest req, OrderCancellationReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveOrderCancellationReasonRequest req, OrderCancellationReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, OrderCancellationReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, OrderCancellationReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapUnitDiscardReasons(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/discard-reasons")
            .WithTags("Admin: Discard Reasons")
            .RequireAuthenticatedUser();

        group.MapGet("", async (UnitDiscardReasonAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, UnitDiscardReasonAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Discard reason not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveUnitDiscardReasonRequest req, UnitDiscardReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveUnitDiscardReasonRequest req, UnitDiscardReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, UnitDiscardReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, UnitDiscardReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapReactionCatalog(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/reaction-catalog")
            .WithTags("Admin: Reaction Lists")
            .RequireAuthenticatedUser();

        group.MapGet("", async (ReactionCatalogAdminService svc, ReactionCatalogKind? kind, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(kind, includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveReactionCatalogEntryRequest req, ReactionCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveReactionCatalogEntryRequest req, ReactionCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ReactionCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ReactionCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapSpecimenRejectionReasons(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/specimen-rejection-reasons")
            .WithTags("Admin: Specimen Rejection Reasons")
            .RequireAuthenticatedUser();

        group.MapGet("", async (SpecimenRejectionReasonAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, SpecimenRejectionReasonAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Rejection reason not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveSpecimenRejectionReasonRequest req, SpecimenRejectionReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveSpecimenRejectionReasonRequest req, SpecimenRejectionReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, SpecimenRejectionReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, SpecimenRejectionReasonAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapCodedComments(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/coded-comments").WithTags("Admin: Coded Comments").RequireAuthenticatedUser();

        group.MapGet("", async (CodedCommentAdminService svc, bool? includeInactive, CommentPage? page, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, page, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, CodedCommentAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Coded comment not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveCodedCommentDefinitionRequest req, CodedCommentAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveCodedCommentDefinitionRequest req, CodedCommentAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, CodedCommentAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, CodedCommentAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapCompatibilityRules(WebApplication app)
    {
        var versions = app.MapGroup("/api/admin/compatibility-rule-versions").WithMetadata(new HoldForApproval("Clinical rules"))
            .WithTags("Admin: Compatibility Rules")
            .RequireAuthenticatedUser();

        versions.MapGet("", async (CompatibilityRuleAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListVersionsAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        versions.MapGet("/catalog", (CompatibilityRuleAdminService svc) => Results.Ok(svc.ListCatalog()))
            .RequirePermission(PermissionCodes.AdminConfigView);

        versions.MapGet("/{id:long}", async (long id, CompatibilityRuleAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetVersionAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Compatibility table version not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        versions.MapGet("/{id:long}/rules", async (long id, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListRulesAsync(id, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        versions.MapPost("", async (SaveCompatibilityRuleVersionRequest req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateVersionAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        versions.MapPut("/{id:long}", async (long id, SaveCompatibilityRuleVersionRequest req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateVersionAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        versions.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ActivateVersionAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        versions.MapPost("/{id:long}/retire", async (long id, ReasonOnlyRequest? req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.RetireVersionAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        versions.MapPost("/{id:long}/rules", async (long id, SaveCompatibilityRuleRequest req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateRuleAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        var rules = app.MapGroup("/api/admin/compatibility-rules").WithMetadata(new HoldForApproval("Clinical rules"))
            .WithTags("Admin: Compatibility Rules")
            .RequireAuthenticatedUser();

        rules.MapPut("/{id:long}", async (long id, SaveCompatibilityRuleRequest req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateRuleAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        rules.MapPost("/{id:long}/activate", async (long id, ReasonOnlyRequest? req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetRuleActiveAsync(id, true, ct, req?.Reason), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        rules.MapPost("/{id:long}/deactivate", async (long id, ReasonOnlyRequest? req, CompatibilityRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetRuleActiveAsync(id, false, ct, req?.Reason), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapPrinters(WebApplication app)
    {
        var pdf = app.MapGroup("/api/admin/pdf-printers").WithTags("Admin: PDF Printers").RequireAuthenticatedUser();
        pdf.MapGet("/installed", (PrinterCatalogAdminService svc) => Results.Ok(svc.ListInstalledPrinters()))
            .RequirePermission(PermissionCodes.AdminConfigView);
        pdf.MapGet("", async (PrinterCatalogAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListPdfAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);
        pdf.MapPost("", async (SavePdfPrinterRequest req, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreatePdfAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        pdf.MapPut("/{id:long}", async (long id, SavePdfPrinterRequest req, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdatePdfAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        pdf.MapPost("/{id:long}/activate", async (long id, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetPdfActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
        pdf.MapPost("/{id:long}/deactivate", async (long id, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetPdfActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        var zebra = app.MapGroup("/api/admin/zebra-printers").WithTags("Admin: Zebra Printers").RequireAuthenticatedUser();
        zebra.MapGet("", async (PrinterCatalogAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListZebraAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);
        zebra.MapPost("", async (SaveZebraPrinterRequest req, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateZebraAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        zebra.MapPut("/{id:long}", async (long id, SaveZebraPrinterRequest req, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateZebraAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        zebra.MapPost("/{id:long}/activate", async (long id, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetZebraActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
        zebra.MapPost("/{id:long}/deactivate", async (long id, PrinterCatalogAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetZebraActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
        zebra.MapPost("/{id:long}/test", async (long id, PrintDeliveryService delivery, CancellationToken ct) =>
            EndpointResults.From(await delivery.ProbeZebraAsync(id, ct), message => new { message }))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
    }

    private static void MapLabelLayouts(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/label-layouts").WithTags("Admin: Label layouts").RequireAuthenticatedUser();
        group.MapGet("/specimen", async (LabelLayoutAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetAsync(LabelLayoutKind.Specimen, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);
        group.MapPut("/specimen", async (LabelLayoutDocument document, LabelLayoutAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SaveAsync(LabelLayoutKind.Specimen, document, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        group.MapGet("/ptag", async (LabelLayoutAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetAsync(LabelLayoutKind.Ptag, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);
        group.MapPut("/ptag", async (LabelLayoutDocument document, LabelLayoutAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SaveAsync(LabelLayoutKind.Ptag, document, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
    }

    private static void MapSpecimenLabelDesigns(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/specimen-label-designs").WithTags("Admin: Specimen label designs").RequireAuthenticatedUser();
        group.MapGet("", async (SpecimenLabelDesignAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(ct: ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);
        group.MapGet("/{id:long}", async (long id, SpecimenLabelDesignAdminService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } design ? Results.Ok(design) : Results.NotFound(new { error = "Label design not found." }))
            .RequirePermission(PermissionCodes.AdminConfigView);
        group.MapPost("", async (CreateSpecimenLabelDesignRequest req, SpecimenLabelDesignAdminService svc, CancellationToken ct) =>
            EndpointResults.CreatedEvaluation(await svc.CreateAsync(req, ct), d => ($"/api/admin/specimen-label-designs/{d.Id}", (object)d)))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        group.MapPut("/{id:long}", async (long id, SaveSpecimenLabelDesignRequest req, SpecimenLabelDesignAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SaveAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        // A test label of the layout on the designer, saved or not: shown, or sent to a printer (audited).
        group.MapPost("/{id:long}/test-print", async (long id, BloodBankLIS.Printing.Delivery.SpecimenLabelTestPrintRequest req,
                BloodBankLIS.Printing.Delivery.SpecimenLabelTestPrintService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.TestPrintAsync(id, req, ct), r => r))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        group.MapPost("/{id:long}/default", async (long id, SpecimenLabelDesignAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.MakeDefaultAsync(id, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        group.MapPost("/{id:long}/activate", async (long id, SpecimenLabelDesignAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
        group.MapPost("/{id:long}/deactivate", async (long id, SpecimenLabelDesignAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
    }

    private static void MapLocations(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/locations").WithTags("Admin: Ordering Locations").RequireAuthenticatedUser();

        group.MapGet("", async (OrderingLocationAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, OrderingLocationAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Location not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveOrderingLocationRequest req, OrderingLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveOrderingLocationRequest req, OrderingLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, OrderingLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, OrderingLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapBloodSuppliers(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/blood-suppliers").WithTags("Admin: Blood Suppliers").RequireAuthenticatedUser();

        group.MapGet("", async (BloodSupplierAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, BloodSupplierAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Blood supplier not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveBloodSupplierRequest req, BloodSupplierAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveBloodSupplierRequest req, BloodSupplierAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, BloodSupplierAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, BloodSupplierAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapInventoryLocations(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/inventory-locations").WithTags("Admin: Inventory Locations").RequireAuthenticatedUser();

        group.MapGet("", async (InventoryLocationAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, InventoryLocationAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Inventory location not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveInventoryLocationRequest req, InventoryLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveInventoryLocationRequest req, InventoryLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, InventoryLocationActiveRequest? req, InventoryLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, InventoryLocationActiveRequest? req, InventoryLocationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapFacilityPolicies(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/facility-policies").WithMetadata(new HoldForApproval("Facility policies")).WithTags("Admin: Facility Policy").RequireAuthenticatedUser();

        group.MapGet("", async (FacilityPolicyAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPut("/{id:long}", async (long id, SaveFacilityPolicyRequest req, FacilityPolicyAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
    }

    private static void MapCrossmatchSettings(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/crossmatch-settings").WithMetadata(new HoldForApproval("Clinical rules")).WithTags("Admin: Crossmatch Settings").RequireAuthenticatedUser();

        group.MapGet("", async (CrossmatchSettingsAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPut("", async (SaveCrossmatchSettingsRequest req, CrossmatchSettingsAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
    }

    private static void MapReactionWorkupSettings(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/reaction-workup-settings").WithTags("Admin: Reaction Workup").RequireAuthenticatedUser();

        group.MapGet("", async (ReactionWorkupSettingsAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.GetAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPut("", async (SaveReactionWorkupSettingsRequest req, ReactionWorkupSettingsAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);
    }

    private static void MapChargeCodes(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/charge-codes").WithTags("Admin: Charge Codes").RequireAuthenticatedUser();

        group.MapGet("", async (ChargeCodeAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ChargeCodeAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Charge code not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveChargeCodeRequest req, ChargeCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveChargeCodeRequest req, ChargeCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ChargeCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ChargeCodeAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapChargeRules(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/charge-rules").WithTags("Admin: Charge Rules").RequireAuthenticatedUser();

        group.MapGet("", async (ChargeRuleAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ChargeRuleAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Charge rule not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveChargeRuleRequest req, ChargeRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveChargeRuleRequest req, ChargeRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ChargeRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ChargeRuleAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapTestServiceBillings(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/test-service-billings").WithTags("Admin: Test Service Billing").RequireAuthenticatedUser();

        group.MapGet("", async (TestServiceBillingAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, TestServiceBillingAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Test/service billing row not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveTestServiceBillingRequest req, TestServiceBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveTestServiceBillingRequest req, TestServiceBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, TestServiceBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, TestServiceBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapAutoThawProducts(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/auto-thaw-products").WithMetadata(new HoldForApproval("Products")).WithTags("Admin: Auto Thaw Products").RequireAuthenticatedUser();

        group.MapGet("", async (AutoThawProductAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, AutoThawProductAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Auto-thaw product not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveAutoThawProductRequest req, AutoThawProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}/shelf-life", async (long id, SetAutoThawShelfLifeRequest req, AutoThawProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetShelfLifeAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, AutoThawProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, AutoThawProductAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapProductBillings(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/product-billings").WithTags("Admin: Product Billing").RequireAuthenticatedUser();

        group.MapGet("", async (ProductBillingAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ProductBillingAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Product billing row not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveProductBillingRequest req, ProductBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveProductBillingRequest req, ProductBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ProductBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ProductBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapActions(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/actions").WithTags("Admin: Actions").RequireAuthenticatedUser();

        group.MapGet("", async (ActionDefinitionAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ActionDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Action not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveActionDefinitionRequest req, ActionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveActionDefinitionRequest req, ActionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ActionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ActionDefinitionAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapActionBillings(WebApplication app)
    {
        var group = app.MapGroup("/api/admin/action-billings").WithTags("Admin: Action Billing").RequireAuthenticatedUser();

        group.MapGet("", async (ActionBillingAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, ActionBillingAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Action billing row not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveActionBillingRequest req, ActionBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPut("/{id:long}", async (long id, SaveActionBillingRequest req, ActionBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigEdit);

        group.MapPost("/{id:long}/activate", async (long id, ActionBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, true, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);

        group.MapPost("/{id:long}/deactivate", async (long id, ActionBillingAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetActiveAsync(id, false, ct), d => d))
            .RequirePermission(PermissionCodes.AdminConfigActivate);
    }

    private static void MapHl7(WebApplication app)
    {
        var meta = app.MapGroup("/api/admin/hl7").WithTags("Admin: HL7").RequireAuthenticatedUser();

        meta.MapGet("/data-items", (InterfaceType interfaceType, Hl7Direction direction) =>
            Results.Ok(Hl7ConfigAdminService.DataItems(interfaceType, direction)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapGet("/data-items/all", () =>
            Results.Ok(InterfaceTranslationAdminService.AllDataItems()))
            .RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapGet("/vendors", (InterfaceType? interfaceType) =>
            Results.Ok(Hl7ConfigAdminService.Vendors(interfaceType)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapGet("/vendors/{code}/preset", (string code, InterfaceType interfaceType, Hl7Direction direction) =>
        {
            var preset = Hl7ConfigAdminService.VendorPreset(code, interfaceType, direction);
            return preset is null
                ? Results.NotFound(new { error = "Vendor preset not found for this interface type." })
                : Results.Ok(preset);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        var group = app.MapGroup("/api/admin/hl7/endpoints").WithTags("Admin: HL7").RequireAuthenticatedUser();

        group.MapGet("", async (Hl7ConfigAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        group.MapGet("/{id:long}", async (long id, Hl7ConfigAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Endpoint not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        group.MapPost("", async (SaveHl7EndpointRequest req, Hl7ConfigAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminHl7Manage);

        group.MapPut("/{id:long}", async (long id, SaveHl7EndpointRequest req, Hl7ConfigAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminHl7Manage);

        group.MapPost("/{id:long}/enable", async (long id, ReasonOnlyRequest? req, Hl7ConfigAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetEnabledAsync(id, true, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminHl7Manage);

        group.MapPost("/{id:long}/disable", async (long id, ReasonOnlyRequest? req, Hl7ConfigAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetEnabledAsync(id, false, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminHl7Manage);

        var translations = app.MapGroup("/api/admin/hl7/translations").WithTags("Admin: HL7").RequireAuthenticatedUser();

        translations.MapGet("", async (string dataItemKey, long? endpointId, InterfaceTranslationAdminService svc, CancellationToken ct) =>
        {
            var result = await svc.GetAsync(dataItemKey, ct, endpointId);
            return result.Succeeded
                ? Results.Ok(result.Value)
                : Results.BadRequest(new { error = result.Error });
        }).RequirePermission(PermissionCodes.AdminConfigView);

        translations.MapGet("/fields", async (InterfaceTranslationAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListFieldsAsync(ct))).RequirePermission(PermissionCodes.AdminConfigView);

        translations.MapGet("/check", async (string dataItemKey, string? value, bool inbound, long? endpointId, InterfaceTranslationAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.CheckAsync(dataItemKey, value, inbound, endpointId, ct))).RequirePermission(PermissionCodes.AdminConfigView);

        translations.MapGet("/unmapped", async (bool? openOnly, InterfaceUnmappedValueService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(openOnly ?? true, ct))).RequirePermission(PermissionCodes.AdminConfigView);

        translations.MapPost("/unmapped/{id:long}/dismiss", async (long id, ReasonOnlyRequest? req, InterfaceUnmappedValueService svc, CancellationToken ct) =>
        {
            var result = await svc.DismissAsync(id, req?.Reason, ct);
            return result.Succeeded ? Results.Ok(result.Value) : Results.BadRequest(new { error = result.Error });
        }).RequireAnyPermission(PermissionCodes.AdminHl7Manage, PermissionCodes.AdminInstrumentsManage);

        translations.MapPut("/{dataItemKey}", async (string dataItemKey, SaveInterfaceTranslationsRequest req, InterfaceTranslationAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.ReplaceAsync(dataItemKey, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminHl7Manage);
    }

    private static void MapInstruments(WebApplication app)
    {
        var meta = app.MapGroup("/api/admin/instruments").WithTags("Admin: Instruments").RequireAuthenticatedUser();

        meta.MapGet("/data-items", () => Results.Ok(InstrumentInterfaceAdminService.DataItems()))
            .RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapGet("", async (InstrumentInterfaceAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapGet("/translation-fields", async (InstrumentInterfaceAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.TranslationFieldsAsync(ct)))
            .RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapGet("/{id:long}/translations/check", async (long id, string key, string? value, string? context, InstrumentInterfaceAdminService svc, CancellationToken ct) =>
        {
            var result = await svc.CheckAsync(id, key, value, context, ct);
            return result.Succeeded ? Results.Ok(result.Value) : Results.BadRequest(new { error = result.Error });
        }).RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapGet("/{id:long}", async (long id, InstrumentInterfaceAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Instrument interface not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminConfigView);

        meta.MapPost("", async (SaveInstrumentInterfaceRequest req, InstrumentInterfaceAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.CreateAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminInstrumentsManage);

        meta.MapPut("/{id:long}", async (long id, SaveInstrumentInterfaceRequest req, InstrumentInterfaceAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.UpdateAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminInstrumentsManage);

        meta.MapPost("/{id:long}/enable", async (long id, ReasonOnlyRequest? req, InstrumentInterfaceAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetEnabledAsync(id, true, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminInstrumentsManage);

        meta.MapPost("/{id:long}/disable", async (long id, ReasonOnlyRequest? req, InstrumentInterfaceAdminService svc, CancellationToken ct) =>
            EndpointResults.FromEvaluation(await svc.SetEnabledAsync(id, false, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminInstrumentsManage);
    }

    private static void MapUsersAndRoles(WebApplication app)
    {
        var users = app.MapGroup("/api/admin/users").WithTags("Admin: Users").RequireAuthenticatedUser();

        users.MapGet("", async (UserAdminService svc, bool? includeInactive, CancellationToken ct) =>
            Results.Ok(await svc.ListUsersAsync(includeInactive ?? true, ct)))
            .RequirePermission(PermissionCodes.AdminUsersManage);

        users.MapGet("/{id:long}", async (long id, UserAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetUserAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "User not found." }) : Results.Ok(dto);
        }).RequirePermission(PermissionCodes.AdminUsersManage);

        users.MapPost("", async (SaveUserRequest req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.CreateUserAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminUsersManage);

        users.MapPut("/{id:long}", async (long id, SaveUserRequest req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.UpdateUserAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminUsersManage);

        users.MapPost("/{id:long}/roles", async (long id, AssignRolesRequest req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.AssignRolesAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminUsersManage);

        users.MapPost("/{id:long}/active", async (long id, SetActiveRequest req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.SetActiveAsync(id, req.Active, req.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminUsersManage);

        users.MapPost("/{id:long}/lock", async (long id, SetActiveRequest req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.SetLockedAsync(id, req.Active, req.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminUsersManage);

        users.MapPost("/{id:long}/reset-password", async (long id, ReasonOnlyRequest? req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.SetTemporaryPasswordAsync(id, req?.Reason, ct), d => d))
            .RequirePermission(PermissionCodes.AdminUsersManage);

        var roles = app.MapGroup("/api/admin/roles").WithTags("Admin: Roles").RequireAuthenticatedUser();

        // Reading roles is also needed by user managers (to assign roles) and role managers (to edit them).
        roles.MapGet("", async (UserAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListRolesAsync(ct)))
            .RequireAnyPermission(PermissionCodes.AdminConfigView, PermissionCodes.AdminUsersManage, PermissionCodes.AdminRolesManage);

        roles.MapGet("/{id:long}", async (long id, UserAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetRoleAsync(id, ct);
            return dto is null ? Results.NotFound(new { error = "Role not found." }) : Results.Ok(dto);
        }).RequireAnyPermission(PermissionCodes.AdminConfigView, PermissionCodes.AdminRolesManage);

        roles.MapPost("", async (SaveRoleRequest req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.CreateRoleAsync(req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminRolesManage);

        roles.MapPut("/{id:long}", async (long id, SaveRoleRequest req, UserAdminService svc, CancellationToken ct) =>
            EndpointResults.From(await svc.UpdateRoleAsync(id, req, ct), d => d))
            .RequirePermission(PermissionCodes.AdminRolesManage);

        app.MapGet("/api/admin/permissions", async (UserAdminService svc, CancellationToken ct) =>
            Results.Ok(await svc.ListPermissionCodesAsync(ct)))
            .RequireAuthenticatedUser()
            .RequireAnyPermission(PermissionCodes.AdminConfigView, PermissionCodes.AdminRolesManage)
            .WithTags("Admin: Roles");
    }

    private static void MapHistory(WebApplication app)
    {
        app.MapGet("/api/admin/history", async (
            IConfigurationHistoryReader reader, string? entityType, long? entityId, int? max, CancellationToken ct) =>
        {
            var limit = Math.Clamp(max ?? 100, 1, 500);
            var rows = entityType is not null && entityId is not null
                ? await reader.GetForEntityAsync(entityType, entityId.Value, limit, ct)
                : await reader.RecentAsync(entityType, limit, ct);
            return Results.Ok(rows);
        })
        .RequireAuthenticatedUser()
        .RequirePermission(PermissionCodes.AdminAuditReview)
        .WithTags("Admin: History");
    }
}
