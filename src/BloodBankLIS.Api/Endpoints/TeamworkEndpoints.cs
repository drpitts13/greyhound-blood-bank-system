using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Workspace;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Notes, announcements, tasks, files, access keys, the wall display, and the record of table exports.</summary>
public static class TeamworkEndpoints
{
    public const string AccessKeyHeader = "X-Access-Key";

    public static void MapTeamworkEndpoints(this WebApplication app)
    {
        // Who may read or write depends on the kind of record, so the service decides.
        var notes = app.MapGroup("/api/notes").WithTags("Teamwork").RequireAuthenticatedUser();
        notes.MapGet("/", async (RecordKind kind, long recordId, RecordNoteService service, CancellationToken ct) => EndpointResults.From(await service.ListAsync(kind, recordId, ct), n => n));
        notes.MapGet("/many", async (RecordKind kind, long[] id, RecordNoteService service, CancellationToken ct) => EndpointResults.From(await service.ListManyAsync(kind, id, ct), n => n));
        notes.MapPost("/", async (AddNoteRequest request, RecordNoteService service, CancellationToken ct) => EndpointResults.From(await service.AddAsync(request, ct), n => new { n.Id }));
        notes.MapPost("/{id:long}/end", async (long id, RecordNoteService service, CancellationToken ct) => EndpointResults.From(await service.EndAsync(id, ct), n => new { n.Id }));

        string[] post = [PermissionCodes.DeviationManage, PermissionCodes.AdminUsersManage];
        var news = app.MapGroup("/api/announcements").WithTags("Teamwork").RequireAuthenticatedUser();
        news.MapGet("/", async (AnnouncementService service, CancellationToken ct) => Results.Ok(await service.ListAsync(showingOnly: true, withReaders: false, ct)));
        news.MapGet("/all", async (AnnouncementService service, CancellationToken ct) => Results.Ok(await service.ListAsync(showingOnly: false, withReaders: true, ct))).RequireAnyPermission(post);
        news.MapPost("/", async (PostAnnouncementRequest request, AnnouncementService service, CancellationToken ct) => EndpointResults.From(await service.PostAsync(request, ct), a => new { a.Id })).RequireAnyPermission(post);
        news.MapPost("/{id:long}/withdraw", async (long id, AnnouncementService service, CancellationToken ct) => EndpointResults.From(await service.WithdrawAsync(id, ct), a => new { a.Id })).RequireAnyPermission(post);
        news.MapPost("/{id:long}/read", async (long id, AnnouncementService service, CancellationToken ct) => EndpointResults.From(await service.MarkReadAsync(id, ct), a => new { a.Id }));

        var tasks = app.MapGroup("/api/tasks").WithTags("Teamwork").RequireAuthenticatedUser();
        tasks.MapGet("/", async (bool? everyone, bool? closed, StaffTaskService service, CancellationToken ct) => Results.Ok(await service.ListAsync(everyone != true, closed == true, ct)));
        tasks.MapGet("/people", async (StaffTaskService service, CancellationToken ct) => Results.Ok(await service.PeopleAsync(ct)));
        tasks.MapPost("/", async (SaveStaffTaskRequest request, StaffTaskService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(null, request, ct), t => new { t.Id }));
        tasks.MapPut("/{id:long}", async (long id, SaveStaffTaskRequest request, StaffTaskService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(id, request, ct), t => new { t.Id }));
        tasks.MapPost("/{id:long}/reopen", async (long id, StaffTaskService service, CancellationToken ct) => EndpointResults.From(await service.ReopenAsync(id, ct), t => new { t.Id }));
        tasks.MapPost("/{id:long}/end", async (long id, EndStaffTaskRequest request, StaffTaskService service, CancellationToken ct) => EndpointResults.From(await service.EndAsync(id, request, ct), t => new { t.Id }));

        var files = app.MapGroup("/api/files").WithTags("Teamwork").RequireAuthenticatedUser();
        files.MapGet("/", async (RecordKind kind, long recordId, RecordFileService service, CancellationToken ct) => EndpointResults.From(await service.ListAsync(kind, recordId, ct), f => f));
        files.MapPost("/", async (RecordKind kind, long recordId, string fileName, string? description, HttpRequest http, RecordFileService service, CancellationToken ct) =>
        {
            if (http.ContentLength > RecordFileRule.MaxBytes) return Results.BadRequest(new { error = "The file is larger than 10 MB." });
            using var body = new MemoryStream();
            await http.Body.CopyToAsync(body, ct);
            return EndpointResults.From(await service.AddAsync(kind, recordId, fileName, description, body.ToArray(), ct), f => new { f.Id });
        }).WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(RecordFileRule.MaxBytes + 1024));
        files.MapGet("/{id:long}/content", async (long id, RecordFileService service, CancellationToken ct) =>
        {
            var opened = await service.OpenAsync(id, ct);
            return opened.Succeeded ? Results.File(opened.Value.Content, opened.Value.File.ContentType, opened.Value.File.FileName) : Results.NotFound(new { error = opened.Error });
        });
        files.MapPost("/{id:long}/remove", async (long id, ReasonBody request, RecordFileService service, CancellationToken ct) => EndpointResults.From(await service.RemoveAsync(id, request.Reason, ct), f => new { f.Id }));

        var keys = app.MapGroup("/api/admin/access-keys").WithTags("Admin").RequireAuthenticatedUser().RequirePermission(PermissionCodes.AdminUsersManage);
        keys.MapGet("/", async (AccessKeyService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        keys.MapPost("/", async (CreateAccessKeyRequest request, AccessKeyService service, CancellationToken ct) => EndpointResults.From(await service.CreateAsync(request, ct), k => k));
        keys.MapPost("/{id:long}/replace", async (long id, ReplaceAccessKeyRequest request, AccessKeyService service, CancellationToken ct) => EndpointResults.From(await service.ReplaceAsync(id, request, ct), k => k));
        keys.MapPost("/{id:long}/revoke", async (long id, ReasonBody request, AccessKeyService service, CancellationToken ct) => EndpointResults.From(await service.RevokeAsync(id, request.Reason, ct), k => new { k.Id }));

        // A screen on a wall has no person signed in, so it carries a key that opens only this.
        app.MapGet("/api/wall", async (HttpRequest http, AccessKeyService access, WallService wall, CancellationToken ct) =>
            await access.AllowsAsync(http.Headers[AccessKeyHeader], AccessKeyRule.Wall, ct)
                ? Results.Ok(await wall.GetAsync(ct))
                : Results.Problem(title: "Key not accepted", detail: "The wall display key is missing, ended, or revoked.", statusCode: StatusCodes.Status401Unauthorized)).WithTags("Teamwork");

        app.MapPost("/api/table-exports", async (TableExportRequest request, IAuditWriter audit, IUnitOfWork unitOfWork, CancellationToken ct) =>
        {
            audit.Record(AuditEventType.Export, "Table", null, newValue: new { Page = Short(request.Page), Columns = Short(request.Columns), request.Rows });
            await unitOfWork.SaveChangesAsync(ct);
            return Results.Ok(new { recorded = true });
        }).WithTags("Teamwork").RequireAuthenticatedUser().RequirePermission(PermissionCodes.ReportRun);

        static string Short(string? text) => text is null ? string.Empty : text[..Math.Min(text.Length, 400)];
    }
}

public sealed record TableExportRequest(string Page, string Columns, int Rows);
