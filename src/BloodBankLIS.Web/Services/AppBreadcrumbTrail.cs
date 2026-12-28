namespace BloodBankLIS.Web.Services;

/// <summary>Maps the current Blazor route to a teaching breadcrumb trail.</summary>
public static class AppBreadcrumbTrail
{
    public sealed record Crumb(string Label, string? Href);

    private static readonly Dictionary<string, string> Exact = new(StringComparer.OrdinalIgnoreCase)
    {
        ["account/security"] = "Password and Sessions",
        ["tasks"] = "Tasks",
        ["announcements"] = "Announcements",
        ["care-plans"] = "Transfusion plans",
        ["specimen-follow-up"] = "Specimen follow-up",
        ["downtime/forms"] = "Enter downtime forms",
        ["holds"] = "Unit holds",
        ["preparation"] = "Preparation board",
        ["ward-status"] = "Ward status",
        ["override-reviews"] = "Override review",
        ["printing/many"] = "Print many labels",
        ["inventory/shelves"] = "Shelves and put away",
        ["inventory/short-dated"] = "Short-dated units",
        ["inventory/discrepancies"] = "Delivery problems",
        ["inventory/standing-orders"] = "Standing orders",
        ["inventory/costs"] = "Costs",
        ["inventory/supplies"] = "Supplies",
        ["inventory/runs"] = "Run log",
        ["storage-temps/import"] = "Read a temperature file",
        ["procedures"] = "Procedures",
        ["proficiency"] = "Proficiency testing",
        ["inspections"] = "Inspections",
        ["transfusion-use"] = "Transfusion use",
        ["workload"] = "Workload",
        ["chart-access"] = "Chart Access",
        ["patients"] = "Patients",
        ["test-worklist"] = "Test Worklist",
        ["antibody-id"] = "Antibody ID",
        ["inventory"] = "Inventory",
        ["compatibility"] = "Compatibility",
        ["issuing"] = "Issue & Transfuse",
        ["lookback"] = "Lookback",
        ["reactions"] = "Reactions",
        ["deviations"] = "Deviations",
        ["printing"] = "Printing",
        ["billing"] = "Billing",
        ["hl7"] = "HL7 Interface",
        ["hl7/test"] = "HL7 Test Bench",
        ["instruments"] = "Instrument Interfaces",
        ["audit"] = "Audit Trail",
        ["downtime"] = "Downtime",
        ["critical-results"] = "Critical Results",
        ["batch-results"] = "Batch Results",
        ["pickups"] = "Blood Pickups",
        ["equipment"] = "Equipment",
        ["competency"] = "Competency",
        ["quality"] = "Quality Indicators",
        ["reagents"] = "Reagent QC",
        ["reports"] = "Reports",
        ["reagents/trends"] = "Reagent Trends",
        ["reactions/summary"] = "Hemovigilance Summary",
        ["reports/stored"] = "Scheduled Reports",
        ["specimens/store"] = "Store Tubes",
        ["send-outs"] = "Reference Lab Send-outs",
        ["surgery"] = "Surgery Schedule",
        ["utilization"] = "Blood Utilization",
        ["issuing/several"] = "Issue Several",
        ["inventory/find"] = "Find Units",
        ["inventory/counts"] = "Stock Counts",
        ["inventory/orders"] = "Supplier Orders",
        ["admin"] = "Administration"
    };

