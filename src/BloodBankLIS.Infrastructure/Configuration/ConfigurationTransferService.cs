using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BloodBankLIS.Infrastructure.Configuration;

public enum TransferKind
{
    New = 0,
    Changed = 1,
    OnlyHere = 2
}

/// <param name="Id">Names the item when only some are chosen.</param>
public sealed record TransferItemDto(string Id, string Area, string Type, string Key, TransferKind Kind, IReadOnlyList<FieldDifference> Differences);

public sealed record TransferComparisonDto(string From, DateTime ExportedUtc, string ExportedBy, int Same, IReadOnlyList<TransferItemDto> Items);

/// <param name="Only">Ids of the items to bring in. Null brings in everything that is new or changed.</param>
public sealed record ImportConfigurationRequest(string? File, string? Reason, IReadOnlyList<string>? Only = null);

/// <summary>
/// Copies clinical settings from one system to another as a file, such as from a test system to the live one.
/// Records are matched by their code, never by their number in the database. Nothing is ever removed. Patients, units,
/// users, printers, and interfaces are not part of it.
/// </summary>
public sealed class ConfigurationTransferService(BloodBankDbContext db, IConfigurationHistoryWriter history, IAuditWriter audit, IClock clock, ICurrentUser user, IEnvironmentInfo environment)
{
    private const string Format = "greyhound-blood-bank-settings";
    private const int FormatVersion = 1;

    private sealed record Kind(Type Type, string Area, string Name, params string[] Key);

    /// <summary>Records that others refer to come first.</summary>
    private static readonly Kind[] Kinds =
    [
        new(typeof(SubtestDefinition), "Tests", "Subtest", "Code"),
        new(typeof(PhaseDefinition), "Tests", "Phase", "Code"),
        new(typeof(TestDefinition), "Tests", "Test", "Code"),
        new(typeof(TestGrouper), "Tests", "Test grouper", "Code"),
        new(typeof(SpecimenTypeDefinition), "Tests", "Specimen type", "Code"),
        new(typeof(ReflexRule), "Clinical rules", "Reflex rule", "Code"),
        new(typeof(BloodAttributeDefinition), "Clinical rules", "Blood attribute", "Code"),
        new(typeof(SpecialRequirementDefinition), "Clinical rules", "Special requirement", "Code"),
        new(typeof(RuleDefinition), "Clinical rules", "Order or test rule", "Code"),
        new(typeof(CompatibilityRuleVersion), "Clinical rules", "Compatibility table", "Version"),
        new(typeof(CompatibilityRule), "Clinical rules", "Compatibility rule", "CompatibilityRuleVersionId", "RuleCode"),
        new(typeof(CrossmatchSettings), "Clinical rules", "Crossmatch settings"),
        new(typeof(ExceptionDefinition), "Clinical rules", "Exception", "RuleCode"),
        new(typeof(TransfusionIndicationCriterion), "Clinical rules", "Transfusion criterion", "Code"),
        new(typeof(ProductAttribute), "Products", "Product attribute", "Code"),
        new(typeof(ProductType), "Products", "Product", "ProductCode"),
        new(typeof(ProductAttributeAssignment), "Products", "Attribute of a product", "ProductTypeId", "ProductAttributeId"),
        new(typeof(ProductAboCompatibility), "Products", "ABO match of a product", "ProductTypeId", "PatientAbo", "UnitAbo"),
        new(typeof(ProductRhCompatibility), "Products", "Rh match of a product", "ProductTypeId", "SexGroup", "PatientRh", "UnitRh"),
        new(typeof(ExpirationModificationCode), "Products", "Expiration code", "Code"),
        new(typeof(ModificationRule), "Products", "Modification rule", "ModificationCode", "SourceProductTypeId", "TargetProductTypeId"),
        new(typeof(AutoThawProduct), "Products", "Auto thaw product", "ProductCode"),
        new(typeof(CodedCommentDefinition), "Reasons and comments", "Coded comment", "Page", "Code"),
        new(typeof(UnitDiscardReason), "Reasons and comments", "Discard reason", "Code"),
        new(typeof(OrderCancellationReason), "Reasons and comments", "Order cancellation reason", "Code"),
        new(typeof(SystemSetting), "Facility policies", "Policy", "Key")
    ];

