using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Api.Approval;

/// <summary>Put on a group of routes whose changes need a second person when the facility asks for one.</summary>
public sealed record HoldForApproval(string Area);

public sealed record HeldChangeDto(
    long Id, string Area, string Title, string ActionName, string? Reason, string RequestedBy, DateTime RequestedUtc, HeldChangeState State,
    string? DecidedBy, DateTime? DecidedUtc, string? DecisionReason, IReadOnlyList<FieldDifference> Differences);

public sealed record ApproveChangeRequest(string? Password);

/// <summary>
/// Holds changes to clinical settings and carries them out when someone else approves. A change is first tried and
/// undone, so a mistake is shown to the person who made it, and the approver sees exactly what would differ.
/// </summary>
public sealed class HeldChangeService(BloodBankDbContext db, EndpointReplay replay, FacilityPolicyService policy, ISignatureService signatures, IClock clock, ICurrentUser user, IServiceProvider services)
{
    private const int MaxReason = 400;

    public Task<bool> IsOnAsync(CancellationToken ct) => policy.GetBoolAsync(FacilityPolicyKeys.SecondApproval, false, ct);

    /// <summary>Returns the held change, or null when the request should simply go ahead (or fail) as usual.</summary>
    public async Task<OperationResult<HeldChange>?> TryHoldAsync(RouteEndpoint endpoint, string area, string method, string path, string? body, CancellationToken ct)
    {
        var tried = await TryOutAsync(endpoint, method, path, body, ct);
        if (tried is not { } trial || !trial.InUse) return null;
        var record = RecordPath(endpoint, path);
        var isNew = method == HttpMethods.Post && record == path;
        if (!isNew && await db.HeldChanges.AsNoTracking().FirstOrDefaultAsync(c => c.State == HeldChangeState.Waiting && (c.Path == record || c.Path.StartsWith(record + "/")), ct) is { } other)
            return OperationResult<HeldChange>.Fail($"A change to this already waits for approval. {other.RequestedBy} asked for it. It must be decided first.");
        var held = new HeldChange
        {
            Area = area, Title = Short(Title(trial.After ?? trial.Before), 300), ActionName = isNew ? "Add" : ActionOf(path), Method = method, Path = path, BodyJson = body,
            BeforeJson = trial.Before, AfterJson = trial.After, Reason = ReasonIn(body), RequestedBy = user.UserName, RequestedUtc = clock.UtcNow
        };
        db.HeldChanges.Add(held);
        await db.SaveChangesAsync(ct);
        return OperationResult<HeldChange>.Ok(held);
    }

    public async Task<IReadOnlyList<HeldChangeDto>> ListAsync(bool decided, CancellationToken ct)
    {
        var rows = decided
            ? await db.HeldChanges.AsNoTracking().Where(c => c.State != HeldChangeState.Waiting).OrderByDescending(c => c.DecidedUtc).Take(200).ToListAsync(ct)
            : await db.HeldChanges.AsNoTracking().Where(c => c.State == HeldChangeState.Waiting).OrderBy(c => c.RequestedUtc).ToListAsync(ct);
        return rows.Select(c => new HeldChangeDto(c.Id, c.Area, c.Title, c.ActionName, c.Reason, c.RequestedBy, c.RequestedUtc, c.State, c.DecidedBy, c.DecidedUtc, c.DecisionReason,
            HeldChangeRule.Compare(c.BeforeJson, c.AfterJson).Select(d => d with { Field = HeldChangeRule.Label(d.Field) }).ToList())).ToList();
    }

    /// <summary>Signs, carries out, and closes the change together. If any part fails, nothing is kept.</summary>
    public async Task<OperationResult<HeldChange>> ApproveAsync(long id, ApproveChangeRequest request, CancellationToken ct)
    {
        await using var work = await db.Database.BeginTransactionAsync(ct);
        var change = await db.HeldChanges.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (change is null) return OperationResult<HeldChange>.Fail("Held change not found.");
        if (HeldChangeRule.DecideProblem(change, user.UserName) is { } problem) return OperationResult<HeldChange>.Fail(problem);
        var signed = await signatures.RecordAsync(HeldChangeRule.ApproveAction, $"Approve: {change.ActionName} {change.Title}", nameof(HeldChange), id, request.Password, ct);
        if (!signed.Succeeded)
        {
            // Kept, so failed attempts stay on record.
            await work.CommitAsync(ct);
            return OperationResult<HeldChange>.Fail(signed.Error!);
        }

        var zone = FacilityTime.Zone;
        try
        {
            if (HeldChangeRule.HasMoved(change.BeforeJson, await BeforeAsync(db, change.Path, ct)))
                return OperationResult<HeldChange>.Fail("This setting has changed since the change was asked for. Reject it and ask for it again.");
            var done = await replay.SendAsync(services, change.Method, change.Path, WithNote(change.BodyJson, $" (asked for by {change.RequestedBy}, held change {id})"), ct: ct);
            if (!done.Succeeded)
            {
                Restore();
                return OperationResult<HeldChange>.Fail("The change could not be made. " + ErrorIn(done.Body));
            }

            change = await db.HeldChanges.FirstAsync(c => c.Id == id, ct); // An import lets go of everything it was tracking.
            (change.State, change.DecidedBy, change.DecidedUtc, change.SignatureId) = (HeldChangeState.Applied, user.UserName, clock.UtcNow, signed.Value);
            await db.SaveChangesAsync(ct);
            await work.CommitAsync(ct);
            return OperationResult<HeldChange>.Ok(change);
        }
        catch
        {
            Restore();
            throw;
        }

        void Restore() => FacilityTime.Use(zone.Id);
    }