    private static readonly Dictionary<string, string> AdminPages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["setup"] = "Go-live Checklist",
        ["approvals"] = "Change Approvals",
        ["move-settings"] = "Move Settings",
        ["access-review"] = "Access Review",
        ["antibody-panel-lots"] = "Antibody Panel Lots",
        ["blood-attributes"] = "Blood Attributes",
        ["action-billing"] = "Action Billing",
        ["actions"] = "Actions",
        ["charge-codes"] = "Charge Codes",
        ["locations"] = "Ordering Locations",
        ["phases"] = "Phases",
        ["product-billing"] = "Product Billing",
        ["products"] = "Products",
        ["mtp-packs"] = "Massive Transfusion Packs",
        ["providers"] = "Providers",
        ["special-requirements"] = "Special Requirements",
        ["specimen-types"] = "Specimen Types",
        ["subtests"] = "Subtests",
        ["test-groupers"] = "Test Groupers",
        ["test-service-billing"] = "Test/Service Billing",
        ["tests"] = "Tests",
        ["charge-rules"] = "Charge Rules",
        ["compatibility-rules"] = "Compatibility Tables",
        ["crossmatch-settings"] = "Crossmatch Settings",
        ["reaction-workup"] = "Reaction Workup",
        ["exceptions"] = "Exceptions",
        ["facility-policies"] = "Facility Policy",
        ["modification-rules"] = "Modification Rules",
        ["rules"] = "Order & Test Rules",
        ["reflex-rules"] = "Reflex Rules",
        ["expiration-codes"] = "Expiration Codes",
        ["inventory-locations"] = "Inventory Locations",
        ["isbt-product-codes"] = "ISBT Product Codes",
        ["hl7"] = "Interface Setup",
        ["instruments"] = "Instrument Interfaces",
        ["translations"] = "Translations",
        ["history"] = "Config History",
        ["roles"] = "Roles",
        ["access-keys"] = "Access Keys",
        ["users"] = "Users"
    };

    private static readonly Dictionary<string, string> PatientTabs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["overview"] = "Overview",
        ["visits"] = "Visits",
        ["orders"] = "Orders",
        ["specimens"] = "Specimens",
        ["tests"] = "Tests",
        ["test-history"] = "Test History",
        ["dat-elution"] = "DAT / Elution",
        ["care"] = "Care",
        ["rhig"] = "RhIG",
        ["products"] = "Products",
        ["history"] = "Product History"
    };

    public static IReadOnlyList<Crumb> FromRelative(string relativeUri)
    {
        var qIndex = relativeUri.IndexOf('?', StringComparison.Ordinal);
        var path = (qIndex >= 0 ? relativeUri[..qIndex] : relativeUri).Trim('/');
        var query = qIndex >= 0 ? relativeUri[(qIndex + 1)..] : string.Empty;
        var qs = ParseQuery(query);
        var crumbs = new List<Crumb>();

        if (string.IsNullOrEmpty(path))
        {
            crumbs.Add(new("Dashboard", null));
            return crumbs;
        }

        crumbs.Add(new("Dashboard", "/"));

        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts[0].Equals("help", StringComparison.OrdinalIgnoreCase))
        {
            crumbs.Add(new("Help", "/help"));
            if (parts.Length >= 2 && parts[1].Equals("clinical", StringComparison.OrdinalIgnoreCase))
                crumbs.Add(new("Clinical User Guide", "/help"));
            else if (parts.Length >= 2 && parts[1].Equals("admin", StringComparison.OrdinalIgnoreCase))
                crumbs.Add(new("Administrator Guide", "/help"));
            if (parts.Length >= 3)
                crumbs.Add(new(TitleCase(parts[2]), null));
            return Finalize(crumbs);
        }

        if (parts[0].Equals("patients", StringComparison.OrdinalIgnoreCase))
        {
            crumbs.Add(new("Patients", "/patients"));
            if (parts.Length >= 2 && long.TryParse(parts[1], out _))
            {
                var chartHref = $"/patients/{parts[1]}";
                crumbs.Add(new("Chart", chartHref));
                if (parts.Length >= 3 && parts[2].Equals("antibody-id", StringComparison.OrdinalIgnoreCase))
                {
                    crumbs.Add(new("Antibody ID", $"{chartHref}/antibody-id"));
                    if (parts.Length >= 4)
                    {
                        crumbs.Add(new("Workup", null));
                    }
                }
                else if (qs.TryGetValue("tab", out var tab) && PatientTabs.TryGetValue(tab, out var tabLabel))
                {
                    crumbs.Add(new(tabLabel, null));
                    if (tab.Equals("orders", StringComparison.OrdinalIgnoreCase)
                        && qs.TryGetValue("panel", out var panel)
                        && panel.Equals("accession", StringComparison.OrdinalIgnoreCase))
                    {
                        crumbs.Add(new("Accession", null));
                    }
                }
            }

            return Finalize(crumbs);
        }

        if (parts[0].Equals("inventory", StringComparison.OrdinalIgnoreCase))
        {
            crumbs.Add(new("Inventory", "/inventory"));
            if (parts.Length >= 2 && parts[1].Equals("isbt-receive", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("ISBT Receive", null));
            }
            else if (parts.Length >= 2 && parts[1].Equals("modify", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Modify Products", null));
            }
            else if (parts.Length == 2 && Exact.TryGetValue(path, out var stockPage))
            {
                crumbs.Add(new(stockPage, null));
            }
            else if (parts.Length >= 2 && parts[1].Equals("move", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Move units", null));
            }
            else if (parts.Length >= 2 && parts[1].Equals("count", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Stock count", null));
            }
            else if (parts.Length >= 2 && parts[1].Equals("units", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Unit", null));
            }
            else if (qs.TryGetValue("board", out var board) && board.Equals("retype", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Retype desk", null));
            }
            else if (qs.ContainsKey("unitId"))
            {
                crumbs.Add(new("Manage unit", null));
            }

            return Finalize(crumbs);
        }

        if (parts[0].Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            crumbs.Add(new("Administration", "/admin"));
            for (var i = 1; i < parts.Length; i++)
            {
                // Pass 226: an id segment (/admin/reports/design/3) reads "#3", not "3".
                var label = AdminPages.TryGetValue(parts[i], out var mapped) ? mapped
                    : long.TryParse(parts[i], out _) ? $"#{parts[i]}"
                    : TitleCase(parts[i]);
                var href = i < parts.Length - 1 ? "/" + string.Join('/', parts.Take(i + 1)) : null;
                crumbs.Add(new(label, href));
            }

            return Finalize(crumbs);
        }

        // A page whose first segment has no page of its own, such as account/security.
        if (parts.Length == 2 && !Exact.ContainsKey(parts[0]) && Exact.TryGetValue(path, out var alone))
        {
            crumbs.Add(new(alone, null));
            return Finalize(crumbs);
        }

        if (Exact.TryGetValue(parts[0], out var exact))
        {
            if (qs.TryGetValue("patientId", out var pid) && long.TryParse(pid, out var patientId))
            {
                crumbs.Add(new("Patients", "/patients"));
                crumbs.Add(new("Chart", $"/patients/{patientId}"));
            }

            crumbs.Add(new(exact, parts.Length > 1 ? $"/{parts[0]}" : null));
            if (parts.Length == 2 && parts[0].Equals("reports", StringComparison.OrdinalIgnoreCase) && long.TryParse(parts[1], out _))
            {
                crumbs.Add(new("Run report", null));
                return Finalize(crumbs);
            }

            if (parts.Length == 2 && Exact.TryGetValue(path, out var childPage))
            {
                crumbs.Add(new(childPage, null));
                return Finalize(crumbs);
            }

            if (parts[0].Equals("instruments", StringComparison.OrdinalIgnoreCase)
                && parts.Length >= 2 && parts[1].Equals("simulator", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Simulator", null));
                return Finalize(crumbs);
            }

            if (parts[0].Equals("reactions", StringComparison.OrdinalIgnoreCase)
                && parts.Length >= 3 && long.TryParse(parts[1], out var reactionId)
                && parts[2].Equals("report", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new($"Investigation #{reactionId}", $"/reactions?id={reactionId}"));
                crumbs.Add(new("Report", null));
                return Finalize(crumbs);
            }

            if (parts[0].Equals("downtime", StringComparison.OrdinalIgnoreCase)
                && parts.Length >= 2 && parts[1].Equals("patients", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Patient summary", null));
                return Finalize(crumbs);
            }

            if (parts[0].Equals("compatibility", StringComparison.OrdinalIgnoreCase)
                && qs.TryGetValue("from", out var from)
                && from.Equals("retro", StringComparison.OrdinalIgnoreCase))
            {
                crumbs.Add(new("Emergency / MTP", null));
            }
            else if (parts[0].Equals("printing", StringComparison.OrdinalIgnoreCase)
                     && qs.ContainsKey("issueId"))
            {
                crumbs.Add(new("Issue reprint", null));
            }
            else if (parts[0].Equals("printing", StringComparison.OrdinalIgnoreCase)
                     && qs.ContainsKey("specimenId"))
            {
                crumbs.Add(new("Specimen label", null));
            }
            else if (parts[0].Equals("printing", StringComparison.OrdinalIgnoreCase)
                     && qs.ContainsKey("unitId"))
            {
                crumbs.Add(new("Component label", null));
            }
            else if (parts[0].Equals("issuing", StringComparison.OrdinalIgnoreCase)
                     && qs.ContainsKey("bloodUnitId"))
            {
                crumbs.Add(new("Issue unit", null));
            }
            else if (parts[0].Equals("lookback", StringComparison.OrdinalIgnoreCase)
                     && qs.ContainsKey("mrn"))
            {
                crumbs.Add(new("Recipient traceback", null));
            }
            else if (parts[0].Equals("reactions", StringComparison.OrdinalIgnoreCase)
                     && qs.ContainsKey("id"))
            {
                crumbs.Add(new("Investigation", null));
            }

            return Finalize(crumbs);
        }

        // Pass 226: a page under an id (/reports/17, /mtp/pack-records/5) read "Dashboard / 17".
        if (parts[0].Equals("reports", StringComparison.OrdinalIgnoreCase))
        {
            crumbs.Add(new("Reports", "/reports"));
            if (parts.Length >= 2)
            {
                crumbs.Add(new("Run report", null));
            }

            return Finalize(crumbs);
        }

        if (parts.Length >= 2 && long.TryParse(parts[^1], out _))
        {
            crumbs.Add(new($"{TitleCase(parts[^2])} #{parts[^1]}", null));
            return Finalize(crumbs);
        }

        crumbs.Add(new(TitleCase(parts[^1]), null));
        return Finalize(crumbs);
    }

    private static IReadOnlyList<Crumb> Finalize(List<Crumb> crumbs)
    {
        if (crumbs.Count == 0)
        {
            return crumbs;
        }

        var last = crumbs[^1];
        crumbs[^1] = last with { Href = null };
        return crumbs;
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(query))
        {
            return map;
        }

        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var eq = pair.IndexOf('=', StringComparison.Ordinal);
            if (eq <= 0)
            {
                continue;
            }

            var key = Uri.UnescapeDataString(pair[..eq]);
            var value = Uri.UnescapeDataString(pair[(eq + 1)..]);
            map[key] = value;
        }

        return map;
    }

    private static string TitleCase(string slug) =>
        string.Join(' ', slug.Split('-', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..]));
}