    private static readonly HashSet<string> NotCopied = new(StringComparer.Ordinal)
    {
        "Id", "RowVersion", "CreatedUtc", "CreatedBy", "CreatedWorkstation", "ModifiedUtc", "ModifiedBy", "UpdatedUtc", "UpdatedBy", "EffectiveUtc", "RetiredUtc",
        "ApprovedBy", "ApprovedUtc", "IsPendingApproval", "ChangeReason", "LegalHold"
    };

    public static IReadOnlyList<Type> Types => Kinds.Select(k => k.Type).ToList();

    public async Task<(string FileName, byte[] Bytes)> ExportAsync(CancellationToken ct = default)
    {
        var items = new JsonArray();
        foreach (var kind in Kinds)
            foreach (var row in (await ReadAsync(kind, ct)).Values.OrderBy(r => r.Key, StringComparer.Ordinal))
                items.Add(new JsonObject { ["type"] = kind.Type.Name, ["key"] = row.Key, ["values"] = new JsonObject(row.Values.Select(v => KeyValuePair.Create(v.Key, v.Value?.DeepClone()))) });
        var file = new JsonObject
        {
            ["format"] = Format, ["formatVersion"] = FormatVersion, ["from"] = environment.EnvironmentName, ["exportedUtc"] = clock.UtcNow.ToString("O"), ["exportedBy"] = user.UserName,
            ["check"] = Check(items), ["items"] = items
        };
        audit.Record(AuditEventType.Export, "Configuration", null, newValue: new { Records = items.Count });
        await db.SaveChangesAsync(ct);
        return ($"blood-bank-settings-{clock.UtcNow.FacilityDay()}.json", JsonSerializer.SerializeToUtf8Bytes(file, new JsonSerializerOptions { WriteIndented = true }));
    }

    public async Task<OperationResult<TransferComparisonDto>> CompareAsync(string? file, CancellationToken ct = default)
    {
        var (read, error) = Read(file);
        if (read is null) return OperationResult<TransferComparisonDto>.Fail(error!);
        var items = new List<TransferItemDto>();
        var same = 0;
        foreach (var kind in Kinds)
        {
            var here = await ReadAsync(kind, ct);
            var there = read.Rows.GetValueOrDefault(kind.Type.Name) ?? [];
            foreach (var (key, values) in there)
            {
                var old = here.GetValueOrDefault(key);
                var differences = Differences(old?.Values, values);
                if (old is not null && differences.Count == 0) same++;
                else items.Add(new(Id(kind, key), kind.Area, kind.Name, key, old is null ? TransferKind.New : TransferKind.Changed, differences));
            }

            // A policy the other system has not set yet still has its default there, so it is not "only here".
            if (kind.Type != typeof(SystemSetting)) items.AddRange(here.Keys.Where(k => !there.ContainsKey(k)).Select(k => new TransferItemDto(Id(kind, k), kind.Area, kind.Name, k, TransferKind.OnlyHere, [])));
        }

        return OperationResult<TransferComparisonDto>.Ok(new(read.From, read.ExportedUtc, read.ExportedBy, same, items));
    }