    public async Task<OperationResult<HeldChange>> CloseAsync(long id, string? reason, CancellationToken ct)
    {
        var change = await db.HeldChanges.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (change is null) return OperationResult<HeldChange>.Fail("Held change not found.");
        if (change.State != HeldChangeState.Waiting) return OperationResult<HeldChange>.Fail("This change is already decided.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult<HeldChange>.Fail("Enter a reason.");
        var mine = string.Equals(change.RequestedBy, user.UserName, StringComparison.OrdinalIgnoreCase);
        (change.State, change.DecidedBy, change.DecidedUtc, change.DecisionReason) = (mine ? HeldChangeState.Withdrawn : HeldChangeState.Rejected, user.UserName, clock.UtcNow, Short(reason.Trim(), 500));
        await db.SaveChangesAsync(ct);
        return OperationResult<HeldChange>.Ok(change);
    }

    /// <summary>Makes the change, reads the result, and undoes it. Null when the change itself is refused.</summary>
    private async Task<(string? Before, string? After, bool InUse)?> TryOutAsync(RouteEndpoint endpoint, string method, string path, string? body, CancellationToken ct)
    {
        await using var scope = services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        var trialDb = scope.ServiceProvider.GetRequiredService<BloodBankDbContext>();
        var zone = FacilityTime.Zone;
        await using var work = await trialDb.Database.BeginTransactionAsync(ct);
        try
        {
            var before = path == RecordPath(endpoint, path) && method == HttpMethods.Post ? null : await BeforeAsync(trialDb, path, ct, scope.ServiceProvider);
            var tried = await replay.SendAsync(scope.ServiceProvider, method, path, body, ct: ct);
            if (!tried.Succeeded) return null;
            var after = Unwrap(tried.Body);
            using var old = before is null ? null : JsonDocument.Parse(before);
            using var now = after is null ? null : JsonDocument.Parse(after);
            return (before, after, HeldChangeRule.TakesEffect(old?.RootElement, now?.RootElement) && !await IsDraftRuleAsync(trialDb, now?.RootElement, ct));
        }
        finally
        {
            await work.RollbackAsync(CancellationToken.None);
            FacilityTime.Use(zone.Id);
        }
    }

    /// <summary>A compatibility rule counts only through its version, so a rule in a version not in use is a draft.</summary>
    private static async Task<bool> IsDraftRuleAsync(BloodBankDbContext context, JsonElement? after, CancellationToken ct) =>
        after is { ValueKind: JsonValueKind.Object } rule && rule.TryGetProperty("compatibilityRuleVersionId", out var version)
        && !await context.Set<CompatibilityRuleVersion>().AnyAsync(v => v.Id == version.GetInt64() && v.IsActive, ct);

    /// <summary>The record a change is about, read through the same list the screens use.</summary>
    private async Task<string?> BeforeAsync(BloodBankDbContext context, string path, CancellationToken ct, IServiceProvider? trial = null)
    {
        var parts = path.Trim('/').Split('/');
        var at = Array.FindIndex(parts, p => long.TryParse(p, out _));
        var group = "/" + string.Join('/', at < 0 ? parts : parts[..at]);
        if (at < 0)
        {
            var whole = await replay.SendAsync(trial ?? services, HttpMethods.Get, group, ct: ct);
            return whole.Succeeded && whole.Body.TrimStart().StartsWith('{') ? whole.Body : null;
        }

        var id = long.Parse(parts[at], System.Globalization.CultureInfo.InvariantCulture);
        // A rule added to a version is a new record, not a change to the version.
        if (parts.Length > at + 1 && parts[at + 1] == "rules") return null;
        if (group.EndsWith("/compatibility-rules", StringComparison.Ordinal))
            return await context.Set<CompatibilityRule>().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct) is { } rule
                ? JsonSerializer.Serialize(Application.Admin.CompatibilityRuleDto.From(rule), JsonSerializerOptions.Web) : null;
        var list = await replay.SendAsync(trial ?? services, HttpMethods.Get, group, query: "?includeInactive=true", ct: ct);
        if (!list.Succeeded) return null;
        using var doc = JsonDocument.Parse(list.Body);
        return doc.RootElement.ValueKind != JsonValueKind.Array ? null
            : doc.RootElement.EnumerateArray().Where(r => r.TryGetProperty("id", out var x) && x.GetInt64() == id).Select(r => r.GetRawText()).FirstOrDefault();
    }

