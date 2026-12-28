using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Admin;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Reference;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>
/// Read-only reference/config data used to populate UI pickers (product catalog,
/// inventory locations). Requires an authenticated user but no specific permission.
/// </summary>
public static class ReferenceEndpoints
{
    /// <summary>Yes/no facility policies that bench pages may read to show the right prompts, each with its catalog default.</summary>
    private static readonly HashSet<string> ReadablePolicyKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        FacilityPolicyKeys.RequireSecondAboForCellularIssue,
        // Pass 330: a chart's Document transfusion link opens ward receipt first when receipt is required.
        FacilityPolicyKeys.RequireWardReceipt,
        // Pass 335: the home page says tubes due for discard are not tracked while retention is not set (OCD-070).
        FacilityPolicyKeys.SpecimenRetentionDays,
        // The chart offers Extend on an expired tube only while the medical director may extend expiration.
        FacilityPolicyKeys.SpecimenAllowExpirationExtension,
        // Compatibility offers an expired pre-transfusion specimen for a retrospective crossmatch only while OCD-050 is on.
        FacilityPolicyKeys.RetrospectiveCrossmatchOnExpiredSpecimen,
        FacilityPolicyKeys.SpecimenAutoDiscard,
        // The deviation form checks closing against the facility's FDA reportability setting (OCD-090).
        FacilityPolicyKeys.DeviationFdaReportabilityToClose,
        // Record crossmatch does not offer Electronic while the facility has it off (end-user testing pass 174).
        FacilityPolicyKeys.AllowElectronicCrossmatch,
        // Modify products marks the reason optional when the facility does not require one (loop 2 tick 54).
        FacilityPolicyKeys.RequireModificationReason,
        FacilityPolicyKeys.PrefillPatientIdentifiers,
        FacilityPolicyKeys.RequireSpecimenReceiptByScan,
        FacilityPolicyKeys.InspectionDefaultAcceptable,
        // The transfusion form marks consent confirmation required (end-user testing pass 115).
        FacilityPolicyKeys.RequireTransfusionConsent,
        FacilityPolicyKeys.BlockAboSelfVerify,
        // The test worklist shows the reagent QC result block before anything is keyed.
        FacilityPolicyKeys.BlockResultsWhenReagentQcOpen,
        // The chart's accession form marks the collector required to accept (OCD-064).
        FacilityPolicyKeys.RequireSpecimenCollector,
        // Antibody identification says before Accept that the interpreting technologist cannot review their own workup.
        FacilityPolicyKeys.AntibodyIdRequireSupervisorReview,
        FacilityPolicyKeys.AntibodyIdBlockSelfReview,
        // Discard expired says before the first scan whether a second verifier is required (end-user testing pass 54).
        FacilityPolicyKeys.RequireDiscardVerifier
    };

    public static void MapReferenceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/reference").WithTags("Reference").RequireAuthenticatedUser();

        group.MapGet("/actions", async (ActionDefinitionAdminService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(includeInactive: false, ct)));

        group.MapGet("/receive-policy", async (FacilityPolicyService policy, CancellationToken ct) =>
            Results.Ok(new ReceivePolicyDto(
                await policy.GetRequireReceiveVerifierAsync(ct),
                await policy.GetRequireReceiveTemperatureAsync(ct),
                await policy.GetRequireReceiveVisualInspectionAsync(ct))
            {
                TemperatureMinC = (await policy.GetReceiveTemperatureRangeAsync(ct)).Min,
                TemperatureMaxC = (await policy.GetReceiveTemperatureRangeAsync(ct)).Max
            }));

        // The blood bank's name and phone for documents a patient carries elsewhere (pass 80).
        group.MapGet("/facility", (IConfiguration configuration) =>
        {
            static string? Value(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
            return Results.Ok(new FacilityIdentityDto(Value(configuration["Facility:Name"]), Value(configuration["Facility:Phone"])));
        });

        // Bench pages need an exception's minimum override level to tell the user up front whether
        // they may override; the admin endpoint requires configuration access they do not have.
        group.MapGet("/exceptions/{ruleCode}", async (string ruleCode, ExceptionDefinitionAdminService svc, CancellationToken ct) =>
        {
            var dto = await svc.GetByRuleCodeAsync(ruleCode, ct);
            return dto is null ? Results.NotFound(new { error = "Exception definition not found." }) : Results.Ok(dto);
        });

        group.MapGet("/policies/{key}", async (string key, FacilityPolicyService policy, CancellationToken ct) =>
        {
            if (!ReadablePolicyKeys.Contains(key))
            {
                return Results.NotFound(new { error = "Unknown or restricted facility policy." });
            }

            // An unset policy reads as its catalog default, so a default-off policy is never reported on.
            if (FacilityPolicyCatalog.Find(key) is { Kind: FacilityPolicyValueKind.Integer })
            {
                var value = await policy.GetIntAsync(key, FacilityPolicyCatalog.IntDefault(key), ct);
                return Results.Ok(new FacilityPolicyValueDto(key, value != 0) { Value = value });
            }

            return Results.Ok(new FacilityPolicyValueDto(key, await policy.GetBoolAsync(key, FacilityPolicyCatalog.BoolDefault(key), ct)));
        });

        group.MapGet("/product-types", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var types = await context.ProductTypes.AsNoTracking()
                .OrderBy(t => t.ProductCode)
                .ToListAsync(ct);
            return Results.Ok(types.Select(ProductTypeDto.From));
        });

        group.MapGet("/locations", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var locations = await context.InventoryLocations.AsNoTracking()
                .OrderBy(l => l.Code)
                .ToListAsync(ct);
            return Results.Ok(locations.Select(InventoryLocationDto.From));
        });

        group.MapGet("/blood-suppliers", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var suppliers = await context.BloodSuppliers.AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Code)
                .ToListAsync(ct);
            return Results.Ok(suppliers.Select(BloodSupplierRefDto.From));
        });

        group.MapGet("/ordering-locations", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var locations = await context.OrderingLocations.AsNoTracking()
                .Where(l => l.IsActive)
                .OrderBy(l => l.Code)
                .ToListAsync(ct);
            return Results.Ok(locations.Select(OrderingLocationRefDto.From));
        });

        // Outside providers (OCD-055) are listed only when asked for, by the override authorizer field; they are not ordering providers.
        group.MapGet("/ordering-providers", async (BloodBankDbContext context, bool? includeOutside, CancellationToken ct) =>
        {
            var providers = await context.OrderingProviders.AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync(ct);
            return Results.Ok(providers
                .Where(p => includeOutside == true || !OutsideProviderRule.IsOutside(p.SourceSystem))
                .Select(OrderingProviderRefDto.From));
        });

        group.MapGet("/users", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var users = await context.Users.AsNoTracking()
                .Where(u => u.IsActive && !u.IsLocked && !u.IsServiceAccount)
                .OrderBy(u => u.DisplayName)
                .ThenBy(u => u.UserName)
                .Select(u => new DirectoryUserDto(u.UserName, u.DisplayName))
                .ToListAsync(ct);
            return Results.Ok(users);
        });

        group.MapGet("/special-requirements", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var items = await context.SpecialRequirementDefinitions.AsNoTracking()
                .Where(d => d.IsActive && !d.IsDraft)
                .OrderBy(d => d.Level)
                .ThenBy(d => d.SortOrder)
                .ThenBy(d => d.Code)
                .ToListAsync(ct);
            return Results.Ok(items.Select(SpecialRequirementDefinitionDtoMapping.From));
        });

        group.MapGet("/blood-attributes", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var attrs = await context.BloodAttributeDefinitions.AsNoTracking()
                .Where(d => d.IsActive && !d.IsDraft)
                .OrderBy(d => d.SortOrder)
                .ThenBy(d => d.Code)
                .ToListAsync(ct);
            return Results.Ok(attrs.Select(d => new BloodAttributeListItemDto(
                d.Id, d.Code, d.Name, d.AntibodyName, d.IsClinicallySignificant, d.SortOrder)));
        });

        group.MapGet("/order-cancellation-reasons", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var items = await context.OrderCancellationReasons.AsNoTracking()
                .Where(r => r.IsActive)
                .OrderBy(r => r.SortOrder)
                .ThenBy(r => r.Code)
                .ToListAsync(ct);
            return Results.Ok(items.Select(r => new OrderCancellationReasonRefDto(r.Code, r.Text, r.SortOrder, r.RequiresComment)));
        });

        // OCD-057: the active reaction and treatment lists the provider chooses from when concluding an investigation.
        group.MapGet("/reaction-catalog", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var items = await context.ReactionCatalogEntries.AsNoTracking()
                .Where(e => e.IsActive)
                .OrderBy(e => e.Kind).ThenBy(e => e.SortOrder).ThenBy(e => e.Code)
                .ToListAsync(ct);
            return Results.Ok(items.Select(ReactionCatalogEntryDto.From));
        });

        group.MapGet("/specimen-rejection-reasons", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var items = await context.SpecimenRejectionReasons.AsNoTracking()
                .Where(r => r.IsActive)
                .OrderBy(r => r.SortOrder)
                .ThenBy(r => r.Code)
                .ToListAsync(ct);
            return Results.Ok(items.Select(r => new SpecimenRejectionReasonRefDto(r.Code, r.Text, r.RequiresComment, r.SortOrder)));
        });

        group.MapGet("/discard-reasons", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var items = await context.UnitDiscardReasons.AsNoTracking()
                .Where(r => r.IsActive)
                .OrderBy(r => r.SortOrder)
                .ThenBy(r => r.Code)
                .ToListAsync(ct);
            return Results.Ok(items.Select(r => new UnitDiscardReasonRefDto(r.Code, r.Text, r.RequiresComment, r.SortOrder)));
        });

        group.MapGet("/coded-comments", async (BloodBankDbContext context, CommentPage? page, CancellationToken ct) =>
        {
            var query = context.CodedCommentDefinitions.AsNoTracking().Where(c => c.IsActive);
            if (page is not null)
            {
                query = query.Where(c => c.Page == page);
            }

            var items = await query
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Code)
                .ToListAsync(ct);
            return Results.Ok(items.Select(c => new CodedCommentRefDto(c.Code, c.CommentText, c.Page, c.SortOrder)));
        });

        group.MapGet("/specimen-types", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var types = await context.SpecimenTypeDefinitions.AsNoTracking()
                .Where(t => t.IsActive && !t.IsDraft)
                .OrderBy(t => t.SortOrder)
                .ThenBy(t => t.Code)
                .ToListAsync(ct);
            return Results.Ok(types.Select(t => new SpecimenTypeListItemDto(
                t.Code, t.Description, t.SortOrder, t.ExpirationCode, t.ExpirationMode)));
        });

        group.MapGet("/subtests", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var subtests = await context.SubtestDefinitions.AsNoTracking()
                .Where(s => s.IsActive && !s.IsDraft)
                .OrderBy(s => s.Code)
                .ToListAsync(ct);
            return Results.Ok(subtests.Select(s => new SubtestListItemDto(s.Code, s.Name, s.ResultType)));
        });

        group.MapGet("/phases", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var phases = await context.PhaseDefinitions.AsNoTracking()
                .Where(p => p.IsActive && !p.IsDraft)
                .OrderBy(p => p.SortOrder)
                .ThenBy(p => p.Code)
                .ToListAsync(ct);
            return Results.Ok(phases.Select(p => new PhaseListItemDto(
                p.Code, p.Name, p.SortOrder, p.IncludeInInterpretation, p.IsCheckCell, p.ValidatesPhaseCode)));
        });

        group.MapGet("/test-groupers", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var groupers = await context.TestGroupers.AsNoTracking()
                .Where(g => g.IsActive && !g.IsDraft)
                .OrderBy(g => g.Code)
                .ToListAsync(ct);
            return Results.Ok(groupers.Select(g => new TestGrouperListItemDto(
                g.Code,
                g.Name,
                TestGrouperMembers.Parse(g.MemberTestsJson).Select(m => m.TestCode).ToList())));
        });

        group.MapGet("/test-definitions", async (BloodBankDbContext context, CancellationToken ct) =>
        {
            var tests = await context.TestDefinitions.AsNoTracking()
                .Where(t => t.IsActive && !t.IsDraft)
                .OrderBy(t => t.Code)
                .ToListAsync(ct);
            return Results.Ok(tests.Select(TestDefinitionListItemDto.From));
        });

        group.MapGet("/test-definitions/{code}", async (string code, BloodBankDbContext context, CancellationToken ct) =>
        {
            var normalized = code.Trim().ToUpperInvariant();
            var def = await context.TestDefinitions.AsNoTracking()
                .Where(t => t.IsActive && !t.IsDraft && t.Code == normalized)
                .OrderByDescending(t => t.Version)
                .FirstOrDefaultAsync(ct);
            if (def is null)
            {
                return Results.NotFound();
            }

            var catalog = await LoadSubtestCatalogAsync(context, ct);
            var phases = await LoadPhaseCatalogAsync(context, ct);
            var resolved = PanelSubtestAssignments.ResolveForEntry(
                def.PanelSubtestsJson,
                catalog,
                useAboRhDefaultsWhenEmpty: def.ResultValueType == ResultValueType.AboRh,
                phases);

            var interpretationOptions = InterpretationLogicDefinitions.Parse(def.InterpretationLogicJson)
                .Select(r => new InterpretationOptionDto(r.InterpretationKey, r.Label, r.SubtestExpectations, r.MatchMode))
                .ToList();

            var bloodAttrScope = BloodAttributeScope.Parse(def.BloodAttributeScopeJson);
            var bloodAttrCatalog = await context.BloodAttributeDefinitions.AsNoTracking()
                .Where(d => d.IsActive && !d.IsDraft)
                .ToDictionaryAsync(d => d.Code, ct);
            var scopedBloodAttrs = bloodAttrScope
                .Where(s => bloodAttrCatalog.ContainsKey(s.Code))
                .Select(s =>
                {
                    var d = bloodAttrCatalog[s.Code];
                    return new BloodAttributeListItemDto(d.Id, d.Code, d.Name, d.AntibodyName, d.IsClinicallySignificant, d.SortOrder);
                })
                .ToList();

            return Results.Ok(new TestDefinitionForEntryDto(
                def.Code,
                def.Name,
                def.ResultValueType,
                def.AllowedResultValues,
                resolved.Select(s => new ResolvedPanelSubtestDto(
                    s.SubtestCode,
                    s.Label,
                    s.ResultType,
                    s.Choices.Select(c => new SubtestChoiceDto(c.Code, c.Label, c.Polarity)).ToList(),
                    s.Required,
                    s.SortOrder,
                    (s.Phases ?? Array.Empty<ResolvedPanelPhase>())
                        .Select(p => new ResolvedPanelPhaseDto(
                            p.PhaseCode, p.Label, p.Required, p.IncludeInInterpretation,
                            p.IsCheckCell, p.ValidatesPhaseCode, p.SortOrder))
                        .ToList(),
                    CrossmatchReactionRule.CountsInInterpretation(s.SubtestCode, phases))).ToList(),
                interpretationOptions,
                scopedBloodAttrs,
                def.BloodAttributeScopeKind,
                def.ContributesToUnitBloodAttributes,
                def.ContributesToAntibodyHistory,
                def.ResultUnits,
                def.ResultValueType == ResultValueType.Numeric ? NumericLimits.From(def) : null,
                def.ResultValueType == ResultValueType.Titer ? TiterSettings.From(def) : null));
        });
    }

    private static async Task<Dictionary<string, SubtestDefinition>> LoadSubtestCatalogAsync(
        BloodBankDbContext context, CancellationToken ct)
    {
        var items = await context.SubtestDefinitions.AsNoTracking()
            .Where(s => s.IsActive && !s.IsDraft)
            .ToListAsync(ct);
        return items
            .GroupBy(s => s.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.Version).First(), StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<Dictionary<string, PhaseDefinition>> LoadPhaseCatalogAsync(
        BloodBankDbContext context, CancellationToken ct)
    {
        var items = await context.PhaseDefinitions.AsNoTracking()
            .Where(p => p.IsActive && !p.IsDraft)
            .ToListAsync(ct);
        return items
            .GroupBy(p => p.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.Version).First(), StringComparer.OrdinalIgnoreCase);
    }
}
