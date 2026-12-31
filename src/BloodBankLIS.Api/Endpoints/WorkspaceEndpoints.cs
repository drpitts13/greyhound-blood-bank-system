using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Workspace;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Search box, recently opened records, and the user's own display preferences.</summary>
public static class WorkspaceEndpoints
{
    public static void MapWorkspaceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/workspace").WithTags("Workspace").RequireAuthenticatedUser();

        // Posted, not in the query string: the text can be a patient name or MRN, and URLs are logged.
        group.MapPost("/search", async (RecordSearchRequest request, RecordSearchService service, CancellationToken ct) =>
            Results.Ok(await service.SearchAsync(request.Query, ct)));

        group.MapGet("/recent", async (RecordSearchService service, CancellationToken ct) =>
            Results.Ok(await service.ListRecentAsync(ct)));

        group.MapPost("/recent", async (RecentOpenedRequest request, RecordSearchService service, CancellationToken ct) =>
        {
            await service.RecordOpenedAsync(request.Kind, request.Id, ct);
            return Results.Ok();
        });

        group.MapGet("/menu-counts", async (MenuCountService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(ct)));

        // Entries typed and not saved. The address is posted, not in the URL, because it can name a patient.
        group.MapGet("/drafts", async (EntryDraftService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));

        group.MapPut("/drafts", async (SaveDraftRequest request, EntryDraftService service, CancellationToken ct) =>
        {
            var result = await service.SaveAsync(request, ct);
            return result.Succeeded ? Results.Ok() : Results.BadRequest(new { error = result.Error });
        });

        group.MapPost("/drafts/drop", async (DropDraftRequest request, EntryDraftService service, CancellationToken ct) =>
        {
            await service.DropAsync(request.Address, ct);
            return Results.Ok();
        });

        group.MapGet("/preferences", async (UserPreferenceService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(ct)));

        group.MapPut("/preferences", async (SavePreferenceRequest request, UserPreferenceService service, CancellationToken ct) =>
        {
            var result = await service.SaveAsync(request, ct);
            return result.Succeeded ? Results.Ok() : Results.BadRequest(new { error = result.Error });
        });
    }
}

public sealed record RecordSearchRequest(string? Query);

public sealed record RecentOpenedRequest(string Kind, long Id);
