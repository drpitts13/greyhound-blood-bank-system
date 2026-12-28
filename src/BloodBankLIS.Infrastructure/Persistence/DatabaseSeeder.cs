using System.Linq.Expressions;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Entities.Identity;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.Rules.Config;
using BloodBankLIS.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Infrastructure.Persistence;

/// <summary>
/// Seeds reference and demo data for development, demos, and workflow validation
/// (see docs/validation-plan.md section 3). Idempotent: skips full tables, and ensures
/// required reference codes exist after a partial SQLite-to-SQL Server migration.
/// </summary>
public static partial class DatabaseSeeder
{
    /// <summary>Development, training, and tests: starting settings plus demonstration accounts, patients, and units.</summary>
    public static Task SeedAsync(BloodBankDbContext context, bool seedDevAdmin = false, CancellationToken cancellationToken = default) =>
        SeedAsync(context, demo: true, seedDevAdmin, cancellationToken);

    /// <summary>
    /// A new live system: permissions, roles, policies, and example tests, products, and rules for the medical director to
    /// review. No accounts, patients, units, places, providers, suppliers, instruments, or reagent lots.
    /// </summary>
    public static Task SeedNewSystemAsync(BloodBankDbContext context, CancellationToken cancellationToken = default) =>
        SeedAsync(context, demo: false, seedDevAdmin: false, cancellationToken);

    /// <summary>
    /// After an update of a live system: only rows the program itself needs. New tests, products, or rules are never added
    /// here, since a facility decides about those.
    /// </summary>
    public static async Task EnsureProgramRowsAsync(BloodBankDbContext context, CancellationToken cancellationToken = default)
    {
        await EnsureIsbtPermissionsAsync(context, cancellationToken);
        await SeedExceptionDefinitionsAsync(context, cancellationToken);
        await EnsureReportDefinitionsAsync(context, cancellationToken);
        await EnsureReportViewsAsync(context, cancellationToken);
    }

    private static async Task SeedAsync(BloodBankDbContext context, bool demo, bool seedDevAdmin, CancellationToken cancellationToken)
    {
        await SeedIdentityAsync(context, demo, cancellationToken);
        await SeedSystemSettingsAsync(context, cancellationToken);
        await EnsureWardReceiptPolicyAsync(context, cancellationToken);
        await EnsureRetrospectiveCrossmatchPolicyAsync(context, cancellationToken);
        await EnsureQuarantineReleaseVerifierPolicyAsync(context, cancellationToken);
        await EnsureReceiveVisualInspectionPolicyAsync(context, cancellationToken);
        await EnsureReceiveVerifierPolicyAsync(context, cancellationToken);
        await EnsureReceiveTemperaturePolicyAsync(context, cancellationToken);
        await EnsureDiscardVerifierPolicyAsync(context, cancellationToken);
        await EnsureDirectedConversionVerifierPolicyAsync(context, cancellationToken);
        await EnsureExpectedArrivalDueHoursPolicyAsync(context, cancellationToken);
        await EnsureNearExpiryWarningHoursPolicyAsync(context, cancellationToken);
        await EnsureInTransitDueHoursPolicyAsync(context, cancellationToken);
        await EnsureReturnToAvailableMinutesPolicyAsync(context, cancellationToken);
        await EnsureBlockAboSelfVerifyPolicyAsync(context, cancellationToken);
        await EnsureAllowElectronicCrossmatchPolicyAsync(context, cancellationToken);
        await EnsureProductChargeOnTransfusePolicyAsync(context, cancellationToken);
        await EnsureRequireSecondAboForCellularIssuePolicyAsync(context, cancellationToken);
        await EnsureUncrossmatchedIssuePoliciesAsync(context, cancellationToken);
        await EnsureAntibodyIdentificationPoliciesAsync(context, cancellationToken);
        await EnsureCatalogPoliciesStoredAsync(context, cancellationToken);
        await EnsureLookbackNotifyDecidedAsync(context, cancellationToken);
        await EnsureIsbtExpirationCenturyAsync(context, cancellationToken);
        await EnsureRoleSecurityLevelsAsync(context, cancellationToken);
        await SeedExceptionDefinitionsAsync(context, cancellationToken);
        await SeedCodedCommentDefinitionsAsync(context, cancellationToken);
        await SeedOrderCancellationReasonsAsync(context, cancellationToken);
        await SeedUnitDiscardReasonsAsync(context, cancellationToken);
        await SeedSpecimenRejectionReasonsAsync(context, cancellationToken);
        await SeedReactionCatalogAsync(context, cancellationToken);
        await SeedProductTypesAsync(context, cancellationToken);
        await EnsureCellularProductCrossmatchFlagsAsync(context, cancellationToken);
        await EnsureModificationProductTypesAsync(context, cancellationToken);
        await EnsureAdditionalProductTypesAsync(context, cancellationToken);
        await EnsureProductRetypeFlagsAsync(context, cancellationToken);
        await EnsureProductTypeIsbtCodesAsync(context, cancellationToken);
        await EnsureProductAboRhPoliciesAsync(context, cancellationToken);
        await SeedProductAttributesAsync(context, cancellationToken);
        await EnsureProductAttributeAssignmentsAsync(context, cancellationToken);
        await SeedSpecialRequirementDefinitionsAsync(context, cancellationToken);
        await SeedBloodAttributeDefinitionsAsync(context, cancellationToken);
        if (demo) await SeedAntibodyIdentificationPanelsAsync(context, cancellationToken);
        await EnsureSpecimenLabelDesignsAsync(context, cancellationToken);
        await SeedSpecimenTypeDefinitionsAsync(context, cancellationToken);
        await SeedSubtestDefinitionsAsync(context, cancellationToken);
        await SeedPhaseDefinitionsAsync(context, cancellationToken);
        await SeedTestDefinitionsAsync(context, cancellationToken);
        await EnsureAboRhRetypeTestAsync(context, cancellationToken);
        await EnsureRhRetypeTestsAsync(context, cancellationToken);
        await EnsureProductRetypeTestAssignmentsAsync(context, cancellationToken);
        await EnsureAgtypeTestAsync(context, cancellationToken);
        await EnsureUnitAntigenTypingTestAsync(context, cancellationToken);
        await EnsureWeakDTestAsync(context, cancellationToken);
        await EnsureExampleTestsAsync(context, cancellationToken);
        await EnsureStarterInterfaceTranslationsAsync(context, cancellationToken);
        await EnsureNeonatalTypeAndScreenTestAsync(context, cancellationToken);
        await EnsureCrossmatchTestsAsync(context, cancellationToken);
        await EnsureCrossmatchSettingsAsync(context, cancellationToken);
        await EnsureAbscPanelAsync(context, cancellationToken);
        await MigrateExistingTestPanelConfigAsync(context, cancellationToken);
        await RepairAboRhForwardTypeLogicAsync(context, cancellationToken);
        await SeedTestGroupersAsync(context, cancellationToken);
        await EnsureReactionWorkupGroupersAsync(context, cancellationToken);
        await EnsureReactionWorkupSettingsAsync(context, cancellationToken);
        await SeedReflexRulesAsync(context, cancellationToken);
        await SeedRuleDefinitionsAsync(context, cancellationToken);
        if (demo) await SeedLocationsAsync(context, cancellationToken);
        if (demo) await SeedOrderingLocationsAsync(context, cancellationToken);
        if (demo) await SeedOrderingProvidersAsync(context, cancellationToken);
        await SeedCriticalResultsAsync(context, cancellationToken);
        await SeedOrderSetsAsync(context, cancellationToken);
        if (demo) await SeedBloodSuppliersAsync(context, cancellationToken);
        await SeedChargeMasterAsync(context, cancellationToken);
        await SeedBillingCatalogsAsync(context, cancellationToken);
        await SeedActionCatalogAsync(context, cancellationToken);
        await EnsureTransfusionBillingAsync(context, cancellationToken);
        await DeactivateChargeRulesOverlappingCatalogsAsync(context, cancellationToken);
        await SeedExpirationModificationCodesAsync(context, cancellationToken);
        await SeedModificationRulesAsync(context, cancellationToken);
        if (demo) await SeedDemoClinicalDataAsync(context, cancellationToken);
        await EnsureIsbtPermissionsAsync(context, cancellationToken);
        await EnsureEmergencyReleasePermissionGrantAsync(context, cancellationToken);
        await EnsureOverrideApproveSupervisorGrantAsync(context, cancellationToken);
        await SeedIsbt128LookupsAsync(context, cancellationToken);
        await EnsureCompatibilityRuleCatalogAsync(context, cancellationToken);
        if (demo) await SeedInstrumentInterfacesAsync(context, cancellationToken);
        if (demo) await SeedExtendedDemoScenariosAsync(context, cancellationToken);
        if (demo) await EnsureDemoCrossmatchOrdersAsync(context, cancellationToken);
        await EnsureReportDefinitionsAsync(context, cancellationToken);
        await EnsureReportViewsAsync(context, cancellationToken);

        if (seedDevAdmin)
        {
            await SeedDevAdminAsync(context, cancellationToken);
        }
    }

    /// <summary>
    /// Ensures newly introduced permission codes exist on upgraded databases.
    /// </summary>
    private static async Task EnsureIsbtPermissionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var existing = await context.Permissions.Select(p => p.Code).ToListAsync(ct);
        var missing = PermissionCodes.All.Except(existing, StringComparer.Ordinal).ToList();
        if (missing.Count == 0)
            return;

        context.Permissions.AddRange(missing.Select(code => new Permission { Code = code }));
        await context.SaveChangesAsync(ct);

        // Grant new ISBT/inventory permissions to Administrator (and Dev Admin if present).
        var adminRoles = await context.Roles
            .Where(r => r.Name == "Administrator" || r.Name == "Dev Admin" || r.Name == "Supervisor")
            .ToListAsync(ct);
        var perms = await context.Permissions.Where(p => missing.Contains(p.Code)).ToListAsync(ct);
        foreach (var role in adminRoles)
        {
            foreach (var perm in perms)
            {
                if (role.Name == "Supervisor" && perm.Code == PermissionCodes.ReportDesign)
                    continue;

                if (!await context.RolePermissions.AnyAsync(rp => rp.RoleId == role.Id && rp.PermissionId == perm.Id, ct))
                {
                    context.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
                }
            }
        }

        await context.SaveChangesAsync(ct);