    /// <summary>Brings in the chosen items together, or none of them.</summary>
    public async Task<OperationResult<TransferComparisonDto>> ImportAsync(ImportConfigurationRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason)) return OperationResult<TransferComparisonDto>.Fail("Enter a reason.");
        var compared = await CompareAsync(request.File, ct);
        if (!compared.Succeeded) return compared;
        var chosen = compared.Value!.Items.Where(i => i.Kind != TransferKind.OnlyHere && (request.Only is null || request.Only.Contains(i.Id))).ToList();
        if (chosen.Count == 0) return OperationResult<TransferComparisonDto>.Fail("Nothing is chosen that differs from this system.");
        if (request.Only is not null && request.Only.Except(chosen.Select(i => i.Id)).Any()) return OperationResult<TransferComparisonDto>.Fail("This system changed since the comparison. Compare again.");

        var (read, _) = Read(request.File);
        var why = $"Imported from {compared.Value.From}, saved {compared.Value.ExportedUtc.FacilityStamp()} by {compared.Value.ExportedBy}: {request.Reason.Trim()}";
        if (why.Length > 500) why = why[..500];
        var ids = chosen.Select(i => i.Id).ToHashSet(StringComparer.Ordinal);
        var owned = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            foreach (var kind in Kinds)
            {
                var picked = (read!.Rows.GetValueOrDefault(kind.Type.Name) ?? []).Where(r => ids.Contains(Id(kind, r.Key))).ToList();
                if (picked.Count == 0) continue;
                var type = db.Model.FindEntityType(kind.Type)!;
                var here = await ReadAsync(kind, ct);
                var written = new List<(BaseEntity Row, bool IsNew, object? Old)>();
                foreach (var (key, values) in picked)
                {
                    var old = here.GetValueOrDefault(key);
                    if (old is not null && kind.Type == typeof(SystemSetting) && ((SystemSetting)old.Entity).LegalHold) return Fail($"Policy {key} is on legal hold here and cannot be changed.");
                    var row = old?.Entity ?? (BaseEntity)Activator.CreateInstance(kind.Type)!;
                    var entry = old is null ? db.Add(row) : db.Attach(row);
                    var before = old is null ? null : (object)old.Values.ToDictionary(v => v.Key, v => v.Value?.ToString());
                    foreach (var property in Copied(kind, type))
                    {
                        if (!values.TryGetValue(property.Name, out var value)) continue;
                        if (Target(property) is { } target)
                        {
                            long? id = null;
                            if (value is not null)
                            {
                                var name = value.GetValue<string>();
                                if (!(await ReadAsync(target, ct)).TryGetValue(name, out var found)) return Fail($"{kind.Name} {key} needs {target.Name.ToLowerInvariant()} {name}, which is not here. Choose it too.");
                                id = found.Entity.Id;
                            }

                            entry.Property(property.Name).CurrentValue = id;
                        }
                        else
                        {
                            entry.Property(property.Name).CurrentValue = value is null ? null : value.Deserialize(property.ClrType, Json);
                        }
                    }

                    // A compatibility table goes into use only on its own screen, which retires the one before it.
                    if (old is null && row is CompatibilityRuleVersion table) table.IsActive = false;
                    if (row is SystemSetting policy && Problem(policy) is { } problem) return Fail(problem);
                    if (type.FindProperty("Version") is { } version && version.ClrType == typeof(int) && old is not null) entry.Property("Version").CurrentValue = (int)entry.Property("Version").CurrentValue! + 1;
                    if (row is VersionedConfigEntity versioned)
                    {
                        versioned.ChangeReason = why;
                        if (versioned.IsActive) versioned.EffectiveUtc = clock.UtcNow;
                    }

                    written.Add((row, old is null, before));
                }

                await db.SaveChangesAsync(ct);
                foreach (var (row, isNew, before) in written)
                    history.Capture(kind.Type.Name, row.Id, type.FindProperty("Version") is { } v && v.ClrType == typeof(int) ? (int)db.Entry(row).Property("Version").CurrentValue! : 1, ConfigChangeAction.Import, before, Snapshot(row, kind, type), why);
                await db.SaveChangesAsync(ct);
                db.ChangeTracker.Clear();
            }

            if (owned is not null) await owned.CommitAsync(ct);
        }
        finally
        {
            if (owned is not null) await owned.DisposeAsync();
        }

        if ((await db.Set<SystemSetting>().AsNoTracking().FirstOrDefaultAsync(s => s.Key == FacilityPolicyKeys.TimeZone, ct))?.Value is { } zone) FacilityTime.Use(zone);
        return OperationResult<TransferComparisonDto>.Ok(compared.Value with { Items = chosen });

        static OperationResult<TransferComparisonDto> Fail(string error) => OperationResult<TransferComparisonDto>.Fail(error);
    }

    private static readonly JsonSerializerOptions Json = new();

    private sealed record Row(string Key, BaseEntity Entity, IReadOnlyDictionary<string, JsonNode?> Values);

    private sealed record ReadFile(string From, DateTime ExportedUtc, string ExportedBy, Dictionary<string, Dictionary<string, IReadOnlyDictionary<string, JsonNode?>>> Rows);

    private static string Id(Kind kind, string key) => $"{kind.Type.Name}|{key}";

    private static string? Problem(SystemSetting setting)
    {
        if (FacilityPolicyCatalog.Find(setting.Key) is not { } definition) return $"This system has no policy named {setting.Key}.";
        (setting.Category, setting.Description) = (definition.Category, definition.Description);
        return FacilityPolicyValidator.Validate(setting, setting.Value, "Imported settings", false) is { IsHardStopped: true } bad ? $"{definition.DisplayName}: {bad.HardStops[0].Message}" : null;
    }

    private static IReadOnlyList<FieldDifference> Differences(IReadOnlyDictionary<string, JsonNode?>? old, IReadOnlyDictionary<string, JsonNode?> now) => now
        .Select(v => new FieldDifference(HeldChangeRule.Label(v.Key.EndsWith("Id", StringComparison.Ordinal) ? v.Key[..^2] : v.Key), Show(old?.GetValueOrDefault(v.Key)), Show(v.Value)))
        .Where(d => d.Before != d.After).ToList();

    private static string? Show(JsonNode? value) => value?.GetValueKind() switch
    {
        null or JsonValueKind.Null => null,
        JsonValueKind.True => "Yes",
        JsonValueKind.False => "No",
        _ => value.ToString() is { Length: > 0 } text ? text : null
    };

    private static Dictionary<string, string?> Snapshot(BaseEntity row, Kind kind, IEntityType type) => Copied(kind, type).ToDictionary(p => p.Name, p => p.PropertyInfo?.GetValue(row)?.ToString());

    private static IEnumerable<IProperty> Copied(Kind kind, IEntityType type) => type.GetProperties()
        .Where(p => p.PropertyInfo is not null && !NotCopied.Contains(p.Name) && !(p.Name == "Version" && p.ClrType == typeof(int)) && !(kind.Type == typeof(CompatibilityRuleVersion) && p.Name is "IsActive" or "RetiredDate"))
        .Where(p => kind.Type != typeof(SystemSetting) || p.Name is "Key" or "Value");

    private static Kind? Target(IProperty property) => property.GetContainingForeignKeys().Select(f => Kinds.FirstOrDefault(k => k.Type == f.PrincipalEntityType.ClrType)).FirstOrDefault(k => k is not null);

    /// <summary>One row for each code. Old inactive rows can share a code with the one in use, and only the one in use counts.</summary>
    private async Task<Dictionary<string, Row>> ReadAsync(Kind kind, CancellationToken ct)
    {
        var type = db.Model.FindEntityType(kind.Type)!;
        var rows = await RowsAsync(kind.Type, ct);
        var names = new Dictionary<Type, Dictionary<long, string>>();
        foreach (var target in type.GetProperties().Select(Target).OfType<Kind>().Distinct())
            names[target.Type] = await NamesAsync(target, ct);
        var result = new Dictionary<string, Row>(StringComparer.Ordinal);
        foreach (var row in rows.OrderByDescending(r => kind.Type.GetProperty("IsActive")?.GetValue(r) is true).ThenByDescending(r => r.Id))
        {
            if (row is SystemSetting setting && FacilityPolicyCatalog.Find(setting.Key) is null) continue;
            var values = new Dictionary<string, JsonNode?>(StringComparer.Ordinal);
            foreach (var property in Copied(kind, type))
            {
                var value = property.PropertyInfo!.GetValue(row);
                values[property.Name] = value is null ? null : Target(property) is { } target ? JsonValue.Create(names[target.Type].GetValueOrDefault((long)value)) : JsonSerializer.SerializeToNode(value, property.ClrType, Json);
            }

            var key = kind.Key.Length == 0 ? "Settings" : string.Join(" | ", kind.Key.Select(k => KeyText(type.FindProperty(k)!, row, values[k])));
            result.TryAdd(key, new Row(key, row, values));
        }

        return result;
    }

    private static string KeyText(IProperty property, object row, JsonNode? value) => property.ClrType.IsEnum ? property.PropertyInfo!.GetValue(row)!.ToString()! : value?.ToString() ?? "";

    private async Task<Dictionary<long, string>> NamesAsync(Kind kind, CancellationToken ct)
    {
        var type = db.Model.FindEntityType(kind.Type)!;
        var property = type.FindProperty(kind.Key[0])!.PropertyInfo!;
        return (await RowsAsync(kind.Type, ct)).ToDictionary(r => r.Id, r => property.GetValue(r)?.ToString() ?? "");
    }

    private Task<List<BaseEntity>> RowsAsync(Type type, CancellationToken ct) =>
        (Task<List<BaseEntity>>)typeof(ConfigurationTransferService).GetMethod(nameof(LoadAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.MakeGenericMethod(type).Invoke(this, [ct])!;

    private async Task<List<BaseEntity>> LoadAsync<T>(CancellationToken ct) where T : BaseEntity => (await db.Set<T>().AsNoTracking().ToListAsync(ct)).Cast<BaseEntity>().ToList();

    private static string Check(JsonNode items) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(items.ToJsonString())));

    private (ReadFile? File, string? Error) Read(string? text)
    {
        const string bad = "This is not a settings file from this software.";
        try
        {
            if (string.IsNullOrWhiteSpace(text) || JsonNode.Parse(text) is not JsonObject root || root["format"]?.GetValue<string>() != Format || root["items"] is not JsonArray items) return (null, bad);
            if (root["formatVersion"]?.GetValue<int>() != FormatVersion) return (null, "The file comes from a different version of the software. Use the same version on both systems.");
            if (root["check"]?.GetValue<string>() != Check(items)) return (null, "The file was changed after it was saved. Save a new one.");
            var rows = new Dictionary<string, Dictionary<string, IReadOnlyDictionary<string, JsonNode?>>>(StringComparer.Ordinal);
            foreach (var item in items.OfType<JsonObject>())
            {
                var name = item["type"]!.GetValue<string>();
                if (Kinds.FirstOrDefault(k => k.Type.Name == name) is not { } kind) return (null, "The file comes from a newer version of the software. Update this system first.");
                var known = Copied(kind, db.Model.FindEntityType(kind.Type)!).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
                var values = item["values"]!.AsObject().ToDictionary(v => v.Key, v => v.Value, StringComparer.Ordinal);
                if (values.Keys.Any(k => !known.Contains(k))) return (null, "The file comes from a newer version of the software. Update this system first.");
                if (!rows.TryGetValue(name, out var list)) rows[name] = list = new(StringComparer.Ordinal);
                list[item["key"]!.GetValue<string>()] = values;
            }

            return (new ReadFile(root["from"]?.GetValue<string>() ?? "another system", DateTime.Parse(root["exportedUtc"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind), root["exportedBy"]?.GetValue<string>() ?? "", rows), null);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or NullReferenceException or ArgumentNullException)
        {
            return (null, bad);
        }
    }
}