    /// <summary>"/api/admin/tests/5/activate" is about "/api/admin/tests/5".</summary>
    private static string RecordPath(RouteEndpoint endpoint, string path)
    {
        var parts = path.Split('/');
        var at = Array.FindIndex(parts, p => long.TryParse(p, out _));
        return at < 0 || parts.Length > at + 1 && parts[at + 1] == "rules" ? path : string.Join('/', parts[..(at + 1)]);
    }

    private static string ActionOf(string path) => path[(path.LastIndexOf('/') + 1)..] switch
    {
        "activate" => "Make active",
        "deactivate" => "Make inactive",
        "retire" => "Retire",
        "rules" => "Add",
        "import" => "Import",
        _ => "Change"
    };

    /// <summary>Some answers carry the record under "data" beside warnings.</summary>
    private static string? Unwrap(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("data", out var data) && doc.RootElement.TryGetProperty("warnings", out _) ? data.GetRawText() : body;
    }

    private static string Title(string? json)
    {
        if (json is null) return "Setting";
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object) return "Setting";
        string? Read(params string[] names) => names.Select(n => doc.RootElement.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
        if (Read("from") is { } from) return $"Settings from {from}";
        var parts = new[] { Read("code", "productCode", "ruleCode", "modificationCode"), Read("displayName", "name", "description", "title") }.Where(p => p is not null).Distinct().ToList();
        return parts.Count > 0 ? string.Join(" · ", parts) : Read("version", "key") ?? "Setting";
    }

    private static JsonNode? ReasonNode(JsonObject? body) => body?.FirstOrDefault(p => p.Key.Equals("changeReason", StringComparison.OrdinalIgnoreCase) || p.Key.Equals("reason", StringComparison.OrdinalIgnoreCase)).Value;

    private static JsonObject? AsObject(string? body) => string.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body) as JsonObject;

    private static string? ReasonIn(string? body) => ReasonNode(AsObject(body))?.GetValueKind() == JsonValueKind.String ? Short(ReasonNode(AsObject(body))!.GetValue<string>(), 1000) : null;

    /// <summary>Adds who asked to the reason, so the setting's own history names both people.</summary>
    private static string? WithNote(string? body, string note)
    {
        if (AsObject(body) is not { } json) return body;
        var name = json.Select(p => p.Key).FirstOrDefault(k => k.Equals("changeReason", StringComparison.OrdinalIgnoreCase) || k.Equals("reason", StringComparison.OrdinalIgnoreCase));
        if (name is null) return body;
        json[name] = Short(json[name]?.GetValueKind() == JsonValueKind.String ? json[name]!.GetValue<string>() : "Approved change", MaxReason) + note;
        return json.ToJsonString();
    }

    private static string ErrorIn(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("error", out var e) || root.TryGetProperty("detail", out e)) return e.GetString() ?? "";
            if (root.TryGetProperty("hardStops", out var stops)) return string.Join(" ", stops.EnumerateArray().Select(s => s.GetProperty("message").GetString()));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
        }

        return "";
    }

    private static string Short(string text, int max) => text.Length <= max ? text : text[..max];
}

/// <summary>Stops a change to a clinical setting and holds it, when the facility asks for a second person.</summary>
public sealed class HeldChangeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.GetEndpoint() is not RouteEndpoint endpoint
            || endpoint.Metadata.GetMetadata<HoldForApproval>()?.Area is not { } area
            || !(HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method)))
        {
            await next(context);
            return;
        }

        var held = context.RequestServices.GetRequiredService<HeldChangeService>();
        if (!await held.IsOnAsync(context.RequestAborted))
        {
            await next(context);
            return;
        }

        context.Request.EnableBuffering();
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        context.Request.Body.Position = 0;
        var result = await held.TryHoldAsync(endpoint, area, context.Request.Method, context.Request.Path.Value!.TrimEnd('/'), body.Length == 0 ? null : body, context.RequestAborted);
        if (result is null)
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await context.Response.WriteAsJsonAsync(result.Succeeded
            ? new { error = "Sent for approval. Nothing has changed yet. Someone else must approve it under Admin, Change Approvals.", heldChangeId = (long?)result.Value!.Id }
            : new { error = result.Error!, heldChangeId = (long?)null }, context.RequestAborted);
    }
}