        // Technologist is not in the admin grant list above; give them bench permissions
        // (specimen.edit, shift.handoff) when they are introduced on an upgraded database.
        foreach (var benchCode in new[] { PermissionCodes.SpecimenEdit, PermissionCodes.ShiftHandoff, PermissionCodes.ProviderOutsideAdd })
        {
            if (!missing.Contains(benchCode))
            {
                continue;
            }

            var techRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Technologist", ct);
            var benchPerm = await context.Permissions.FirstOrDefaultAsync(p => p.Code == benchCode, ct);
            if (techRole is not null && benchPerm is not null
                && !await context.RolePermissions.AnyAsync(rp => rp.RoleId == techRole.Id && rp.PermissionId == benchPerm.Id, ct))
            {
                context.RolePermissions.Add(new RolePermission { RoleId = techRole.Id, PermissionId = benchPerm.Id });
                await context.SaveChangesAsync(ct);
            }
        }
    }

    /// <summary>
    /// <c>issue.emergency-release</c> already existed in the catalog but was not
    /// granted to Supervisor on upgraded databases.
    /// </summary>
    private static async Task EnsureEmergencyReleasePermissionGrantAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var perm = await context.Permissions.FirstOrDefaultAsync(p => p.Code == PermissionCodes.IssueEmergencyRelease, ct);
        if (perm is null)
        {
            return;
        }

        var roles = await context.Roles
            .Where(r => r.Name == "Administrator" || r.Name == "Dev Admin" || r.Name == "Supervisor")
            .ToListAsync(ct);
        foreach (var role in roles)
        {
            if (!await context.RolePermissions.AnyAsync(rp => rp.RoleId == role.Id && rp.PermissionId == perm.Id, ct))
            {
                context.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
            }
        }

        await context.SaveChangesAsync(ct);
    }

    /// <summary>Marks that the one-time Supervisor grant of <c>override.approve</c> has run.</summary>
    internal const string OverrideApproveSupervisorGrantKey = "Seed.OverrideApproveSupervisorGrant";

    /// <summary>
    /// Product owner decision (2026-11-02): Supervisors review overrides (<c>override.approve</c>). Granted once on
    /// existing databases; the marker keeps a later administrator removal from being undone at the next start.
    /// </summary>
    private static async Task EnsureOverrideApproveSupervisorGrantAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == OverrideApproveSupervisorGrantKey, ct))
        {
            return;
        }

        var perm = await context.Permissions.FirstOrDefaultAsync(p => p.Code == PermissionCodes.OverrideApprove, ct);
        var supervisor = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Supervisor", ct);
        if (perm is null || supervisor is null)
        {
            return;
        }

        if (!await context.RolePermissions.AnyAsync(rp => rp.RoleId == supervisor.Id && rp.PermissionId == perm.Id, ct))
        {
            context.RolePermissions.Add(new RolePermission { RoleId = supervisor.Id, PermissionId = perm.Id });
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = OverrideApproveSupervisorGrantKey,
            Value = "done",
            Category = "System",
            Description = "One-time grant of override.approve to Supervisor has run. Removing the permission from the role afterwards is kept."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedSystemSettingsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(ct))
        {
            return;
        }

        context.SystemSettings.AddRange(
            new SystemSetting
            {
                Key = FacilityPolicyKeys.SpecimenAlloimmunizationHours,
                Value = "72",
                Category = "Specimen",
                Description = "AABB-style 3-day window when transfused or pregnant in the lookback period."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.SpecimenStandardHours,
                Value = "168",
                Category = "Specimen",
                Description = "Standard specimen validity (hours) when alloimmunization risk is not present."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.SpecimenLookbackDays,
                Value = "90",
                Category = "Specimen",
                Description = "Lookback days for recent transfusion or pregnancy."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireSecondVerifier,
                Value = "true",
                Category = "Transfusion",
                Description = "Require a distinct second verifier or validated electronic identification."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireWardReceipt,
                Value = "true",
                Category = "Transfusion",
                Description = "Require the receiving location to acknowledge the unit before transfusion documentation."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RetrospectiveCrossmatchDueHours,
                Value = "24",
                Category = "Issue",
                Description = "Hours after an uncrossmatched emergency or MTP issue when retrospective XM is due."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.InTransitDueHours,
                Value = "4",
                Category = "Issue",
                Description = "Hours after issue when ward receipt of a cooler / in-transit unit is due."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireQuarantineReleaseVerifier,
                Value = "true",
                Category = "Inventory",
                Description = "Require a distinct directory user to release a unit from quality quarantine."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireReceiveVisualInspection,
                Value = "true",
                Category = "Inventory",
                Description = "Require an acceptable visual inspection before a unit can be received."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireReceiveVerifier,
                Value = "false",
                Category = "Inventory",
                Description = "When true, receiving a unit requires a distinct directory user as second verifier."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireReceiveTemperature,
                Value = "true",
                Category = "Inventory",
                Description = "Require a shipping-container temperature in the 1–10 °C range before receiving a unit."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireDiscardVerifier,
                Value = "true",
                Category = "Inventory",
                Description = "Require a distinct directory user as second verifier when discarding a unit."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireDirectedConversionVerifier,
                Value = "true",
                Category = "Inventory",
                Description = "Require a distinct directory user to convert a directed unit to allogeneic inventory."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.ExpectedArrivalDueHours,
                Value = "24",
                Category = "Inventory",
                Description = "Hours after packing-list expect when inbound arrival is due."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.NearExpiryWarningHours,
                Value = "24",
                Category = "Inventory",
                Description = "Hours before unit expiration when the near-expiry worklist includes the unit."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.BlockSelfVerify,
                Value = "false",
                Category = "Result",
                Description = "When true, the entering user cannot verify the same result."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.BlockAboSelfVerify,
                Value = "true",
                Category = "Result",
                Description = "When true, the user who entered a patient ABO/Rh cannot verify it."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RetentionYears,
                Value = "10",
                Category = "Records",
                Description = "Minimum product record retention (21 CFR 606.160(d)). No automated purge."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.SignatureValidityMinutes,
                Value = "15",
                Category = "Signatures",
                Description = "Electronic signature reuse window before consumption."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.AllowElectronicCrossmatch,
                Value = "false",
                Category = "Issue",
                Description = "Permit computer XM and electronic issue after AABB 5.16 preconditions. Off until enabled in Facility Policy (OCD-006)."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.RequireSecondAboForCellularIssue,
                Value = "true",
                Category = "Issue",
                Description = "Require two concordant ABO/Rh determinations before non-emergency RBC or whole-blood issue."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.UncrossmatchedCellularMustBeGroupO,
                Value = "true",
                Category = "Issue",
                Description = "Uncrossmatched emergency or MTP red cells and whole blood should be group O."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.UncrossmatchedONegForChildbearing,
                Value = "true",
                Category = "Issue",
                Description = "Uncrossmatched red cells for childbearing-potential recipients should be RhD-negative."
            },
            new SystemSetting
            {
                Key = FacilityPolicyKeys.ChildbearingAgeYears,
                Value = "50",
                Category = "Issue",
                Description = "Inclusive upper age treated as childbearing potential when applying uncrossmatched RhD policy."
            });
        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Stores every Facility Policies setting that an existing database does not have yet, at its catalog default, with
    /// a configuration-history row. The settings seed above only runs on an empty table, so a database upgraded from
    /// before a setting existed would otherwise run on a default in code that nobody can see or audit (Cycle 359).
    /// Code defaults equal catalog defaults (TEST-BB-397), so storing them changes no behavior.
    /// </summary>
    private static async Task EnsureCatalogPoliciesStoredAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var stored = (await context.SystemSettings.Select(s => s.Key).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        var missing = FacilityPolicyCatalog.All.Where(d => !stored.Contains(d.Key)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var added = missing.Select(d => new SystemSetting
        {
            Key = d.Key,
            Value = d.DefaultValue,
            Category = d.Category,
            Description = d.Description
        }).ToList();
        context.SystemSettings.AddRange(added);
        await context.SaveChangesAsync(ct);

        var now = DateTime.UtcNow;
        context.ConfigurationChangeHistory.AddRange(added.Select(row => new Domain.Audit.ConfigurationChangeHistory
        {
            EntityType = nameof(SystemSetting),
            EntityId = row.Id,
            Version = 1,
            Action = ConfigChangeAction.Create,
            NewValueJson = System.Text.Json.JsonSerializer.Serialize(new { row.Key, row.Value, row.Category }),
            ChangeReason = "Facility policy was not stored; added at its Facility Policies default, which the system was already using.",
            ChangedBy = "system",
            ChangedUtc = now
        }));
        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// OCD-089 decided 2026-11-14: lookback notify-within is 84 days for every lookback type. A database that stored the
    /// earlier "not set" (0) is moved to 84 once, with a configuration-history row; any other entered value is kept.
    /// </summary>
    /// <summary>
    /// OCD-092 (decided 2026-11-16): stored ISBT 128 expiration codes written with century 2 (the old encoder) or in the demo
    /// seeder's prefixed form are rewritten once in the ICCBBA form (century 0 for the 2000s), so a label scan matches them.
    /// </summary>
    private static async Task EnsureIsbtExpirationCenturyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var units = await context.BloodUnits.Where(u => u.ExpirationEncoded != null).ToListAsync(ct);
        var changed = 0;
        foreach (var unit in units)
        {
            if (BloodBankLIS.Domain.Isbt128.Parsing.ExpirationParser.RepairStoredEncoding(unit.ExpirationEncoded) is { } repaired)
            {
                unit.ExpirationEncoded = repaired;
                changed++;
            }
        }

        if (changed > 0)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureLookbackNotifyDecidedAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var row = await context.SystemSettings.FirstOrDefaultAsync(s => s.Key == FacilityPolicyKeys.LookbackNotifyWithinDays, ct);
        if (row is null || row.Value?.Trim() != "0"
            || await context.ConfigurationChangeHistory.AnyAsync(h => h.EntityType == nameof(SystemSetting) && h.EntityId == row.Id
                && h.ChangeReason != null && h.ChangeReason.StartsWith("OCD-089 decided"), ct))
        {
            return;
        }

        var before = row.Value;
        row.Value = "84";
        var definition = FacilityPolicyCatalog.All.First(d => d.Key == FacilityPolicyKeys.LookbackNotifyWithinDays);
        row.Description = definition.Description;
        context.ConfigurationChangeHistory.Add(new Domain.Audit.ConfigurationChangeHistory
        {
            EntityType = nameof(SystemSetting),
            EntityId = row.Id,
            Version = 2,
            Action = ConfigChangeAction.Update,
            OldValueJson = System.Text.Json.JsonSerializer.Serialize(new { row.Key, Value = before }),
            NewValueJson = System.Text.Json.JsonSerializer.Serialize(new { row.Key, row.Value }),
            ChangeReason = "OCD-089 decided 2026-11-14: notify the physician within 84 days, for every lookback type (was not set).",
            ChangedBy = "system",
            ChangedUtc = DateTime.UtcNow
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureWardReceiptPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RequireWardReceipt, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireWardReceipt,
            Value = "true",
            Category = "Transfusion",
            Description = "Require the receiving location to acknowledge the unit before transfusion documentation."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureRetrospectiveCrossmatchPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RetrospectiveCrossmatchDueHours, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RetrospectiveCrossmatchDueHours,
            Value = "24",
            Category = "Issue",
            Description = "Hours after an uncrossmatched emergency or MTP issue when retrospective XM is due."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureInTransitDueHoursPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.InTransitDueHours, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.InTransitDueHours,
            Value = "4",
            Category = "Issue",
            Description = "Hours after issue when ward receipt of a cooler / in-transit unit is due."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureBlockAboSelfVerifyPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.BlockAboSelfVerify, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.BlockAboSelfVerify,
            Value = "true",
            Category = "Result",
            Description = "When true, the user who entered a patient ABO/Rh cannot verify it."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureAllowElectronicCrossmatchPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.AllowElectronicCrossmatch, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.AllowElectronicCrossmatch,
            Value = "false",
            Category = "Issue",
            Description = "Permit computer XM and electronic issue after AABB 5.16 preconditions. Off until enabled in Facility Policy (OCD-006)."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureReturnToAvailableMinutesPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.ReturnToAvailableMinutes, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.ReturnToAvailableMinutes,
            Value = ReturnReissueRule.DefaultReturnToAvailableMinutes.ToString(),
            Category = "Issue",
            Description = "Minutes after issue when a unit may still return to Available. After this window only quarantine or discard are allowed."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureProductChargeOnTransfusePolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.ProductChargeOnTransfuse, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.ProductChargeOnTransfuse,
            Value = "false",
            Category = "Billing",
            Description = "When true, product charges are captured on transfusion. When false, they are captured at issue."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureRequireSecondAboForCellularIssuePolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RequireSecondAboForCellularIssue, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireSecondAboForCellularIssue,
            Value = "true",
            Category = "Issue",
            Description = "Require two concordant ABO/Rh determinations before non-emergency RBC or whole-blood issue."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureUncrossmatchedIssuePoliciesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        await EnsureSettingAsync(
            context,
            FacilityPolicyKeys.UncrossmatchedCellularMustBeGroupO,
            "true",
            "Issue",
            "Uncrossmatched emergency or MTP red cells and whole blood should be group O.",
            ct);
        await EnsureSettingAsync(
            context,
            FacilityPolicyKeys.UncrossmatchedONegForChildbearing,
            "true",
            "Issue",
            "Uncrossmatched red cells for childbearing-potential recipients should be RhD-negative.",
            ct);
        await EnsureSettingAsync(
            context,
            FacilityPolicyKeys.ChildbearingAgeYears,
            "50",
            "Issue",
            "Inclusive upper age treated as childbearing potential when applying uncrossmatched RhD policy.",
            ct);
    }

    private static async Task EnsureSettingAsync(
        BloodBankDbContext context,
        string key,
        string value,
        string category,
        string description,
        CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == key, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = key,
            Value = value,
            Category = category,
            Description = description
        });
        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Ensures the active compatibility table contains the documented domain rule codes
    /// (SafeTrace / SoftBank compatibility dictionary). Does not overwrite facility edits.
    /// </summary>
    private static async Task EnsureCompatibilityRuleCatalogAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var version = await context.CompatibilityRuleVersions
            .OrderByDescending(v => v.IsActive)
            .ThenByDescending(v => v.EffectiveDate)
            .FirstOrDefaultAsync(ct);
        if (version is null)
        {
            version = new CompatibilityRuleVersion
            {
                Version = "1.0",
                PolicyVersion = "AABB-5.14",
                EffectiveDate = new DateOnly(2020, 1, 1),
                IsActive = true,
                Notes = "Institutional compatibility table seeded from domain rule codes. MEDICAL_DIRECTOR_APPROVAL required before production use."
            };
            context.CompatibilityRuleVersions.Add(version);
            await context.SaveChangesAsync(ct);
        }

        var existing = await context.CompatibilityRules
            .Where(r => r.CompatibilityRuleVersionId == version.Id)
            .Select(r => r.RuleCode)
            .ToListAsync(ct);
        var known = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        var added = false;
        foreach (var definition in CompatibilityRuleCatalog.Defaults)
        {
            if (!known.Add(definition.RuleCode))
            {
                continue;
            }

            context.CompatibilityRules.Add(new CompatibilityRule
            {
                CompatibilityRuleVersionId = version.Id,
                RuleCode = definition.RuleCode,
                ComponentClass = definition.ComponentClass,
                RuleFamily = definition.RuleFamily,
                ExpressionJson = "{}",
                Severity = definition.Severity,
                Description = definition.Description,
                IsActive = true
            });
            added = true;
        }

        if (added)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureQuarantineReleaseVerifierPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RequireQuarantineReleaseVerifier, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireQuarantineReleaseVerifier,
            Value = "true",
            Category = "Inventory",
            Description = "Require a distinct directory user to release a unit from quality quarantine."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureReceiveVisualInspectionPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RequireReceiveVisualInspection, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireReceiveVisualInspection,
            Value = "true",
            Category = "Inventory",
            Description = "Require an acceptable visual inspection before a unit can be received."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureReceiveVerifierPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        const string description = "When true, receiving a unit requires a distinct directory user as second verifier.";
        var existing = await context.SystemSettings
            .FirstOrDefaultAsync(s => s.Key == FacilityPolicyKeys.RequireReceiveVerifier, ct);
        if (existing is not null)
        {
            if (existing.Value == "true"
                && existing.Description == "Require a distinct directory user as second verifier when receiving a unit.")
            {
                existing.Value = "false";
                existing.Description = description;
                await context.SaveChangesAsync(ct);
            }

            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireReceiveVerifier,
            Value = "false",
            Category = "Inventory",
            Description = description
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureReceiveTemperaturePolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RequireReceiveTemperature, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireReceiveTemperature,
            Value = "true",
            Category = "Inventory",
            Description = "Require a shipping-container temperature in the 1–10 °C range before receiving a unit."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureDiscardVerifierPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RequireDiscardVerifier, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireDiscardVerifier,
            Value = "true",
            Category = "Inventory",
            Description = "Require a distinct directory user as second verifier when discarding a unit."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureDirectedConversionVerifierPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.RequireDirectedConversionVerifier, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.RequireDirectedConversionVerifier,
            Value = "true",
            Category = "Inventory",
            Description = "Require a distinct directory user to convert a directed unit to allogeneic inventory."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureExpectedArrivalDueHoursPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.ExpectedArrivalDueHours, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.ExpectedArrivalDueHours,
            Value = "24",
            Category = "Inventory",
            Description = "Hours after packing-list expect when inbound arrival is due."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureNearExpiryWarningHoursPolicyAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SystemSettings.AnyAsync(s => s.Key == FacilityPolicyKeys.NearExpiryWarningHours, ct))
        {
            return;
        }

        context.SystemSettings.Add(new SystemSetting
        {
            Key = FacilityPolicyKeys.NearExpiryWarningHours,
            Value = "24",
            Category = "Inventory",
            Description = "Hours before unit expiration when the near-expiry worklist includes the unit."
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedIsbt128LookupsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (!await context.IsbtDataStructures.AnyAsync(ct))
        {
            context.IsbtDataStructures.AddRange(
                new IsbtDataStructure { DataIdentifier = "=", Kind = IsbtDataStructureKind.DonationIdentificationNumber, Description = "DIN (PLACEHOLDER)" },
                new IsbtDataStructure { DataIdentifier = "=%", Kind = IsbtDataStructureKind.AboRhd, Description = "ABO/RhD (PLACEHOLDER)" },
                new IsbtDataStructure { DataIdentifier = "=<", Kind = IsbtDataStructureKind.ProductCode, Description = "Product (PLACEHOLDER)" },
                new IsbtDataStructure { DataIdentifier = "=>", Kind = IsbtDataStructureKind.ExpirationDate, Description = "Expiration date (PLACEHOLDER)" },
                new IsbtDataStructure { DataIdentifier = "&>", Kind = IsbtDataStructureKind.ExpirationDateTime, Description = "Expiration date/time (PLACEHOLDER)" },
                new IsbtDataStructure { DataIdentifier = "=*", Kind = IsbtDataStructureKind.CollectionDate, Description = "Collection date (PLACEHOLDER)" },
                new IsbtDataStructure { DataIdentifier = "&*", Kind = IsbtDataStructureKind.CollectionDateTime, Description = "Collection date/time (PLACEHOLDER)" });
            await context.SaveChangesAsync(ct);
        }

        if (!await context.IsbtCollectionTypes.AnyAsync(ct))
        {
            context.IsbtCollectionTypes.Add(new IsbtCollectionType
            {
                Code = "0",
                Description = "PLACEHOLDER — Volunteer/allogeneic (requires ICCBBA confirmation)",
                IsPlaceholder = true
            });
            await context.SaveChangesAsync(ct);
        }

        if (!await context.IsbtAboRhdCodes.AnyAsync(ct))
        {
            // Intentionally fabricated facility demo codes — NOT official ISBT ABO/RhD encodings.
            context.IsbtAboRhdCodes.AddRange(
                new IsbtAboRhdCode
                {
                    Code = "DEMO",
                    Abo = AboGroup.O,
                    RhD = RhType.Positive,
                    CollectionType = "Volunteer/allogeneic (PLACEHOLDER)",
                    SpecialMessage = "PLACEHOLDER demo code — replace with ICCBBA table",
                    IsPlaceholder = true
                },
                new IsbtAboRhdCode
                {
                    Code = "DEMA",
                    Abo = AboGroup.A,
                    RhD = RhType.Negative,
                    CollectionType = "Volunteer/allogeneic (PLACEHOLDER)",
                    IsPlaceholder = true
                });
            await context.SaveChangesAsync(ct);
        }

        await SeedUsSupplierProductCodesAsync(context, ct);
        await SeedPublicAboRhdCodesAsync(context, ct);

        if (!await context.CompatibilityRuleVersions.AnyAsync(ct))
        {
            var version = new CompatibilityRuleVersion
            {
                Version = "PLACEHOLDER-1",
                PolicyVersion = "PLACEHOLDER-POLICY-1",
                EffectiveDate = new DateOnly(2020, 1, 1),
                IsActive = true,
                Notes = "INSTITUTIONAL_POLICY_REVIEW / MEDICAL_DIRECTOR_APPROVAL required before clinical use."
            };
            context.CompatibilityRuleVersions.Add(version);
            await context.SaveChangesAsync(ct);

            context.CompatibilityRules.Add(new CompatibilityRule
            {
                CompatibilityRuleVersionId = version.Id,
                RuleCode = "RBC-ABO-BASE",
                ComponentClass = ComponentClass.RedBloodCells,
                RuleFamily = "RedBloodCells",
                ExpressionJson = "{}",
                Severity = "HardStop",
                Description = BaseRowDescription
            });
            await context.SaveChangesAsync(ct);
        }

        // Earlier seeds described this row in code terms. Reword it only while it still holds that text.
        var baseRow = await context.CompatibilityRules.FirstOrDefaultAsync(
            r => r.RuleCode == "RBC-ABO-BASE" && r.Description == EarlierBaseRowDescription, ct);
        if (baseRow is not null)
        {
            baseRow.Description = BaseRowDescription;
            await context.SaveChangesAsync(ct);
        }
    }

    private const string EarlierBaseRowDescription = "Delegates to domain AboCompatibilityRule (placeholder version row).";

    /// <summary>What the seeded RBC-ABO-BASE row does, in words: nothing reports it, so it changes no decision.</summary>
    public const string BaseRowDescription =
        "Example row from the seeded table. No check reports this code, so it has no effect at issue; red-cell ABO is checked by ISS-ABO-COMPAT.";

    /// <summary>
    /// Idempotent upsert of commonly published US supplier ISBT PDCs into <see cref="IsbtProductCode"/>.
    /// Inserts missing codes and refreshes description/component class for seed rows.
    /// </summary>
    private static async Task SeedUsSupplierProductCodesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var seedRows = UsSupplierProductCodeSeed.CreateRows();
        var existing = await context.IsbtProductCodes.ToListAsync(ct);
        var byPdc = existing
            .GroupBy(r => r.ProductDescriptionCode, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

        var changed = false;
        foreach (var seed in seedRows)
        {
            if (byPdc.TryGetValue(seed.ProductDescriptionCode, out var rows))
            {
                // Licensed (non-placeholder) rows must survive restart. Do not add or
                // refresh the US-public-subset seed when a facility extract replaced the code.
                if (rows.Any(r => !r.IsPlaceholder))
                    continue;

                // Unique index is (PDC, StandardVersion); collapse leftover placeholder
                // duplicates for the same PDC first.
                for (var i = 1; i < rows.Count; i++)
                {
                    context.IsbtProductCodes.Remove(rows[i]);
                    changed = true;
                }

                var row = rows[0];
                if (row.Description != seed.Description
                    || row.ComponentClass != seed.ComponentClass
                    || row.StandardVersion != seed.StandardVersion
                    || row.AttributesJson != seed.AttributesJson
                    || row.RequiresExtendedDivision != seed.RequiresExtendedDivision
                    || !row.IsPlaceholder)
                {
                    row.Description = seed.Description;
                    row.ComponentClass = seed.ComponentClass;
                    row.StandardVersion = seed.StandardVersion;
                    row.AttributesJson = seed.AttributesJson;
                    row.RequiresExtendedDivision = seed.RequiresExtendedDivision;
                    row.IsPlaceholder = seed.IsPlaceholder;
                    changed = true;
                }
            }
            else
            {
                context.IsbtProductCodes.Add(seed);
                changed = true;
            }
        }

        if (changed)
            await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Adds the eight standard published ISBT 128 ABO/RhD codes when a code is not already in the catalog (under any
    /// version), so a supplier label's blood group decodes; a licensed or facility row for the code is never changed.
    /// </summary>
    private static async Task SeedPublicAboRhdCodesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var existing = (await context.IsbtAboRhdCodes.Select(r => r.Code).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        var missing = UsPublicAboRhdCodeSeed.CreateRows().Where(r => !existing.Contains(r.Code)).ToList();
        if (missing.Count > 0)
        {
            context.IsbtAboRhdCodes.AddRange(missing);
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Seeds the no-login dev-mode account (<c>DEV_ADMIN</c>) with a Dev Admin role that
    /// holds every permission. Only invoked when dev mode is enabled in a Development host.
    /// Idempotent.
    /// </summary>
    public static async Task SeedDevAdminAsync(BloodBankDbContext context, CancellationToken ct = default)
    {
        const string devUser = "DEV_ADMIN";

        var permissions = await context.Permissions.ToListAsync(ct);
        if (permissions.Count == 0)
        {
            return;
        }

        var byCode = permissions.ToDictionary(p => p.Code, StringComparer.Ordinal);

        var devRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Dev Admin", ct);
        if (devRole is null)
        {
            devRole = AddRole(context, "Dev Admin", "No-login development administrator (all permissions)", byCode, 3, PermissionCodes.All.ToArray());
            await context.SaveChangesAsync(ct);
        }
        else if (devRole.SecurityLevel < 3)
        {
            devRole.SecurityLevel = 3;
            await context.SaveChangesAsync(ct);
        }

        var user = await context.Users.FirstOrDefaultAsync(u => u.UserName == devUser, ct);
        if (user is null)
        {
            AddUser(context, devUser, "Development Administrator", devRole);
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Seeds the full permission catalog, the standard roles, and demo accounts
    /// (see docs/validation-plan.md section 3). Authorization evaluates permission
    /// codes; roles only aggregate them.
    /// </summary>
    private static async Task SeedIdentityAsync(BloodBankDbContext context, bool demo, CancellationToken ct)
    {
        if (await context.Permissions.AnyAsync(ct))
        {
            return;
        }

        var permissions = PermissionCodes.All
            .Select(code => new Permission { Code = code })
            .ToList();
        context.Permissions.AddRange(permissions);
        await context.SaveChangesAsync(ct);

        var byCode = permissions.ToDictionary(p => p.Code, StringComparer.Ordinal);

        // Technologist: routine bench work. No override/discard/correction/cancellation.
        var technologistCodes = new[]
        {
            PermissionCodes.PatientWrite,
            PermissionCodes.SpecimenAccession, PermissionCodes.SpecimenReject, PermissionCodes.SpecimenEdit,
            PermissionCodes.ReportRun,
            PermissionCodes.ResultEnter, PermissionCodes.ResultVerify,
            PermissionCodes.ImmunoRecord,
            PermissionCodes.InventoryReceive, PermissionCodes.InventoryTransfer, PermissionCodes.InventoryRelease,
            PermissionCodes.InventoryModify,
            PermissionCodes.CompatibilityCrossmatch, PermissionCodes.CompatibilityAllocate,
            PermissionCodes.IssueCreate, PermissionCodes.IssueReturn, PermissionCodes.TransfusionDocument,
            PermissionCodes.PrintLabel,
            PermissionCodes.BillingReview,
            PermissionCodes.Hl7Manage, PermissionCodes.InstrumentManage,
            PermissionCodes.AuditRead, PermissionCodes.ShiftHandoff,
            PermissionCodes.ProviderOutsideAdd
        };

        // Supervisor: technologist plus the dangerous/override actions.
        var supervisorCodes = technologistCodes.Concat(new[]
        {
            PermissionCodes.ResultCorrect,
            PermissionCodes.ResultInvalidate,
            PermissionCodes.ImmunoOverride,
            PermissionCodes.InventoryDiscard,
            PermissionCodes.IssueOverride,
            PermissionCodes.IssueEmergencyRelease,
            PermissionCodes.OverrideApprove,
            PermissionCodes.PatientMerge,
            PermissionCodes.PrintReprint,
            PermissionCodes.BillingCancel, PermissionCodes.BillingExport,
            PermissionCodes.LookbackManage, PermissionCodes.ReactionInvestigate, PermissionCodes.DeviationManage
        }).Distinct().ToArray();

        // Specialized administrative roles. Each gets read access to all config plus
        // edit/activate on its own area (least privilege).
        var interfaceAnalystCodes = new[]
        {
            PermissionCodes.Hl7Manage, PermissionCodes.InstrumentManage, PermissionCodes.AuditRead,
            PermissionCodes.AdminConfigView, PermissionCodes.AdminConfigEdit, PermissionCodes.AdminConfigActivate,
            PermissionCodes.AdminHl7Manage, PermissionCodes.AdminInstrumentsManage, PermissionCodes.AdminAuditReview
        };
        var inventoryManagerCodes = new[]
        {
            PermissionCodes.InventoryReceive, PermissionCodes.InventoryTransfer, PermissionCodes.InventoryRelease, PermissionCodes.InventoryDiscard,
            PermissionCodes.InventoryModify, PermissionCodes.ReportRun,
            PermissionCodes.AdminConfigView, PermissionCodes.AdminConfigEdit, PermissionCodes.AdminConfigActivate,
            PermissionCodes.AdminProductsManage, PermissionCodes.AdminModificationRulesManage
        };
        var billingAnalystCodes = new[]
        {
            PermissionCodes.BillingReview, PermissionCodes.BillingCancel, PermissionCodes.BillingExport,
            PermissionCodes.AdminConfigView
        };
        var auditorCodes = new[]
        {
            PermissionCodes.AuditRead, PermissionCodes.ReportRun, PermissionCodes.AdminConfigView, PermissionCodes.AdminAuditReview
        };
        // Non-interactive interface engine / system integrations.
        var serviceAccountCodes = new[] { PermissionCodes.Hl7Manage, PermissionCodes.InstrumentManage };

        var administrator = AddRole(context, "Administrator", "Full system access", byCode, 3, PermissionCodes.All.ToArray());
        var supervisor = AddRole(context, "Supervisor", "Bench work plus overrides and dangerous actions", byCode, 2, supervisorCodes);
        var technologist = AddRole(context, "Technologist", "Routine bench work", byCode, 1, technologistCodes);
        var readOnly = AddRole(context, "ReadOnly", "Audit and read-only access", byCode, 0, PermissionCodes.AuditRead, PermissionCodes.ReportRun);
        var interfaceAnalyst = AddRole(context, "Interface Analyst", "HL7 interface configuration and monitoring", byCode, 0, interfaceAnalystCodes);
        var inventoryManager = AddRole(context, "Inventory Manager", "Inventory operations and product configuration", byCode, 0, inventoryManagerCodes);
        var billingAnalyst = AddRole(context, "Billing Analyst", "Billing review, cancel, and export", byCode, 0, billingAnalystCodes);
        var auditor = AddRole(context, "Auditor", "Read-only audit and configuration history review", byCode, 0, auditorCodes);
        var serviceAccount = AddRole(context, "Service Account", "Non-interactive system/service integrations", byCode, 0, serviceAccountCodes);
        await context.SaveChangesAsync(ct);

        if (!demo) return;
        AddUser(context, "admin", "System Administrator", administrator);
        AddUser(context, "supervisor", "Sam Supervisor", supervisor);
        AddUser(context, "tech1", "Terry Technologist", technologist);
        AddUser(context, "viewer", "Val Viewer", readOnly);
        AddUser(context, "analyst", "Ana Analyst", interfaceAnalyst);
        AddUser(context, "invmgr", "Ingrid Manager", inventoryManager);
        AddUser(context, "biller", "Bill Biller", billingAnalyst);
        AddUser(context, "auditor", "Ada Auditor", auditor);
        AddUser(context, "svc-interface", "Interface Engine", serviceAccount, isServiceAccount: true);
        await context.SaveChangesAsync(ct);
    }

    private static Role AddRole(
        BloodBankDbContext context,
        string name,
        string description,
        IReadOnlyDictionary<string, Permission> byCode,
        int securityLevel,
        params string[] codes)
    {
        var role = new Role { Name = name, Description = description, SecurityLevel = securityLevel };
        context.Roles.Add(role);
        foreach (var code in codes.Distinct(StringComparer.Ordinal))
        {
            role.RolePermissions.Add(new RolePermission { Permission = byCode[code] });
        }

        return role;
    }

    /// <summary>
    /// Idempotent: applies canonical security levels to known roles after schema upgrade.
    /// </summary>
    private static async Task EnsureRoleSecurityLevelsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var levelByName = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Administrator"] = 3,
            ["Dev Admin"] = 3,
            ["Supervisor"] = 2,
            ["Technologist"] = 1
        };

        var names = levelByName.Keys.ToList();
        var roles = await context.Roles.Where(r => names.Contains(r.Name)).ToListAsync(ct);
        var changed = false;
        foreach (var role in roles)
        {
            if (levelByName.TryGetValue(role.Name, out var level) && role.SecurityLevel != level)
            {
                role.SecurityLevel = level;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Starter discard codes for wastage reporting. They are facility-editable examples,
    /// not a regulatory list. OTHER requires a comment.
    /// </summary>
    /// <summary>Starter list for the facility to edit (Admin › Specimen Rejection Reasons); not a regulatory list.</summary>
    /// <summary>
    /// OCD-057. No reaction and No treatment always exist. The starter reaction list follows the adverse reaction
    /// categories of the CDC NHSN Hemovigilance Module, as an example for the facility to edit. No treatments are
    /// seeded: the facility's medical director defines them in Administration.
    /// </summary>
    private static async Task SeedReactionCatalogAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var existing = await context.ReactionCatalogEntries.ToListAsync(ct);
        foreach (var kind in new[] { ReactionCatalogKind.ReactionType, ReactionCatalogKind.Treatment })
        {
            if (!existing.Any(e => e.Kind == kind && e.Code == ReactionConclusionRule.NoneCode))
            {
                context.ReactionCatalogEntries.Add(new ReactionCatalogEntry
                {
                    Kind = kind,
                    Code = ReactionConclusionRule.NoneCode,
                    Text = kind == ReactionCatalogKind.ReactionType ? ReactionConclusionRule.NoReactionText : ReactionConclusionRule.NoTreatmentText,
                    SortOrder = 0,
                    IsActive = true,
                    IsNoneOption = true
                });
            }
        }

        if (!existing.Any(e => e.Kind == ReactionCatalogKind.ReactionType && !e.IsNoneOption))
        {
            var starter = new (string Code, string Text)[]
            {
                ("AHTR", "Acute hemolytic transfusion reaction"),
                ("DHTR", "Delayed hemolytic transfusion reaction"),
                ("DSTR", "Delayed serologic transfusion reaction"),
                ("ALLERGIC", "Allergic reaction"),
                ("HYPOTENSIVE", "Hypotensive transfusion reaction"),
                ("FNHTR", "Febrile non-hemolytic transfusion reaction"),
                ("TACO", "Transfusion-associated circulatory overload"),
                ("TRALI", "Transfusion-related acute lung injury"),
                ("TAD", "Transfusion-associated dyspnea"),
                ("TAGVHD", "Transfusion-associated graft-versus-host disease"),
                ("PTP", "Post-transfusion purpura"),
                ("TTI", "Transfusion-transmitted infection"),
                ("OTHER", "Other or unknown")
            };
            var sort = 10;
            foreach (var (code, text) in starter)
            {
                context.ReactionCatalogEntries.Add(new ReactionCatalogEntry
                {
                    Kind = ReactionCatalogKind.ReactionType, Code = code, Text = text, SortOrder = sort, IsActive = true
                });
                sort += 10;
            }
        }

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedSpecimenRejectionReasonsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var seeds = new (string Code, string Text, bool RequiresComment, int Sort)[]
        {
            ("HEMOLYZED", "Hemolyzed", false, 10),
            ("CLOTTED", "Clotted", false, 20),
            ("QNS", "Quantity not sufficient", false, 30),
            ("UNLABELED", "Unlabeled", false, 40),
            ("LABEL", "Label incomplete, illegible, or does not match the requisition", false, 50),
            ("WBIT", "Suspected wrong blood in tube", true, 60),
            ("TUBE", "Wrong tube type", false, 70),
            ("AGE", "Too old to test", false, 80),
            ("OTHER", "Other", true, 90)
        };

        var changed = false;
        foreach (var (code, text, requiresComment, sort) in seeds)
        {
            if (await context.SpecimenRejectionReasons.AnyAsync(r => r.Code == code, ct))
            {
                continue;
            }

            context.SpecimenRejectionReasons.Add(new SpecimenRejectionReason
            {
                Code = code,
                Text = text,
                RequiresComment = requiresComment,
                SortOrder = sort,
                IsActive = true
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedUnitDiscardReasonsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var seeds = new (string Code, string Text, bool RequiresComment, int Sort)[]
        {
            ("EXPIRED", "Expired before use", false, 10),
            ("BAG", "Bag, port, or seal damaged", false, 20),
            ("VISUAL", "Failed visual inspection", false, 30),
            ("TEMP", "Storage or transport temperature out of range", false, 40),
            ("RETURN", "Returned and not eligible for reissue", false, 50),
            ("RECALL", "Supplier recall or lookback", false, 60),
            ("OTHER", "Other", true, 90)
        };

        var changed = false;
        foreach (var (code, text, requiresComment, sort) in seeds)
        {
            if (await context.UnitDiscardReasons.AnyAsync(r => r.Code == code, ct))
            {
                continue;
            }

            context.UnitDiscardReasons.Add(new UnitDiscardReason
            {
                Code = code,
                Text = text,
                RequiresComment = requiresComment,
                SortOrder = sort,
                IsActive = true
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedOrderCancellationReasonsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var seeds = new (string Code, string Text, int Sort)[]
        {
            ("DUP", "Duplicate order", 10),
            ("ERR", "Entered in error", 20),
            ("NIND", "No longer indicated", 30),
            ("PTREQ", "Cancelled at patient request", 40),
            ("SPEC-EXPIRED", "Specimen expired.", 50)
        };

        var changed = false;
        foreach (var (code, text, sort) in seeds)
        {
            if (await context.OrderCancellationReasons.AnyAsync(r => r.Code == code, ct))
            {
                continue;
            }

            context.OrderCancellationReasons.Add(new OrderCancellationReason
            {
                Code = code,
                Text = text,
                SortOrder = sort,
                IsActive = true
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedCodedCommentDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var seeds = new (CommentPage Page, string Code, string Text, int Sort)[]
        {
            (CommentPage.Patient, "NOTE", "See chart notes.", 10),
            (CommentPage.Patient, "HX", "See historical immunohematology.", 20),
            (CommentPage.Order, "CALL", "Call results to the ordering location.", 10),
            (CommentPage.Order, "STAT", "Requested as STAT.", 20),
            (CommentPage.Specimen, "HEM", "Specimen hemolyzed.", 10),
            (CommentPage.Specimen, "QNS", "Quantity not sufficient.", 20),
            (CommentPage.Test, "RPT", "Results called and reported.", 10),
            (CommentPage.Test, "SEE", "See attached worksheet.", 20)
        };

        var changed = false;
        foreach (var (page, code, text, sort) in seeds)
        {
            if (await context.CodedCommentDefinitions.AnyAsync(c => c.Page == page && c.Code == code, ct))
            {
                continue;
            }

            context.CodedCommentDefinitions.Add(new CodedCommentDefinition
            {
                Page = page,
                Code = code,
                CommentText = text,
                SortOrder = sort,
                IsActive = true
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedExceptionDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var changed = false;

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            AboRhDeltaRule.DeltaCode,
            "ABO/Rh historical discrepancy",
            "Verified ABO/Rh disagrees with the patient's current historical type. Requires authorized override and Retain or Replace resolution.",
            minSecurityLevel: 2,
            isOverridable: true,
            ct);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            AntibodyHistoryCrossmatchRule.RuleCode,
            "Simple crossmatch with positive antibody screen or history",
            "Simple crossmatch selected for a patient with a current or historical positive antibody screen, or antibody history. Requires authorized override and a comment; complex crossmatch is preferred.",
            minSecurityLevel: 2,
            isOverridable: true,
            ct,
            updateDescriptionIfExists: true);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            AboCompatibilityRule.AboCode,
            "ABO antigen/antibody incompatibility",
            "Donor and recipient ABO types have an antigen/antibody conflict for the product component class. Not overridable.",
            minSecurityLevel: 0,
            isOverridable: false,
            ct);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            AboCompatibilityRule.RhCode,
            "Rh(D) incompatibility",
            "Rh-positive red cells or whole blood cannot be given to an Rh-negative recipient. Not overridable.",
            minSecurityLevel: 0,
            isOverridable: false,
            ct);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            AboCompatibilityRule.UnknownTypeCode,
            "ABO/Rh unknown",
            "Patient or unit ABO/Rh is unknown; compatibility cannot be established. Not overridable.",
            minSecurityLevel: 0,
            isOverridable: false,
            ct);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            BloodAttributeCompatibilityRule.AntigenNegCode,
            "Antigen-negative requirement not met",
            "Patient has a clinically significant antibody (current or historical); RBC or whole blood unit must be typed antigen-negative. Requires authorized override by supervisor or higher.",
            minSecurityLevel: 2,
            isOverridable: true,
            ct,
            updateDescriptionIfExists: true,
            syncPolicyIfExists: true);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            TransplantPhaseRule.Code,
            "Product does not suit the transplant phase",
            "The unit's ABO/Rh does not suit the type or types the patient's transplant phase calls for. Requires authorized override by supervisor or higher.",
            minSecurityLevel: 2,
            isOverridable: true,
            ct);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            CrossmatchValidityRule.Code,
            "Compatible crossmatch required",
            "RBC or whole blood (or other crossmatch-required product) requires a compatible, unexpired crossmatch unless emergency release. Not overridable via exception catalog.",
            minSecurityLevel: 0,
            isOverridable: false,
            ct);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            CrossmatchSpecimenRule.RetrospectiveCode,
            "Retrospective crossmatch on an expired pre-transfusion specimen",
            "After emergency release, the retrospective crossmatch may be recorded on the pre-transfusion specimen after it expires (OCD-050). Requires a reason and the authorizer; the override goes to supervisor review.",
            minSecurityLevel: 0,
            isOverridable: true,
            ct);

        changed |= await EnsureExceptionDefinitionAsync(
            context,
            SpecimenExpirationOverrideRule.Code,
            "Specimen expiration override",
            "Changing a specimen expiration away from the policy-computed collection window requires an authorized override by supervisor or higher.",
            minSecurityLevel: 2,
            isOverridable: true,
            ct);

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task<bool> EnsureExceptionDefinitionAsync(
        BloodBankDbContext context,
        string ruleCode,
        string name,
        string description,
        int minSecurityLevel,
        bool isOverridable,
        CancellationToken ct,
        bool updateDescriptionIfExists = false,
        bool syncPolicyIfExists = false)
    {
        var existing = await context.ExceptionDefinitions.FirstOrDefaultAsync(e => e.RuleCode == ruleCode, ct);
        if (existing is null)
        {
            context.ExceptionDefinitions.Add(new ExceptionDefinition
            {
                RuleCode = ruleCode,
                Name = name,
                Description = description,
                MinSecurityLevel = minSecurityLevel,
                IsOverridable = isOverridable,
                IsActive = true
            });
            return true;
        }

        var changed = false;
        if (updateDescriptionIfExists
            && (!string.Equals(existing.Description, description, StringComparison.Ordinal)
                || !string.Equals(existing.Name, name, StringComparison.Ordinal)))
        {
            existing.Name = name;
            existing.Description = description;
            changed = true;
        }

        if (syncPolicyIfExists
            && (existing.IsOverridable != isOverridable || existing.MinSecurityLevel != minSecurityLevel || !existing.IsActive))
        {
            existing.IsOverridable = isOverridable;
            existing.MinSecurityLevel = minSecurityLevel;
            existing.IsActive = true;
            changed = true;
        }

        return changed;
    }

    /// <summary>Accounts that come with the demonstration data. None belongs on a live system.</summary>
    public static readonly string[] DemoUserNames = ["admin", "supervisor", "tech1", "viewer", "analyst", "invmgr", "biller", "auditor", "DEV_ADMIN"];

    private static void AddUser(BloodBankDbContext context, string userName, string displayName, Role role, bool isServiceAccount = false)
    {
        var user = new User
        {
            UserName = userName,
            DisplayName = displayName,
            IsServiceAccount = isServiceAccount,
            PasswordHash = SecretHasher.Hash("demo")
        };
        user.UserRoles.Add(new UserRole { Role = role });
        context.Users.Add(user);
    }

    private static async Task SeedChargeMasterAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.ChargeCodes.AnyAsync(ct))
        {
            return;
        }

        var aboRh = new ChargeCode { Code = "BB-ABORH", Description = "ABO/Rh typing", DefaultAmount = 35.00m, CptCode = "86900", RevenueCode = "0301" };
        var screen = new ChargeCode { Code = "BB-SCREEN", Description = "Antibody screen", DefaultAmount = 55.00m, CptCode = "86850", RevenueCode = "0301" };
        var xm = new ChargeCode { Code = "BB-XM", Description = "Crossmatch", DefaultAmount = 75.00m, CptCode = "86920", RevenueCode = "0301" };
        var rbcIssue = new ChargeCode { Code = "BB-RBC-ISSUE", Description = "Red blood cell unit issued", DefaultAmount = 250.00m, CptCode = "P9021", RevenueCode = "0381" };
        var unitIssue = new ChargeCode { Code = "BB-UNIT-ISSUE", Description = "Blood product unit issued", DefaultAmount = 200.00m, RevenueCode = "0380" };
        var rbcTx = new ChargeCode { Code = "BB-RBC-TX", Description = "Red blood cell unit transfused", DefaultAmount = 75.00m, CptCode = "36430", RevenueCode = "0390" };
        context.ChargeCodes.AddRange(aboRh, screen, xm, rbcIssue, unitIssue, rbcTx);
        await context.SaveChangesAsync(ct);

        context.ChargeRules.AddRange(
            new ChargeRule { TriggerType = BillingTriggerType.TestVerified, TriggerKey = "ABORH", ChargeCodeId = aboRh.Id },
            new ChargeRule { TriggerType = BillingTriggerType.TestVerified, TriggerKey = "ABSC", ChargeCodeId = screen.Id },
            new ChargeRule { TriggerType = BillingTriggerType.TestVerified, TriggerKey = "XM", ChargeCodeId = xm.Id },
            new ChargeRule { TriggerType = BillingTriggerType.TestVerified, TriggerKey = "CXM", ChargeCodeId = xm.Id },
            new ChargeRule { TriggerType = BillingTriggerType.TestVerified, TriggerKey = "EXM", ChargeCodeId = xm.Id },
            // Product-specific rule plus a catch-all for any other issued unit.
            new ChargeRule { TriggerType = BillingTriggerType.UnitIssued, TriggerKey = "RBC-LR", ChargeCodeId = rbcIssue.Id },
            new ChargeRule { TriggerType = BillingTriggerType.UnitIssued, TriggerKey = null, ChargeCodeId = unitIssue.Id },
            new ChargeRule { TriggerType = BillingTriggerType.UnitTransfused, TriggerKey = "RBC-LR", ChargeCodeId = rbcTx.Id });

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedBillingCatalogsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var codes = await context.ChargeCodes.ToDictionaryAsync(c => c.Code, ct);

        if (!await context.TestServiceBillings.AnyAsync(ct)
            && codes.TryGetValue("BB-ABORH", out var aboRh)
            && codes.TryGetValue("BB-SCREEN", out var screen)
            && codes.TryGetValue("BB-XM", out var xm))
        {
            context.TestServiceBillings.AddRange(
                new TestServiceBilling { ChargeCodeId = aboRh.Id, Description = "ABO/Rh typing", Trigger = BillingTriggerType.TestVerified, TestCode = "ABORH" },
                new TestServiceBilling { ChargeCodeId = screen.Id, Description = "Antibody screen", Trigger = BillingTriggerType.TestVerified, TestCode = "ABSC" },
                new TestServiceBilling { ChargeCodeId = xm.Id, Description = "Crossmatch", Trigger = BillingTriggerType.TestVerified, TestCode = "XM" },
                new TestServiceBilling { ChargeCodeId = xm.Id, Description = "Computer crossmatch", Trigger = BillingTriggerType.TestVerified, TestCode = "CXM" },
                new TestServiceBilling { ChargeCodeId = xm.Id, Description = "Electronic crossmatch", Trigger = BillingTriggerType.TestVerified, TestCode = "EXM" });
        }

        if (!await context.ProductBillings.AnyAsync(ct)
            && codes.TryGetValue("BB-RBC-ISSUE", out var rbcIssue))
        {
            context.ProductBillings.Add(new ProductBilling
            {
                ChargeCodeId = rbcIssue.Id,
                Description = "Red blood cell unit issued",
                Trigger = BillingTriggerType.UnitIssued,
                IsbtProductCode = "E0336"
            });
            if (codes.TryGetValue("BB-RBC-TX", out var rbcTx))
            {
                context.ProductBillings.Add(new ProductBilling
                {
                    ChargeCodeId = rbcTx.Id,
                    Description = "Red blood cell unit transfused",
                    Trigger = BillingTriggerType.UnitTransfused,
                    IsbtProductCode = "E0336"
                });
            }
        }

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedActionCatalogAsync(BloodBankDbContext context, CancellationToken ct)
    {
        async Task<ChargeCode> EnsureChargeAsync(string code, string description, decimal amount, string? cpt, (string? Cpt, bool Set)? earlierSeed = null)
        {
            var existing = await context.ChargeCodes.FirstOrDefaultAsync(c => c.Code == code, ct);
            if (existing is not null)
            {
                // Loop 3 tick 84: an earlier seed put the wrong CPT on this example code. Correct it only while the row
                // still carries exactly that seeded value; a code the facility has edited is left as it is.
                if (earlierSeed is { Set: true } earlier && existing.CptCode == earlier.Cpt && existing.Description == description)
                {
                    existing.CptCode = cpt;
                    await context.SaveChangesAsync(ct);
                }

                return existing;
            }

            var created = new ChargeCode
            {
                Code = code,
                Description = description,
                DefaultAmount = amount,
                CptCode = cpt,
                RevenueCode = "0301"
            };
            context.ChargeCodes.Add(created);
            await context.SaveChangesAsync(ct);
            return created;
        }

        var irradiateCharge = await EnsureChargeAsync("BB-IRRAD", "Irradiation of blood product", 85.00m, "86945");
        var washCharge = await EnsureChargeAsync("BB-WASH", "Washing of blood product", 120.00m, null, earlierSeed: ("86985", true));
        var thawCharge = await EnsureChargeAsync("BB-THAW", "Thawing of plasma or cryoprecipitate", 45.00m, "86927");
        var vrCharge = await EnsureChargeAsync("BB-VR", "Volume reduction of blood product", 65.00m, "86960", earlierSeed: (null, true));
        var lrCharge = await EnsureChargeAsync("BB-LR", "Leukoreduction of blood product", 95.00m, null, earlierSeed: ("86960", true));
        var unitAntigenCharge = await EnsureChargeAsync("BB-UAG", "Unit antigen typing", 48.00m, "86905");

        var seeds = new (string Code, string Name, ModificationType Type, ChargeCode Charge, string Description)[]
        {
            ("IRRAD", "Irradiate", ModificationType.Irradiate, irradiateCharge, "Irradiate an allocated red cell, plasma, or platelet unit."),
            ("WASH", "Wash", ModificationType.Wash, washCharge, "Saline wash an allocated unit."),
            ("THAW", "Thaw", ModificationType.Thaw, thawCharge, "Thaw an allocated frozen product."),
            ("VR", "Volume reduce", ModificationType.VolumeReduction, vrCharge, "Volume-reduce an allocated unit."),
            ("LR", "Leukoreduce", ModificationType.Leukoreduction, lrCharge, "Leukoreduce an allocated unit.")
        };

        foreach (var seed in seeds)
        {
            var action = await context.ActionDefinitions.FirstOrDefaultAsync(a => a.Code == seed.Code, ct);
            if (action is null)
            {
                action = new ActionDefinition
                {
                    Code = seed.Code,
                    Name = seed.Name,
                    Category = ActionCategory.Modification,
                    ModificationType = seed.Type,
                    Description = seed.Description,
                    IsActive = true
                };
                context.ActionDefinitions.Add(action);
                await context.SaveChangesAsync(ct);
            }

            if (!await context.ActionBillings.AnyAsync(
                    b => b.ActionDefinitionId == action.Id && b.ChargeCodeId == seed.Charge.Id, ct))
            {
                context.ActionBillings.Add(new ActionBilling
                {
                    ActionDefinitionId = action.Id,
                    ChargeCodeId = seed.Charge.Id,
                    Description = seed.Description,
                    Trigger = BillingTriggerType.ActionCompleted,
                    IsActive = true
                });
            }
        }

        var unitAntigen = await context.ActionDefinitions.FirstOrDefaultAsync(a => a.Code == "UAGTYPE", ct);
        if (unitAntigen is null)
        {
            unitAntigen = new ActionDefinition
            {
                Code = "UAGTYPE",
                Name = "Unit antigen typing",
                Category = ActionCategory.UnitAntigenTyping,
                Description = "Type antigens on a unit assigned to a patient.",
                IsActive = true
            };
            context.ActionDefinitions.Add(unitAntigen);
            await context.SaveChangesAsync(ct);
        }

        if (!await context.ActionBillings.AnyAsync(
                b => b.ActionDefinitionId == unitAntigen.Id && b.ChargeCodeId == unitAntigenCharge.Id, ct))
        {
            context.ActionBillings.Add(new ActionBilling
            {
                ActionDefinitionId = unitAntigen.Id,
                ChargeCodeId = unitAntigenCharge.Id,
                Description = "Unit antigen typing",
                Trigger = BillingTriggerType.ActionCompleted,
                IsActive = true
            });
        }

        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Catalogs and charge rules can both fire on the same trigger. Demo seed keeps
    /// catalog rows as the live mapping and deactivates ChargeRules that duplicate
    /// those test codes or product codes so S-10 sees one charge per event. Catch-all
    /// (null-key) rules stay active for products without a catalog row.
    /// </summary>
    private static async Task DeactivateChargeRulesOverlappingCatalogsAsync(
        BloodBankDbContext context,
        CancellationToken ct)
    {
        var testKeys = await context.TestServiceBillings
            .Where(r => r.IsActive)
            .Select(r => new { r.Trigger, r.TestCode })
            .ToListAsync(ct);
        var productRows = await context.ProductBillings
            .Where(r => r.IsActive)
            .Select(r => new { r.Trigger, r.IsbtProductCode })
            .ToListAsync(ct);
        if (testKeys.Count == 0 && productRows.Count == 0)
        {
            return;
        }

        var isbtCodes = productRows
            .Select(r => r.IsbtProductCode)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct()
            .ToList();
        var productCodesByIsbt = await context.ProductTypes
            .Where(p => p.Isbt128ProductCode != null && isbtCodes.Contains(p.Isbt128ProductCode))
            .Select(p => new { p.Isbt128ProductCode, p.ProductCode })
            .ToListAsync(ct);

        var rules = await context.ChargeRules.Where(r => r.IsActive).ToListAsync(ct);
        var changed = false;
        foreach (var rule in rules)
        {
            if (string.IsNullOrWhiteSpace(rule.TriggerKey))
            {
                continue;
            }

            var overlapsTest = testKeys.Any(t =>
                t.Trigger == rule.TriggerType
                && string.Equals(t.TestCode, rule.TriggerKey, StringComparison.OrdinalIgnoreCase));
            var overlapsProduct = productRows.Any(p =>
                p.Trigger == rule.TriggerType
                && productCodesByIsbt.Any(map =>
                    string.Equals(map.Isbt128ProductCode, p.IsbtProductCode, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(map.ProductCode, rule.TriggerKey, StringComparison.OrdinalIgnoreCase)));
            if (!overlapsTest && !overlapsProduct)
            {
                continue;
            }

            rule.IsActive = false;
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureTransfusionBillingAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var rbcTx = await context.ChargeCodes.FirstOrDefaultAsync(c => c.Code == "BB-RBC-TX", ct);
        if (rbcTx is null)
        {
            rbcTx = new ChargeCode
            {
                Code = "BB-RBC-TX",
                Description = "Red blood cell unit transfused",
                DefaultAmount = 75.00m,
                CptCode = "36430",
                RevenueCode = "0390"
            };
            context.ChargeCodes.Add(rbcTx);
            await context.SaveChangesAsync(ct);
        }

        if (!await context.ChargeRules.AnyAsync(
                r => r.TriggerType == BillingTriggerType.UnitTransfused && r.TriggerKey == "RBC-LR", ct))
        {
            context.ChargeRules.Add(new ChargeRule
            {
                TriggerType = BillingTriggerType.UnitTransfused,
                TriggerKey = "RBC-LR",
                ChargeCodeId = rbcTx.Id
            });
        }

        if (!await context.ProductBillings.AnyAsync(
                r => r.Trigger == BillingTriggerType.UnitTransfused && r.IsbtProductCode == "E0336", ct))
        {
            context.ProductBillings.Add(new ProductBilling
            {
                ChargeCodeId = rbcTx.Id,
                Description = "Red blood cell unit transfused",
                Trigger = BillingTriggerType.UnitTransfused,
                IsbtProductCode = "E0336"
            });
        }

        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureCxmChargeRuleAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.ChargeRules.AnyAsync(
                r => r.TriggerType == BillingTriggerType.TestVerified && r.TriggerKey == "CXM", ct))
        {
            return;
        }

        var xmCharge = await context.ChargeCodes.FirstOrDefaultAsync(c => c.Code == "BB-XM", ct);
        if (xmCharge is null)
        {
            return;
        }

        context.ChargeRules.Add(new ChargeRule
        {
            TriggerType = BillingTriggerType.TestVerified,
            TriggerKey = "CXM",
            ChargeCodeId = xmCharge.Id
        });
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureExmBillingAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var xmCharge = await context.ChargeCodes.FirstOrDefaultAsync(c => c.Code == "BB-XM", ct);
        if (xmCharge is null)
        {
            return;
        }

        if (!await context.ChargeRules.AnyAsync(
                r => r.TriggerType == BillingTriggerType.TestVerified && r.TriggerKey == "EXM", ct))
        {
            context.ChargeRules.Add(new ChargeRule
            {
                TriggerType = BillingTriggerType.TestVerified,
                TriggerKey = "EXM",
                ChargeCodeId = xmCharge.Id
            });
        }

        if (!await context.TestServiceBillings.AnyAsync(
                r => r.Trigger == BillingTriggerType.TestVerified && r.TestCode == "EXM", ct))
        {
            context.TestServiceBillings.Add(new TestServiceBilling
            {
                ChargeCodeId = xmCharge.Id,
                Description = "Electronic crossmatch",
                Trigger = BillingTriggerType.TestVerified,
                TestCode = "EXM"
            });
        }

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedProductTypesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.ProductTypes.AnyAsync(ct))
        {
            return;
        }

        context.ProductTypes.AddRange(
            new ProductType { ProductCode = "RBC-LR", Name = "Red Blood Cells, Leukoreduced", ComponentClass = ComponentClass.RedBloodCells, RequiresCrossmatch = true, RequiresAboMatch = true, RequiresRhMatch = true, RequiresRetype = true, DefaultShelfLifeHours = 42 * 24, Isbt128ProductCode = "E0336" },
            new ProductType { ProductCode = "WB", Name = "Whole Blood", ComponentClass = ComponentClass.WholeBlood, RequiresCrossmatch = true, RequiresAboMatch = true, RequiresRhMatch = true, RequiresRetype = true, DefaultShelfLifeHours = 35 * 24, Isbt128ProductCode = "E0023" },
            new ProductType { ProductCode = "FFP", Name = "Fresh Frozen Plasma", ComponentClass = ComponentClass.Plasma, RequiresCrossmatch = false, DefaultShelfLifeHours = 365 * 24, Isbt128ProductCode = "E0701" },
            new ProductType { ProductCode = "PLT-A", Name = "Apheresis Platelets", ComponentClass = ComponentClass.Platelets, RequiresCrossmatch = false, DefaultShelfLifeHours = 5 * 24, Isbt128ProductCode = "E3077" });

        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Writes the standard ABO/Rh grid for products that have none. Existing rows are left
    /// alone so a later admin edit is not overwritten on the next startup.
    /// </summary>
    private static async Task EnsureProductAboRhPoliciesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var products = await context.ProductTypes
            .Select(p => new { p.Id, p.ComponentClass })
            .ToListAsync(ct);
        if (products.Count == 0)
        {
            return;
        }

        var configured = await context.ProductAboCompatibilities.Select(r => r.ProductTypeId)
            .Union(context.ProductRhCompatibilities.Select(r => r.ProductTypeId))
            .ToListAsync(ct);
        var skip = configured.ToHashSet();
        var added = false;
        foreach (var product in products)
        {
            if (skip.Contains(product.Id))
            {
                continue;
            }

            var policy = StandardProductAboRhPolicy.For(product.ComponentClass);
            foreach (var cell in policy.AboCells)
            {
                context.ProductAboCompatibilities.Add(new ProductAboCompatibility
                {
                    ProductTypeId = product.Id,
                    PatientAbo = cell.PatientAbo,
                    UnitAbo = cell.UnitAbo,
                    IsAllowed = cell.IsAllowed
                });
            }

            foreach (var cell in policy.RhCells)
            {
                context.ProductRhCompatibilities.Add(new ProductRhCompatibility
                {
                    ProductTypeId = product.Id,
                    SexGroup = cell.SexGroup,
                    PatientRh = cell.PatientRh,
                    UnitRh = cell.UnitRh,
                    IsAllowed = cell.IsAllowed
                });
            }

            added = true;
        }

        if (added)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// RBC and whole blood always require crossmatch; ensure catalog flags and WB product exist.
    /// </summary>
    private static async Task EnsureCellularProductCrossmatchFlagsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var changed = false;

        if (!await context.ProductTypes.AnyAsync(p => p.ProductCode == "WB", ct))
        {
            context.ProductTypes.Add(new ProductType
            {
                ProductCode = "WB",
                Name = "Whole Blood",
                ComponentClass = ComponentClass.WholeBlood,
                RequiresCrossmatch = true,
                RequiresAboMatch = true,
                RequiresRhMatch = true,
                RequiresRetype = true,
                DefaultShelfLifeHours = 35 * 24,
                Isbt128ProductCode = "E0023"
            });
            changed = true;
        }

        var cellular = await context.ProductTypes.Where(p =>
            p.ComponentClass == ComponentClass.RedBloodCells
            || p.ComponentClass == ComponentClass.WholeBlood).ToListAsync(ct);

        foreach (var product in cellular)
        {
            if (!product.RequiresCrossmatch)
            {
                product.RequiresCrossmatch = true;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Cellular products (RBC / whole blood) require confirmatory ABO/Rh retype on receipt.
    /// Plasma and platelets do not. Idempotent so existing catalogs pick up the flag.
    /// </summary>
    private static async Task EnsureProductRetypeFlagsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var products = await context.ProductTypes.ToListAsync(ct);
        var changed = false;
        foreach (var product in products)
        {
            var shouldRetype = product.ComponentClass is ComponentClass.RedBloodCells
                or ComponentClass.WholeBlood
                or ComponentClass.Granulocytes;
            if (product.RequiresRetype != shouldRetype)
            {
                product.RequiresRetype = shouldRetype;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedProductAttributesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.ProductAttributes.AnyAsync(ct))
        {
            return;
        }

        context.ProductAttributes.AddRange(
            new ProductAttribute { Code = "IRRAD", Name = "Irradiated", Description = "Gamma/X-ray irradiated to prevent TA-GVHD" },
            new ProductAttribute { Code = "LR", Name = "Leukoreduced", Description = "White cells reduced by filtration" },
            new ProductAttribute { Code = "CMVNEG", Name = "CMV Negative", Description = "Tested CMV seronegative" },
            new ProductAttribute { Code = "WASHED", Name = "Washed", Description = "Plasma removed by washing" },
            new ProductAttribute { Code = "VOLRED", Name = "Volume Reduced", Description = "Reduced plasma volume" });

        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Each seeded product gets the attributes its name states (Irradiated, Leukoreduced, Washed, Volume Reduced), so a
    /// patient's requirement for irradiated red cells can be met by "Red Blood Cells, Irradiated". End-user testing,
    /// 2026-11-12: no product had any attribute, so no unit could ever meet an irradiated requirement. A product that
    /// already has attributes (set by an administrator) is left as it is.
    /// </summary>
    /// <summary>
    /// The demo's crossmatches were seeded without their order, so Utilization put every one under "(no order)". Each
    /// crossmatch without an order is linked to the order its reservation belongs to, else the patient's latest blood
    /// order with a red-cell line (end-user testing pass 34). A crossmatch recorded in the system carries its order; a
    /// patient with no blood order is left alone. Runs every start and changes only crossmatches still without one.
    /// </summary>
    private static async Task EnsureDemoCrossmatchOrdersAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var unlinked = await context.Crossmatches.Where(x => x.OrderId == null).ToListAsync(ct);
        if (unlinked.Count == 0)
        {
            return;
        }

        var patientIds = unlinked.Select(x => x.PatientId).Distinct().ToList();
        var allocations = await context.Allocations.Where(a => patientIds.Contains(a.PatientId) && a.OrderId != null).ToListAsync(ct);
        var orders = await context.Orders.Where(o => patientIds.Contains(o.PatientId)).ToListAsync(ct);
        var orderIds = orders.Select(o => o.Id).ToList();
        var productOrders = (await context.OrderLines
                .Where(l => orderIds.Contains(l.OrderId) && l.LineCategory == OrderCategory.Product)
                .Select(l => l.OrderId).ToListAsync(ct))
            .ToHashSet();
        var changed = false;
        foreach (var crossmatch in unlinked)
        {
            var orderId = allocations.FirstOrDefault(a => a.PatientId == crossmatch.PatientId && a.BloodProductId == crossmatch.BloodProductId)?.OrderId
                ?? orders.Where(o => o.PatientId == crossmatch.PatientId && productOrders.Contains(o.Id))
                    .OrderByDescending(o => o.OrderedUtc).Select(o => (long?)o.Id).FirstOrDefault();
            if (orderId is not long id)
            {
                continue;
            }

            crossmatch.OrderId = id;
            crossmatch.EncounterId ??= orders.First(o => o.Id == id).EncounterId;
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureProductAttributeAssignmentsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var attributes = await context.ProductAttributes.ToDictionaryAsync(a => a.Code, ct);
        var assigned = (await context.ProductAttributeAssignments.Select(a => a.ProductTypeId).Distinct().ToListAsync(ct)).ToHashSet();
        var byName = new (string Word, string Code)[] { ("Irradiated", "IRRAD"), ("Leukoreduced", "LR"), ("Washed", "WASHED"), ("Volume Reduced", "VOLRED") };
        var added = false;
        foreach (var product in await context.ProductTypes.ToListAsync(ct))
        {
            if (assigned.Contains(product.Id))
            {
                continue;
            }

            foreach (var (word, code) in byName)
            {
                if (product.Name.Contains(word, StringComparison.OrdinalIgnoreCase) && attributes.TryGetValue(code, out var attribute))
                {
                    context.ProductAttributeAssignments.Add(new ProductAttributeAssignment { ProductTypeId = product.Id, ProductAttributeId = attribute.Id, IsActive = true });
                    added = true;
                }
            }
        }

        if (added)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedSpecialRequirementDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SpecialRequirementDefinitions.AnyAsync(ct))
        {
            await EnsureCategorizedSpecialRequirementExamplesAsync(context, ct);
            return;
        }

        var now = DateTime.UtcNow;

        SpecialRequirementDefinition Def(
            string code,
            string name,
            SpecialRequirementLevel level,
            SpecialRequirementEnforcementKind kind,
            int sort,
            string? productAttribute = null,
            string? instruction = null,
            string? unitTest = null) => new()
        {
            UnitTestCode = unitTest,
            Code = code,
            Name = name,
            Level = level,
            EnforcementKind = kind,
            ProductAttributeCode = productAttribute,
            Instruction = instruction,
            SortOrder = sort,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1,
            Category = SpecialRequirementDefinitionValidator.CategoryFor(kind)
        };

        context.SpecialRequirementDefinitions.AddRange(
            Def(SpecialRequirementCatalog.Irradiated, "Irradiated", SpecialRequirementLevel.Unit,
                SpecialRequirementEnforcementKind.RequireProductAttribute, 10, "IRRAD",
                "Issue only irradiated units."),
            // Met by the product code or a negative CMV test recorded on the unit.
            Def(SpecialRequirementCatalog.CmvNegative, "CMV-negative", SpecialRequirementLevel.Unit,
                SpecialRequirementEnforcementKind.RequireUnitTestNegative, 20, "CMVNEG",
                "Issue only CMV-negative units.", unitTest: "CMV"),
            Def(SpecialRequirementCatalog.Leukoreduced, "Leukoreduced", SpecialRequirementLevel.Unit,
                SpecialRequirementEnforcementKind.RequireProductAttribute, 30, "LR",
                "Issue only leukoreduced units."),
            Def(SpecialRequirementCatalog.Washed, "Washed", SpecialRequirementLevel.Unit,
                SpecialRequirementEnforcementKind.RequireProductAttribute, 40, "WASHED",
                "Issue only washed units."),
            Def(SpecialRequirementCatalog.AntigenNegative, "Antigen-negative", SpecialRequirementLevel.Unit,
                SpecialRequirementEnforcementKind.RequireAntigenNegative, 50, instruction:
                "Issue only units typed antigen-negative for the assigned antigen."),
            Def(SpecialRequirementCatalog.Other, "Other", SpecialRequirementLevel.Unit,
                SpecialRequirementEnforcementKind.RequireIssueAcknowledgment, 60,
                instruction: "Confirm the free-text special requirement against the unit at issue."),
            Def(SpecialRequirementCatalog.BloodWarmer, "Blood warmer", SpecialRequirementLevel.Issuing,
                SpecialRequirementEnforcementKind.RequireIssueAcknowledgment, 70,
                instruction: "Issue only after acknowledging that a blood warmer will be used."),
            Def(SpecialRequirementCatalog.ExtendedCrossmatch, "Extended crossmatch", SpecialRequirementLevel.Issuing,
                SpecialRequirementEnforcementKind.RequireComplexCrossmatch, 80,
                instruction: "Requires a complex (extended) serologic crossmatch; electronic XM is not permitted."),
            Def(SpecialRequirementCatalog.TypeForA2, "Type for A2", SpecialRequirementLevel.Patient,
                SpecialRequirementEnforcementKind.RequireAboSubgroup, 90,
                instruction: "Record A1/A2 subgroup on group A or AB patients before issue."));

        await context.SaveChangesAsync(ct);
        await EnsureCategorizedSpecialRequirementExamplesAsync(context, ct);
    }

    /// <summary>
    /// Starter entries for one unit category each, added by code when missing. They are examples the facility edits
    /// or deactivates, not clinical policy.
    /// </summary>
    private static async Task EnsureCategorizedSpecialRequirementExamplesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        SpecialRequirementDefinition Example(
            string code,
            string name,
            SpecialRequirementCategory category,
            SpecialRequirementEnforcementKind kind,
            ComponentClass? componentClass,
            int sort,
            string? productAttribute = null,
            string? allowedAbo = null,
            string? unitTest = null,
            string? instruction = null) => new()
        {
            Code = code,
            Name = name,
            Level = category == SpecialRequirementCategory.Informational ? SpecialRequirementLevel.Patient : SpecialRequirementLevel.Unit,
            Category = category,
            EnforcementKind = kind,
            ComponentClass = componentClass,
            ProductAttributeCode = productAttribute,
            AllowedAboGroups = allowedAbo,
            UnitTestCode = unitTest,
            Instruction = instruction,
            SortOrder = sort,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1
        };

        var examples = new[]
        {
            Example("GRPO-RBC", "Group O red cells only", SpecialRequirementCategory.UnitTyping,
                SpecialRequirementEnforcementKind.RequireUnitAbo, ComponentClass.RedBloodCells, 100, allowedAbo: "O"),
            Example("CMVNEG-RBC", "CMV-negative red cells", SpecialRequirementCategory.UnitTyping,
                SpecialRequirementEnforcementKind.RequireUnitTestNegative, ComponentClass.RedBloodCells, 110, "CMVNEG", unitTest: "CMV"),
            Example("HBSNEG-RBC", "HbS-negative red cells", SpecialRequirementCategory.UnitTyping,
                SpecialRequirementEnforcementKind.RequireUnitTestNegative, ComponentClass.RedBloodCells, 120, unitTest: "HBS"),
            Example("IRRAD-RBC", "Irradiated red cells", SpecialRequirementCategory.UnitModification,
                SpecialRequirementEnforcementKind.RequireProductAttribute, ComponentClass.RedBloodCells, 130, "IRRAD"),
            Example("IRRAD-PLT", "Irradiated platelets", SpecialRequirementCategory.UnitModification,
                SpecialRequirementEnforcementKind.RequireProductAttribute, ComponentClass.Platelets, 140, "IRRAD"),
            Example("CALL-TSMD", "Call the transfusion service physician", SpecialRequirementCategory.Informational,
                SpecialRequirementEnforcementKind.Informational, null, 150,
                instruction: "Call the transfusion service physician before issuing products to this patient."),
        };

        var existing = await context.SpecialRequirementDefinitions.Select(d => d.Code).ToListAsync(ct);
        var missing = examples.Where(e => !existing.Contains(e.Code)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        context.SpecialRequirementDefinitions.AddRange(missing);
        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedBloodAttributeDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.BloodAttributeDefinitions.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;

        BloodAttributeDefinition Attr(string code, string name, string antibody, bool significant, int sort) => new()
        {
            Code = code,
            Name = name,
            AntibodyName = antibody,
            IsClinicallySignificant = significant,
            SortOrder = sort,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1
        };

        context.BloodAttributeDefinitions.AddRange(
            Attr("K", "Kell", "anti-K", true, 1),
            Attr("E", "Rh E", "anti-E", true, 2),
            Attr("C", "Rh C", "anti-C", true, 3),
            Attr("c", "Rh c", "anti-c", true, 4),
            Attr("FYA", "Duffy a", "anti-Fya", true, 5),
            Attr("JKA", "Kidd a", "anti-Jka", true, 6),
            Attr("JKB", "Kidd b", "anti-Jkb", true, 7),
            Attr("M", "MNS M", "anti-M", false, 8),
            Attr("N", "MNS N", "anti-N", false, 9));

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedSpecimenTypeDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SpecimenTypeDefinitions.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;

        SpecimenTypeDefinition Type(
            string code,
            string description,
            string expirationCode,
            int sort,
            params string[] excludedTests) => new()
        {
            Code = code,
            Description = description,
            ExpirationCode = expirationCode,
            ExpirationMode = SpecimenExpirationMode.ExactTime,
            ExcludedTestCodesJson = SpecimenTypeExcludedTests.Serialize(excludedTests),
            SortOrder = sort,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1
        };

        context.SpecimenTypeDefinitions.AddRange(
            Type("EDTA", "EDTA Whole Blood", "7D", 1),
            Type("SERUM", "Serum", "3D", 2, "XM"));

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedSubtestDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.SubtestDefinitions.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var choicesJson = SubtestChoiceDefinitions.ToJson(SubtestChoiceDefinitions.DefaultGradedReaction());

        SubtestDefinition Sub(string code, string name, bool required = true) => new()
        {
            Code = code,
            Name = name,
            ResultType = SubtestResultType.GradedReaction,
            ChoicesJson = choicesJson,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1
        };

        context.SubtestDefinitions.AddRange(
            Sub(AboRhPanelSubtestCodes.AntiA, "Anti-A"),
            Sub(AboRhPanelSubtestCodes.AntiB, "Anti-B"),
            Sub(AboRhPanelSubtestCodes.AntiD, "Anti-D"),
            Sub(AboRhPanelSubtestCodes.ACells, "A cells"),
            Sub(AboRhPanelSubtestCodes.BCells, "B cells"),
            Sub(AboRhPanelSubtestCodes.Control, "Control"),
            Sub(AboRhPanelSubtestCodes.WeakD, "Weak-D"),
            Sub("IS", "Immediate spin"),
            Sub("37C", "37°C"),
            Sub("AHG", "AHG"),
            Sub("CC", "Check cells", required: false),
            Sub("PEG", "PEG", required: false),
            Sub("ENZ", "Enzyme", required: false),
            Sub("Cell1", "Screening cell 1"),
            Sub("Cell2", "Screening cell 2"),
            Sub("Cell3", "Screening cell 3"));

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedPhaseDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.PhaseDefinitions.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;
        context.PhaseDefinitions.AddRange(
            Phase("IS", "Immediate spin", 1),
            Phase("37C", "37°C", 2),
            Phase("AHG", "AHG", 3),
            Phase("CC", "Check cells", 4, includeInInterpretation: false, isCheckCell: true, validates: "AHG"));
        await context.SaveChangesAsync(ct);

        PhaseDefinition Phase(string code, string name, int sort, bool includeInInterpretation = true,
            bool isCheckCell = false, string? validates = null) => new()
            {
                Code = code,
                Name = name,
                SortOrder = sort,
                IncludeInInterpretation = includeInInterpretation,
                IsCheckCell = isCheckCell,
                ValidatesPhaseCode = validates,
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            };
    }

    private static async Task EnsureCrossmatchSubtestsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var choicesJson = SubtestChoiceDefinitions.ToJson(SubtestChoiceDefinitions.DefaultGradedReaction());
        var needed = new (string Code, string Name)[]
        {
            ("IS", "Immediate spin"),
            ("37C", "37°C"),
            ("AHG", "AHG"),
            ("CC", "Check cells"),
            ("PEG", "PEG"),
            ("ENZ", "Enzyme")
        };

        var changed = false;
        foreach (var (code, name) in needed)
        {
            if (await context.SubtestDefinitions.AnyAsync(s => s.Code == code, ct))
            {
                continue;
            }

            context.SubtestDefinitions.Add(new SubtestDefinition
            {
                Code = code,
                Name = name,
                ResultType = SubtestResultType.GradedReaction,
                ChoicesJson = choicesJson,
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Seeds active <see cref="TestDefinition"/>s for the test codes the clinical workflows
    /// already use, so result-entry catalog validation is non-breaking on existing data.
    /// </summary>
    private static async Task SeedTestDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.TestDefinitions.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;

        TestDefinition Def(string code, string name, TestCategory category, ResultValueType valueType,
            bool aboRh = false, bool antibody = false, bool compatibility = false, string? allowed = null, bool billable = false, string? charge = null)
            => new()
            {
                Code = code,
                Name = name,
                Category = category,
                ResultValueType = valueType,
                AllowedResultValues = allowed,
                VerificationRequired = true,
                ContributesToAboRhHistory = aboRh,
                ContributesToAntibodyHistory = antibody,
                ContributesToCompatibility = compatibility,
                Billable = billable,
                ChargeCodeMapping = charge,
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            };

        var aboRh = Def("ABORH", "ABO/Rh Type", TestCategory.AboRh, ResultValueType.AboRh, aboRh: true, compatibility: true, billable: true, charge: "BB-ABORH");
        aboRh.PanelSubtestsJson = PanelSubtestAssignments.ToJson(PanelSubtestDefinitions.DefaultAboRh()
            .Select(s => new PanelSubtestAssignment(s.Code, s.Required, s.SortOrder))
            .ToList());
        aboRh.InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(InterpretationLogicDefinitions.DefaultAboRhLogic());

        var aboRhRetype = Def("ABORH-RETYPE", "ABO/Rh Retype", TestCategory.AboRhRetype, ResultValueType.AboRh);
        aboRhRetype.PanelSubtestsJson = AboRhRetypePanelJson();
        aboRhRetype.InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(InterpretationLogicDefinitions.DefaultAboRhRetypeLogic());

        var xm = Def("XM", "Crossmatch", TestCategory.Crossmatch, ResultValueType.Crossmatch, compatibility: true, allowed: "Compatible\nIncompatible", billable: true, charge: "BB-XM");
        xm.PanelSubtestsJson = DefaultCrossmatchPanelJson();

        var cxm = Def("CXM", "Complex Crossmatch", TestCategory.Crossmatch, ResultValueType.ComplexCrossmatch, compatibility: true, allowed: "Compatible\nIncompatible", billable: true, charge: "BB-XM");
        cxm.PanelSubtestsJson = DefaultComplexCrossmatchPanelJson();

        context.TestDefinitions.AddRange(
            aboRh,
            aboRhRetype,
            CreateAntibodyScreenDefinition(now),
            Def("ABID", "Antibody Identification", TestCategory.AntibodyIdentification, ResultValueType.FreeText, antibody: true, compatibility: true),
            xm,
            cxm,
            Def("DAT", "Direct Antiglobulin Test", TestCategory.DirectAntiglobulinTest, ResultValueType.Coded, allowed: "Negative\nPositive"));

        await context.SaveChangesAsync(ct);
    }

    private static string AboRhRetypePanelJson() =>
        PanelSubtestAssignments.ToJson(PanelSubtestDefinitions.DefaultAboRhRetype()
            .Select(s => new PanelSubtestAssignment(s.Code, s.Required, s.SortOrder))
            .ToList())!;

    /// <summary>
    /// Product ABO/Rh retype is a front-type-only catalog test. Seeded separately so
    /// existing databases that already have TestDefinitions still receive it.
    /// </summary>
    private static async Task EnsureAboRhRetypeTestAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.TestDefinitions.AnyAsync(t => t.Code == AboRhRetypeRule.TestCode, ct))
        {
            return;
        }

        context.TestDefinitions.Add(new TestDefinition
        {
            Code = AboRhRetypeRule.TestCode,
            Name = "ABO/Rh Retype",
            Category = TestCategory.AboRhRetype,
            ResultValueType = ResultValueType.AboRh,
            PanelSubtestsJson = AboRhRetypePanelJson(),
            InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(InterpretationLogicDefinitions.DefaultAboRhRetypeLogic()),
            VerificationRequired = false,
            ContributesToAboRhHistory = false,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = DateTime.UtcNow,
            Version = 1
        });

        await context.SaveChangesAsync(ct);
    }

    private static string AboRhRetypePositivePanelJson() =>
        PanelSubtestAssignments.ToJson(PanelSubtestDefinitions.DefaultAboRhRetypePositive()
            .Select(s => new PanelSubtestAssignment(s.Code, s.Required, s.SortOrder))
            .ToList())!;

    private static string AboRhRetypeNegativePanelJson() =>
        PanelSubtestAssignments.ToJson(PanelSubtestDefinitions.DefaultAboRhRetypeNegative()
            .Select(s => new PanelSubtestAssignment(s.Code, s.Required, s.SortOrder))
            .ToList())!;

    /// <summary>
    /// Distinct Rh+ / Rh− product retype catalog tests so product settings can
    /// reference Test setup rows independently of the legacy ABORH-RETYPE code.
    /// </summary>
    private static async Task EnsureRhRetypeTestsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var changed = false;
        if (!await context.TestDefinitions.AnyAsync(t => t.Code == ProductRetypeAssignment.RhPositiveTestCode, ct))
        {
            context.TestDefinitions.Add(new TestDefinition
            {
                Code = ProductRetypeAssignment.RhPositiveTestCode,
                Name = "Rh+ Retype",
                Category = TestCategory.AboRhRetype,
                ResultValueType = ResultValueType.AboRh,
                PanelSubtestsJson = AboRhRetypePositivePanelJson(),
                InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(InterpretationLogicDefinitions.DefaultAboRhRetypeLogic()),
                VerificationRequired = false,
                ContributesToAboRhHistory = false,
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = DateTime.UtcNow,
                Version = 1
            });
            changed = true;
        }

        if (!await context.TestDefinitions.AnyAsync(t => t.Code == ProductRetypeAssignment.RhNegativeTestCode, ct))
        {
            context.TestDefinitions.Add(new TestDefinition
            {
                Code = ProductRetypeAssignment.RhNegativeTestCode,
                Name = "Rh− Retype",
                Category = TestCategory.AboRhRetype,
                ResultValueType = ResultValueType.AboRh,
                PanelSubtestsJson = AboRhRetypeNegativePanelJson(),
                InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(InterpretationLogicDefinitions.DefaultAboRhRetypeLogic()),
                VerificationRequired = false,
                ContributesToAboRhHistory = false,
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = DateTime.UtcNow,
                Version = 1
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Point every retype-required product at the seeded Rh+ / Rh− catalog tests.
    /// </summary>
    private static async Task EnsureProductRetypeTestAssignmentsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var pos = await context.TestDefinitions.FirstOrDefaultAsync(t => t.Code == ProductRetypeAssignment.RhPositiveTestCode, ct);
        var neg = await context.TestDefinitions.FirstOrDefaultAsync(t => t.Code == ProductRetypeAssignment.RhNegativeTestCode, ct);
        if (pos is null || neg is null)
        {
            return;
        }

        var products = await context.ProductTypes.Where(p => p.RequiresRetype).ToListAsync(ct);
        var changed = false;
        foreach (var product in products)
        {
            if (product.RhPositiveRetypeTestId != pos.Id)
            {
                product.RhPositiveRetypeTestId = pos.Id;
                changed = true;
            }

            if (product.RhNegativeRetypeTestId != neg.Id)
            {
                product.RhNegativeRetypeTestId = neg.Id;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static string DefaultCrossmatchPanelJson() =>
        PanelSubtestAssignments.ToJson([
            new PanelSubtestAssignment("IS", true, 1),
            new PanelSubtestAssignment("37C", true, 2),
            new PanelSubtestAssignment("AHG", true, 3),
            new PanelSubtestAssignment("CC", false, 4)
        ])!;

    private static string DefaultComplexCrossmatchPanelJson() =>
        PanelSubtestAssignments.ToJson([
            new PanelSubtestAssignment("IS", true, 1),
            new PanelSubtestAssignment("37C", true, 2),
            new PanelSubtestAssignment("AHG", true, 3),
            new PanelSubtestAssignment("PEG", false, 4),
            new PanelSubtestAssignment("ENZ", false, 5),
            new PanelSubtestAssignment("CC", false, 6)
        ])!;

    private static readonly string[] AntibodyScreenCells = ["Cell1", "Cell2", "Cell3"];
    private static readonly string[] AntibodyScreenPhases = ["IS", "37C", "AHG", "CC"];
    private static readonly string[] AntibodyScreenInterpretivePhases = ["IS", "37C", "AHG"];

    private static TestDefinition CreateAntibodyScreenDefinition(DateTime now)
    {
        return new TestDefinition
        {
            Code = "ABSC",
            Name = "Antibody Screen",
            Category = TestCategory.AntibodyScreen,
            ResultValueType = ResultValueType.Subtest,
            VerificationRequired = true,
            ContributesToAntibodyHistory = true,
            ContributesToCompatibility = true,
            Billable = true,
            ChargeCodeMapping = "BB-SCREEN",
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1,
            PanelSubtestsJson = DefaultAntibodyScreenPanelJson(),
            InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(
                InterpretationLogicDefinitions.DefaultAntibodyScreenLogic(
                    AntibodyScreenCells, AntibodyScreenInterpretivePhases))
        };
    }

    private static string DefaultAntibodyScreenPanelJson() =>
        PanelSubtestAssignments.ToJson(
            AntibodyScreenCells.Select((code, i) =>
                new PanelSubtestAssignment(code, true, i + 1, AntibodyScreenPhases)).ToList())!;

    /// <summary>
    /// Databases seeded before the forward-type fix hold ABO/Rh logic tables that expect
    /// group A to be anti-A negative / anti-B positive. That blocks correct A and B typings
    /// and would let reactions be interpreted as the wrong group, so it is corrected in place.
    /// </summary>
    private static async Task RepairAboRhForwardTypeLogicAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var defs = await context.TestDefinitions
            .Where(t => t.InterpretationLogicJson != null && t.InterpretationLogicJson != "")
            .ToListAsync(ct);
        var changed = false;
        foreach (var def in defs)
        {
            var repaired = InterpretationLogicDefinitions.RepairSwappedForwardType(
                InterpretationLogicDefinitions.Parse(def.InterpretationLogicJson), out var defChanged);
            if (defChanged)
            {
                def.InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(repaired);
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureAbscPanelAsync(BloodBankDbContext context, CancellationToken ct)
    {
        await EnsureAntibodyScreenSubtestsAsync(context, ct);
        await EnsurePhaseDefinitionsAsync(context, ct);

        var now = DateTime.UtcNow;
        var absc = await context.TestDefinitions.FirstOrDefaultAsync(t => t.Code == "ABSC", ct);
        if (absc is null)
        {
            context.TestDefinitions.Add(CreateAntibodyScreenDefinition(now));
            await context.SaveChangesAsync(ct);
            return;
        }

        var assignments = PanelSubtestAssignments.Parse(absc.PanelSubtestsJson);
        var alreadyPhased = assignments.Any(a => a.PhaseCodes is { Count: > 0 });
        if (absc.ResultValueType == ResultValueType.Subtest && alreadyPhased
            && !string.IsNullOrWhiteSpace(absc.InterpretationLogicJson))
        {
            return;
        }

        absc.ResultValueType = ResultValueType.Subtest;
        absc.AllowedResultValues = null;
        absc.PanelSubtestsJson = DefaultAntibodyScreenPanelJson();
        absc.InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(
            InterpretationLogicDefinitions.DefaultAntibodyScreenLogic(
                AntibodyScreenCells, AntibodyScreenInterpretivePhases));
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureAntibodyScreenSubtestsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var choicesJson = SubtestChoiceDefinitions.ToJson(SubtestChoiceDefinitions.DefaultGradedReaction());
        var needed = new (string Code, string Name)[]
        {
            ("Cell1", "Screening cell 1"),
            ("Cell2", "Screening cell 2"),
            ("Cell3", "Screening cell 3")
        };

        var changed = false;
        foreach (var (code, name) in needed)
        {
            if (await context.SubtestDefinitions.AnyAsync(s => s.Code == code, ct))
            {
                continue;
            }

            context.SubtestDefinitions.Add(new SubtestDefinition
            {
                Code = code,
                Name = name,
                ResultType = SubtestResultType.GradedReaction,
                ChoicesJson = choicesJson,
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsurePhaseDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var needed = new (string Code, string Name, int Sort, bool Interp, bool Check, string? Validates)[]
        {
            ("IS", "Immediate spin", 1, true, false, null),
            ("37C", "37°C", 2, true, false, null),
            ("AHG", "AHG", 3, true, false, null),
            ("CC", "Check cells", 4, false, true, "AHG")
        };

        var changed = false;
        foreach (var (code, name, sort, interp, check, validates) in needed)
        {
            if (await context.PhaseDefinitions.AnyAsync(p => p.Code == code, ct))
            {
                continue;
            }

            context.PhaseDefinitions.Add(new PhaseDefinition
            {
                Code = code,
                Name = name,
                SortOrder = sort,
                IncludeInInterpretation = interp,
                IsCheckCell = check,
                ValidatesPhaseCode = validates,
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// Migrates legacy coded XM to Crossmatch result type with cell panel, and ensures CXM exists.
    /// </summary>
    private static async Task EnsureCrossmatchTestsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        await EnsureCrossmatchSubtestsAsync(context, ct);
        await EnsureCxmChargeRuleAsync(context, ct);
        await EnsureExmBillingAsync(context, ct);

        var now = DateTime.UtcNow;
        var changed = false;

        var xm = await context.TestDefinitions.FirstOrDefaultAsync(t => t.Code == "XM", ct);
        if (xm is not null)
        {
            if (xm.ResultValueType != ResultValueType.Crossmatch)
            {
                xm.ResultValueType = ResultValueType.Crossmatch;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(xm.AllowedResultValues))
            {
                xm.AllowedResultValues = "Compatible\nIncompatible";
                changed = true;
            }

            if (PanelSubtestAssignments.Parse(xm.PanelSubtestsJson).Count == 0)
            {
                xm.PanelSubtestsJson = DefaultCrossmatchPanelJson();
                changed = true;
            }
        }

        if (!await context.TestDefinitions.AnyAsync(t => t.Code == "CXM", ct))
        {
            context.TestDefinitions.Add(new TestDefinition
            {
                Code = "CXM",
                Name = "Complex Crossmatch",
                Category = TestCategory.Crossmatch,
                ResultValueType = ResultValueType.ComplexCrossmatch,
                AllowedResultValues = "Compatible\nIncompatible",
                PanelSubtestsJson = DefaultComplexCrossmatchPanelJson(),
                VerificationRequired = true,
                ContributesToCompatibility = true,
                Billable = true,
                ChargeCodeMapping = "BB-XM",
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            });
            changed = true;
        }

        if (!await context.TestDefinitions.AnyAsync(t => t.Code == "EXM", ct))
        {
            context.TestDefinitions.Add(new TestDefinition
            {
                Code = "EXM",
                Name = "Electronic Crossmatch",
                Category = TestCategory.Crossmatch,
                ResultValueType = ResultValueType.Crossmatch,
                AllowedResultValues = "Compatible\nIncompatible",
                PanelSubtestsJson = DefaultCrossmatchPanelJson(),
                VerificationRequired = true,
                ContributesToCompatibility = true,
                Billable = true,
                ChargeCodeMapping = "BB-XM",
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            });
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(ct);
        }
    }

    private static async Task EnsureCrossmatchSettingsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.CrossmatchSettings.AnyAsync(ct))
        {
            return;
        }

        var row = CrossmatchSettings.CreateDefault();
        row.EffectiveUtc = DateTime.UtcNow;
        context.CrossmatchSettings.Add(row);
        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureAgtypeTestAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.TestDefinitions.AnyAsync(t => t.Code == "AGTYPE", ct))
        {
            return;
        }

        var attrs = await context.BloodAttributeDefinitions
            .Where(d => d.IsActive && (d.Code == "K" || d.Code == "FYA"))
            .OrderBy(d => d.SortOrder)
            .ToListAsync(ct);
        if (attrs.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var scope = BloodAttributeScope.Serialize(attrs.Select(a => new BloodAttributeScopeEntry(a.Code)));

        context.TestDefinitions.Add(new TestDefinition
        {
            Code = "AGTYPE",
            Name = "Antigen Typing Panel",
            Category = TestCategory.AntigenTyping,
            ResultValueType = ResultValueType.BloodAttribute,
            BloodAttributeScopeJson = scope,
            BloodAttributeScopeKind = BloodAttributeKind.Antigen,
            VerificationRequired = true,
            ContributesToCompatibility = true,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1
        });

        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Antigen typing performed on a unit assigned to a patient. Verification writes
    /// unit attributes. Billing is the UAGTYPE action charge, not a second test charge.
    /// </summary>
    private static async Task EnsureUnitAntigenTypingTestAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.TestDefinitions.AnyAsync(t => t.Code == "UAGTYPE", ct))
        {
            return;
        }

        var attrs = await context.BloodAttributeDefinitions
            .Where(d => d.IsActive)
            .OrderBy(d => d.SortOrder)
            .ToListAsync(ct);
        if (attrs.Count == 0)
        {
            return;
        }

        var scope = BloodAttributeScope.Serialize(attrs.Select(a => new BloodAttributeScopeEntry(a.Code)));
        context.TestDefinitions.Add(new TestDefinition
        {
            Code = "UAGTYPE",
            Name = "Unit Antigen Typing",
            Category = TestCategory.AntigenTyping,
            ResultValueType = ResultValueType.BloodAttribute,
            BloodAttributeScopeJson = scope,
            BloodAttributeScopeKind = BloodAttributeKind.Antigen,
            ContributesToUnitBloodAttributes = true,
            VerificationRequired = true,
            ContributesToCompatibility = true,
            Billable = false,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = DateTime.UtcNow,
            Version = 1
        });

        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Weak D is a standalone reflex test as well as an ABORH panel subtest. The test
    /// definition is required for the seeded Weak D rule to have something to order.
    /// </summary>
    private static async Task EnsureWeakDTestAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.TestDefinitions.AnyAsync(t => t.Code == "WEAKD", ct))
        {
            return;
        }

        context.TestDefinitions.Add(new TestDefinition
        {
            Code = "WEAKD",
            Name = "Weak D Test",
            Category = TestCategory.AboRh,
            ResultValueType = ResultValueType.Coded,
            AllowedResultValues = "Negative\nPositive",
            VerificationRequired = true,
            ContributesToCompatibility = true,
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = DateTime.UtcNow,
            Version = 1
        });

        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Seeds the two reference rules as inactive drafts. They demonstrate both levels of the
    /// engine and are visible in the admin UI, but a site must review and activate them
    /// before they affect any clinical workflow.
    /// </summary>
    private static async Task SeedRuleDefinitionsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.RuleDefinitions.AnyAsync(ct))
        {
            return;
        }

        context.RuleDefinitions.AddRange(
            new RuleDefinition
            {
                Code = "NEO-TYPE-AND-SCREEN",
                Name = "Neonatal type and screen",
                Description =
                    "A patient under one day old receives the neonatal type and screen instead of the standard one.",
                Level = RuleLevel.Order,
                Priority = 100,
                ConditionExpression = "patient.ageDays < 1 AND order.hasTest('TNS')",
                ActionExpression = "cancelTest('TNS'); addTest('TSNEO')",
                IsActive = false,
                IsDraft = true,
                Version = 1
            },
            new RuleDefinition
            {
                Code = "ABORH-RHNEG-WEAKD",
                Name = "Weak D on an Rh negative type",
                Description = "An Rh(D) negative ABO/Rh interpretation reflexes a Weak D test.",
                Level = RuleLevel.Test,
                Priority = 100,
                ConditionExpression =
                    "test.code = 'ABORH' AND test.interpretation IN ('A Negative','B Negative','O Negative','AB Negative')",
                ActionExpression = "addTest('WEAKD')",
                IsActive = false,
                IsDraft = true,
                Version = 1
            });

        await context.SaveChangesAsync(ct);
    }

    private static async Task MigrateExistingTestPanelConfigAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (!await context.SubtestDefinitions.AnyAsync(ct))
        {
            return;
        }

        var aboRh = await context.TestDefinitions.FirstOrDefaultAsync(t => t.Code == "ABORH", ct);
        if (aboRh is null)
        {
            return;
        }

        var assignments = PanelSubtestAssignments.Parse(aboRh.PanelSubtestsJson);
        if (assignments.Count == 0)
        {
            aboRh.PanelSubtestsJson = PanelSubtestAssignments.ToJson(PanelSubtestDefinitions.DefaultAboRh()
                .Select(s => new PanelSubtestAssignment(s.Code, s.Required, s.SortOrder))
                .ToList());
        }

        if (string.IsNullOrWhiteSpace(aboRh.InterpretationLogicJson))
        {
            aboRh.InterpretationLogicJson = InterpretationLogicDefinitions.ToJson(
                InterpretationLogicDefinitions.DefaultAboRhLogic());
        }

        await context.SaveChangesAsync(ct);
    }

    /// <summary>The starting critical list (OCD-100). The facility edits it from there.</summary>
    private static async Task SeedCriticalResultsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.CriticalResultDefinitions.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;
        context.CriticalResultDefinitions.AddRange(
            new CriticalResultDefinition { Name = "Positive antibody screen", Kind = CriticalRuleKind.ResultEquals, TestCode = "ABSC", ResultText = "Positive", AppliesFromUtc = now },
            new CriticalResultDefinition { Name = "Positive DAT", Kind = CriticalRuleKind.ResultEquals, TestCode = "DAT", ResultText = "Positive", AppliesFromUtc = now },
            new CriticalResultDefinition { Name = "Incompatible crossmatch", Kind = CriticalRuleKind.IncompatibleCrossmatch, AppliesFromUtc = now },
            new CriticalResultDefinition { Name = "ABO/Rh discrepancy", Kind = CriticalRuleKind.AboRhDiscrepancy, AppliesFromUtc = now });
        await context.SaveChangesAsync(ct);
    }

    /// <summary>Two example sets. They stay off until the facility reviews what is in them.</summary>
    private static async Task SeedOrderSetsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.OrderSets.AnyAsync(ct))
        {
            return;
        }

        context.OrderSets.AddRange(
            new OrderSet { Name = "Pre-op type and screen", Priority = OrderPriority.PreOp, TestCodes = "ABORH,ABSC", IsActive = false },
            new OrderSet { Name = "Transfusion reaction workup", Priority = OrderPriority.Stat, TestCodes = "ABORH,DAT,ABSC", IsActive = false });
        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedTestGroupersAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.TestGroupers.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;
        context.TestGroupers.Add(new TestGrouper
        {
            Code = "TNS",
            Name = "Type and Screen",
            MemberTestsJson = TestGrouperMembers.ToJson([
                new TestGrouperMember("ABORH", 1),
                new TestGrouperMember("ABSC", 2)
            ]),
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1
        });

        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Starter Test Groups for the transfusion reaction workup (OCD-059): repeat ABO/Rh and DAT on the
    /// pre-transfusion specimen; repeat ABO/Rh, DAT, and antibody screen on the post-transfusion specimen. Examples
    /// the facility edits in Test Groups, added once by code.
    /// </summary>
    private static async Task EnsureReactionWorkupGroupersAsync(BloodBankDbContext context, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var groups = new[]
        {
            (Code: ReactionWorkupSettings.DefaultPreTransfusionGroupCode, Name: "Reaction workup - pre-transfusion",
                Members: new[] { "ABORH", "DAT" }),
            (Code: ReactionWorkupSettings.DefaultPostTransfusionGroupCode, Name: "Reaction workup - post-transfusion",
                Members: new[] { "ABORH", "DAT", "ABSC" })
        };
        foreach (var g in groups)
        {
            if (await context.TestGroupers.AnyAsync(x => x.Code == g.Code, ct))
            {
                continue;
            }

            context.TestGroupers.Add(new TestGrouper
            {
                Code = g.Code,
                Name = g.Name,
                MemberTestsJson = TestGrouperMembers.ToJson(g.Members.Select((code, i) => new TestGrouperMember(code, i + 1)).ToList()),
                IsActive = true,
                IsDraft = false,
                EffectiveUtc = now,
                Version = 1
            });
        }

        await context.SaveChangesAsync(ct);
    }

    private static async Task EnsureReactionWorkupSettingsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.ReactionWorkupSettings.AnyAsync(ct))
        {
            return;
        }

        var row = ReactionWorkupSettings.CreateDefault();
        row.EffectiveUtc = DateTime.UtcNow;
        context.ReactionWorkupSettings.Add(row);
        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedReflexRulesAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.ReflexRules.AnyAsync(ct))
        {
            return;
        }

        var now = DateTime.UtcNow;
        context.ReflexRules.Add(new ReflexRule
        {
            Code = "ABSC-POS-ABID",
            Name = "Positive antibody screen reflexes antibody identification",
            TriggerTestCode = "ABSC",
            TriggerResultValue = "Positive",
            ReflexTestCode = "ABID",
            IsActive = true,
            IsDraft = false,
            EffectiveUtc = now,
            Version = 1
        });

        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedLocationsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        await AddMissingByCodeAsync(
            context,
            context.InventoryLocations,
            (InventoryLocation l) => l.Code,
            [
                SeedStorageLocation("FRIDGE-1", "Main Blood Bank Refrigerator", LocationType.Refrigerator),
                SeedStorageLocation("FREEZER-1", "Plasma Freezer", LocationType.Freezer),
                SeedStorageLocation("ISSUE", "Issue Window", LocationType.Issue),
                SeedStorageLocation("PLT-1", "Platelet Incubator", LocationType.PlateletIncubator),
                SeedStorageLocation("OR-FRIDGE", "OR Satellite Refrigerator", LocationType.SatelliteRefrigerator)
            ],
            ct);
    }

    private static InventoryLocation SeedStorageLocation(string code, string name, LocationType type)
    {
        var location = new InventoryLocation { Code = code, Name = name, LocationType = type, IsActive = true };
        InventoryLocationPolicyRule.ApplyTypeDefaults(location);
        return location;
    }

    private static async Task SeedOrderingLocationsAsync(BloodBankDbContext context, CancellationToken ct)
    {
        await AddMissingByCodeAsync(
            context,
            context.OrderingLocations,
            (OrderingLocation l) => l.Code,
            [
                new OrderingLocation { Code = "OR", Name = "Operating Room", Department = "Surgery", IsActive = true },
                new OrderingLocation { Code = "ICU", Name = "Intensive Care Unit", Department = "Critical Care", IsActive = true },
                new OrderingLocation { Code = "ED", Name = "Emergency Department", Department = "Emergency", IsActive = true },
                new OrderingLocation { Code = "OPLAB", Name = "Outpatient Lab", Department = "Laboratory", IsActive = true },
                new OrderingLocation { Code = "LEGACY", Name = "Legacy Ordering Location", IsActive = true }
            ],
            ct);
    }

    private static async Task SeedBloodSuppliersAsync(BloodBankDbContext context, CancellationToken ct)
    {
        await AddMissingByCodeAsync(
            context,
            context.BloodSuppliers,
            (BloodSupplier s) => s.Code,
            [
                new BloodSupplier
                {
                    Code = "ARC",
                    Name = "American Red Cross",
                    Registration = "FDA-1234567",
                    Address = "National blood supplier",
                    IsActive = true
                }
            ],
            ct);
    }

    private static async Task SeedOrderingProvidersAsync(BloodBankDbContext context, CancellationToken ct)
    {
        await AddMissingByCodeAsync(
            context,
            context.OrderingProviders,
            (OrderingProvider p) => p.ProviderId,
            [
                new OrderingProvider { ProviderId = "PROV-SMITH", Name = "Dr. Jane Smith", Specialty = "Surgery", Location = "OR", IsActive = true, SourceSystem = "Seed" },
                new OrderingProvider { ProviderId = "PROV-JONES", Name = "Dr. Robert Jones", Specialty = "Hematology", IsActive = true, SourceSystem = "Seed" },
                new OrderingProvider { ProviderId = "PROV-LEE", Name = "Dr. Amy Lee", Location = "ED", IsActive = true, SourceSystem = "Seed" }
            ],
            ct);
    }

    private static async Task AddMissingByCodeAsync<TEntity>(
        BloodBankDbContext context,
        DbSet<TEntity> set,
        Expression<Func<TEntity, string>> codeSelector,
        IReadOnlyList<TEntity> required,
        CancellationToken ct)
        where TEntity : class
    {
        var existingCodes = await set
            .Select(codeSelector)
            .ToListAsync(ct);

        var codeFunc = codeSelector.Compile();
        var existing = existingCodes.ToHashSet(StringComparer.Ordinal);
        var missing = required.Where(e => !existing.Contains(codeFunc(e))).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        set.AddRange(missing);
        await context.SaveChangesAsync(ct);
    }

    private static async Task SeedDemoClinicalDataAsync(BloodBankDbContext context, CancellationToken ct)
    {
        if (await context.Patients.AnyAsync(ct))
        {
            return;
        }

        var rbc = await context.ProductTypes.FirstAsync(t => t.ProductCode == "RBC-LR", ct);
        var plt = await context.ProductTypes.FirstAsync(t => t.ProductCode == "PLT-A", ct);
        var orLoc = await context.OrderingLocations.FirstAsync(l => l.Code == "OR", ct);
        var edLoc = await context.OrderingLocations.FirstAsync(l => l.Code == "ED", ct);
        var smith = await context.OrderingProviders.FirstOrDefaultAsync(p => p.ProviderId == "PROV-SMITH", ct);
        var lee = await context.OrderingProviders.FirstOrDefaultAsync(p => p.ProviderId == "PROV-LEE", ct);
        var fridge = await context.InventoryLocations.FirstAsync(l => l.Code == "FRIDGE-1", ct);
        var now = DateTime.UtcNow;

        var patient = new Patient
        {
            MedicalRecordNumber = "MRN0001",
            LastName = "Demo",
            FirstName = "Patricia",
            DateOfBirth = new DateOnly(1980, 4, 12),
            Sex = Sex.Female,
            Status = PatientStatus.Active
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync(ct);

        var activeVisit = new Encounter
        {
            PatientId = patient.Id,
            VisitNumber = "VIS-2026-001",
            EncounterType = EncounterType.Inpatient,
            Status = EncounterStatus.Active,
            AdmitUtc = now.AddDays(-2),
            CurrentLocation = "4W Med/Surg",
            AdmissionLocation = "ED",
            AttendingProviderId = smith?.Id,
            AttendingProvider = smith?.Name ?? "Dr. Smith"
        };
        var priorVisit = new Encounter
        {
            PatientId = patient.Id,
            VisitNumber = "VIS-2025-882",
            EncounterType = EncounterType.Outpatient,
            Status = EncounterStatus.Discharged,
            AdmitUtc = now.AddMonths(-3),
            DischargeUtc = now.AddMonths(-3).AddHours(6),
            CurrentLocation = "Outpatient Clinic"
        };
        context.Encounters.AddRange(activeVisit, priorVisit);
        await context.SaveChangesAsync(ct);

        var specimen = new Specimen
        {
            AccessionNumber = "ACC0001",
            PatientId = patient.Id,
            EncounterId = activeVisit.Id,
            SpecimenType = "EDTA",
            Barcode = "SPC-ACC0001",
            CollectedUtc = now.AddHours(-2),
            ReceivedUtc = now.AddHours(-1),
            // The demo patient is transfused, so the policy window runs from collection, as accession would compute it.
            ExpiresUtc = SpecimenValidityPolicy.ComputeExpiresUtc(now.AddHours(-2), alloimmunizationRisk: true),
            Status = SpecimenStatus.Accepted
        };
        context.Specimens.Add(specimen);
        await context.SaveChangesAsync(ct);

        var tsOrder = new Order
        {
            OrderNumber = "ORD0001",
            PatientId = patient.Id,
            EncounterId = activeVisit.Id,
            OrderingLocationId = orLoc.Id,
            OrderCategory = OrderCategory.Test,
            OrderName = "Type and Screen",
            OrderType = OrderType.TypeAndScreen,
            TestCode = "TNS",
            Priority = OrderPriority.Routine,
            Status = OrderStatus.InProcess,
            Source = OrderSource.Manual,
            OrderingProviderId = smith?.Id,
            OrderingProvider = smith?.Name,
            OrderedUtc = now.AddHours(-2),
            ResultStatus = ResultStatus.Pending
        };
        var xmOrder = new Order
        {
            OrderNumber = "ORD0002",
            PatientId = patient.Id,
            EncounterId = activeVisit.Id,
            OrderingLocationId = orLoc.Id,
            OrderCategory = OrderCategory.Test,
            OrderName = "Crossmatch",
            OrderType = OrderType.Crossmatch,
            TestCode = "XM",
            Priority = OrderPriority.Stat,
            Status = OrderStatus.New,
            Source = OrderSource.Manual,
            OrderingProviderId = smith?.Id,
            OrderingProvider = smith?.Name,
            OrderedUtc = now.AddHours(-1)
        };
        var rbcOrder = new Order
        {
            OrderNumber = "ORD0003",
            PatientId = patient.Id,
            EncounterId = activeVisit.Id,
            OrderingLocationId = edLoc.Id,
            OrderCategory = OrderCategory.Product,
            OrderName = "Red Blood Cells",
            OrderType = OrderType.Other,
            ProductTypeId = rbc.Id,
            Priority = OrderPriority.Urgent,
            Status = OrderStatus.New,
            Source = OrderSource.Manual,
            OrderingProviderId = lee?.Id,
            OrderingProvider = lee?.Name,
            OrderedUtc = now.AddMinutes(-45),
            FulfillmentStatus = FulfillmentStatus.Ordered
        };
        var pltOrder = new Order
        {
            OrderNumber = "ORD0004",
            PatientId = patient.Id,
            EncounterId = priorVisit.Id,
            OrderingLocationId = orLoc.Id,
            OrderCategory = OrderCategory.Product,
            OrderName = "Platelets",
            OrderType = OrderType.Other,
            ProductTypeId = plt.Id,
            Priority = OrderPriority.Routine,
            Status = OrderStatus.Completed,
            Source = OrderSource.Manual,
            OrderedUtc = now.AddMonths(-3),
            FulfillmentStatus = FulfillmentStatus.Complete
        };
        context.Orders.AddRange(tsOrder, xmOrder, rbcOrder, pltOrder);
        await context.SaveChangesAsync(ct);

        context.OrderLines.AddRange(
            new OrderLine { OrderId = tsOrder.Id, LineNumber = 1, LineCategory = OrderCategory.Test, LineName = "ABO/Rh Type", TestCode = "ABORH", OrderType = OrderType.AboRh },
            new OrderLine { OrderId = tsOrder.Id, LineNumber = 2, LineCategory = OrderCategory.Test, LineName = "Antibody Screen", TestCode = "ABSC", OrderType = OrderType.Other },
            new OrderLine { OrderId = xmOrder.Id, LineNumber = 1, LineCategory = OrderCategory.Test, LineName = "Crossmatch", TestCode = "XM", OrderType = OrderType.Crossmatch },
            new OrderLine { OrderId = rbcOrder.Id, LineNumber = 1, LineCategory = OrderCategory.Product, LineName = "Red Blood Cells", ProductTypeId = rbc.Id, OrderType = OrderType.Other, FulfillmentStatus = FulfillmentStatus.Ordered },
            new OrderLine { OrderId = pltOrder.Id, LineNumber = 1, LineCategory = OrderCategory.Product, LineName = "Platelets", ProductTypeId = plt.Id, OrderType = OrderType.Other, FulfillmentStatus = FulfillmentStatus.Complete });

        context.OrderSpecimens.AddRange(
            new OrderSpecimen { OrderId = tsOrder.Id, SpecimenId = specimen.Id, IsPrimary = true },
            new OrderSpecimen { OrderId = xmOrder.Id, SpecimenId = specimen.Id, IsPrimary = true });

        context.TestResults.Add(new TestResult
        {
            SpecimenId = specimen.Id,
            PatientId = patient.Id,
            OrderId = tsOrder.Id,
            TestCode = "ABORH",
            Version = 1,
            Value = AboRhResultValue.Format(AboGroup.O, RhType.Positive),
            Status = ResultStatus.Verified,
            EnteredBy = "tech1",
            EnteredUtc = now.AddMinutes(-30),
            VerifiedBy = "tech2",
            VerifiedUtc = now.AddMinutes(-20)
        });

        var unit1 = new BloodUnit
        {
            UnitNumber = "W0001230000001",
            ProductTypeId = rbc.Id,
            Abo = AboGroup.O,
            RhD = RhType.Positive,
            ExpiresUtc = now.AddDays(30),
            CurrentLocationId = fridge.Id,
            Status = UnitStatus.Available,
            CollectionFacility = "Regional Blood Center"
        };
        var unit2 = new BloodUnit
        {
            UnitNumber = "W0001230000002",
            ProductTypeId = rbc.Id,
            Abo = AboGroup.O,
            RhD = RhType.Negative,
            ExpiresUtc = now.AddDays(2),
            CurrentLocationId = fridge.Id,
            Status = UnitStatus.Quarantine,
            QuarantineReason = "Awaiting infectious disease testing review",
            QuarantineReasonCode = UnitQuarantineReason.PendingRelease
        };
        var unitIssued = new BloodUnit
        {
            UnitNumber = "W0001230000099",
            ProductTypeId = rbc.Id,
            Abo = AboGroup.O,
            RhD = RhType.Positive,
            ExpiresUtc = now.AddDays(25),
            CurrentLocationId = fridge.Id,
            // A transfusion running at the bedside (started, not yet completed), shown as "Transfusing since".
            Status = UnitStatus.TransfusionStarted,
            CollectionFacility = "Regional Blood Center"
        };
        context.BloodUnits.AddRange(unit1, unit2, unitIssued);
        await context.SaveChangesAsync(ct);

        context.PatientBloodTypeHistory.AddRange(
            new PatientBloodTypeHistory
            {
                PatientId = patient.Id,
                Abo = AboGroup.O,
                RhD = RhType.Positive,
                Source = BloodTypeSource.HistoricalImport,
                IsCurrent = false
            },
            new PatientBloodTypeHistory
            {
                PatientId = patient.Id,
                Abo = AboGroup.O,
                RhD = RhType.Positive,
                Source = BloodTypeSource.TestResult,
                IsCurrent = true
            });

        var allocation = new Allocation
        {
            BloodProductId = unit1.Id,
            PatientId = patient.Id,
            EncounterId = activeVisit.Id,
            OrderId = rbcOrder.Id,
            SpecimenId = specimen.Id,
            Status = AllocationStatus.Reserved,
            AllocatedUtc = now.AddMinutes(-30),
            AllocatedBy = "tech1",
            ExpiresUtc = now.AddHours(24)
        };
        context.Allocations.Add(allocation);

        context.Crossmatches.Add(new Crossmatch
        {
            BloodProductId = unit1.Id,
            PatientId = patient.Id,
            SpecimenId = specimen.Id,
            Method = CrossmatchMethod.Serologic,
            Result = CrossmatchResult.Compatible,
            PerformedUtc = now.AddMinutes(-25),
            PerformedBy = "tech1",
            ExpiresUtc = specimen.ExpiresUtc
        });

        var issue = new Issue
        {
            BloodProductId = unitIssued.Id,
            PatientId = patient.Id,
            EncounterId = activeVisit.Id,
            OrderId = rbcOrder.Id,
            IssuedUtc = now.AddMinutes(-20),
            IssuedBy = "tech2",
            IssuedTo = "Patricia Demo",
            IssuedToLocation = "4W Med/Surg",
            Status = IssueStatus.Issued
        };
        context.Issues.Add(issue);
        await context.SaveChangesAsync(ct);

        // Started at the bedside 15 minutes ago and still running: no stop, volume, or outcome yet. The issue stays
        // Issued until the transfusion is completed (a finished record on an Issued issue would be inconsistent).
        var transfusion = new TransfusionEvent
        {
            IssueId = issue.Id,
            BloodProductId = unitIssued.Id,
            PatientId = patient.Id,
            StartUtc = now.AddMinutes(-15),
            Transfusionist = "RN Jones",
            DocumentedBy = "tech2",
            PatientIdentificationMethod = "MedicalRecordNumber+DateOfBirth",
            Location = "4W Med/Surg"
        };
        context.TransfusionEvents.Add(transfusion);
        context.InventoryStatusHistory.Add(new InventoryStatusHistory
        {
            BloodProductId = unitIssued.Id,
            FromStatus = UnitStatus.Issued,
            ToStatus = UnitStatus.TransfusionStarted,
            FromLocationId = fridge.Id,
            ToLocationId = fridge.Id,
            Reason = "Transfusion started at the bedside",
            ChangedBy = "tech2",
            ChangedUtc = now.AddMinutes(-15),
            RelatedEntityType = nameof(TransfusionEvent),
            RelatedEntityId = issue.Id
        });

        await context.SaveChangesAsync(ct);
    }
}
