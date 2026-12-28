using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Quality;

public sealed record SaveHemovigilanceTermRequest(HemovigilanceListKind Kind, string Code, string Name, int SortOrder, bool IsActive);

public sealed record ClassifyReactionRequest(long? CategoryId, long? ImputabilityId);

public sealed record HemovigilanceCaseDto(
    long InvestigationId, DateTime ReportedUtc, ReactionInvestigationStatus Status, ReactionSeverity Severity, string? ReactionType, long? CategoryId, string? Category, long? ImputabilityId, string? Imputability,
    string ProductName, ComponentClass? Component);

public sealed record HemovigilanceCountDto(string Category, string Severity, string Imputability, int Cases);

public sealed record HemovigilanceSummaryDto(DateOnly From, DateOnly To, int NotClassified, IReadOnlyList<HemovigilanceCountDto> Counts, IReadOnlyDictionary<string, int> TransfusedByComponent, IReadOnlyList<HemovigilanceCaseDto> Cases);

/// <summary>
/// Counts reactions by the facility's own categories. The files are for the person who reports; they are
/// not in the format of any outside program. REQUIRES REGULATORY / SME VERIFICATION.
/// </summary>
public sealed class HemovigilanceService(
    IRepository<ReactionInvestigation> reactions, IRepository<HemovigilanceTerm> terms, IRepository<BloodUnit> units, IRepository<ProductType> products, IRepository<TransfusionEvent> transfusions,
    IAuditWriter audit, IUnitOfWork unitOfWork)
{
    private const string None = "Not classified";

    public async Task<IReadOnlyList<HemovigilanceTerm>> ListTermsAsync(CancellationToken ct = default) =>
        (await terms.ListAsync(ct)).OrderBy(t => t.Kind).ThenBy(t => t.SortOrder).ThenBy(t => t.Name).ToList();

    public async Task<OperationResult<HemovigilanceTerm>> SaveTermAsync(long? id, SaveHemovigilanceTermRequest request, CancellationToken ct = default)
    {
        var code = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (code.Length == 0 || string.IsNullOrWhiteSpace(request.Name)) return OperationResult<HemovigilanceTerm>.Fail("Enter a code and a name.");
        if (await terms.AnyAsync(t => t.Kind == request.Kind && t.Code == code && t.Id != (id ?? 0), ct)) return OperationResult<HemovigilanceTerm>.Fail("That code is already on the list.");
        var row = id is null ? new HemovigilanceTerm { Kind = request.Kind } : await terms.GetByIdAsync(id.Value, ct);
        if (row is null || row.Kind != request.Kind) return OperationResult<HemovigilanceTerm>.Fail("List entry not found.");
        (row.Code, row.Name, row.SortOrder, row.IsActive) = (code, request.Name.Trim(), request.SortOrder, request.IsActive);
        if (id is null) await terms.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<HemovigilanceTerm>.Ok(row);
    }

    public async Task<OperationResult<ReactionInvestigation>> ClassifyAsync(long investigationId, ClassifyReactionRequest request, CancellationToken ct = default)
    {
        var row = await reactions.GetByIdAsync(investigationId, ct);
        if (row is null) return OperationResult<ReactionInvestigation>.Fail("Reaction investigation not found.");
        if (!await IsAsync(request.CategoryId, row.HemovigilanceCategoryId, HemovigilanceListKind.Category, ct) || !await IsAsync(request.ImputabilityId, row.ImputabilityId, HemovigilanceListKind.Imputability, ct))
            return OperationResult<ReactionInvestigation>.Fail("Choose from the facility's list.");
        (row.HemovigilanceCategoryId, row.ImputabilityId) = (request.CategoryId, request.ImputabilityId);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ReactionInvestigation>.Ok(row);
    }

    public async Task<HemovigilanceSummaryDto> SummaryAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        if (from > to) (from, to) = (to, from);
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rows = await reactions.ListAsync(r => r.ReportedUtc >= start && r.ReportedUtc < end, ct);
        var given = (await transfusions.ListAsync(t => t.CreatedUtc >= start.AddDays(-1), ct))
            .Where(t => (t.StopUtc ?? t.StartUtc ?? t.CreatedUtc) is var when && when >= start && when < end && UtilizationRule.CountsAsTransfused(t.FinalDisposition))
            .Select(t => t.BloodProductId).Distinct().ToList();
        var unitIds = rows.Select(r => r.BloodProductId).Concat(given).Distinct().ToList();
        var productOf = (await units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id, u => u.ProductTypeId);
        var product = (await products.ListAsync(ct)).ToDictionary(p => p.Id);
        ProductType? ProductOf(long unitId) => productOf.TryGetValue(unitId, out var id) ? product.GetValueOrDefault(id) : null;
        var names = (await terms.ListAsync(ct)).ToDictionary(t => t.Id, t => t.Name);
        string? NameOf(long? id) => id is null ? null : names.GetValueOrDefault(id.Value);

        var cases = rows.OrderByDescending(r => r.ReportedUtc).Select(r => new HemovigilanceCaseDto(r.Id, r.ReportedUtc, r.Status, r.Severity, r.ReactionType, r.HemovigilanceCategoryId, NameOf(r.HemovigilanceCategoryId),
            r.ImputabilityId, NameOf(r.ImputabilityId), ProductOf(r.BloodProductId)?.Name ?? "—", ProductOf(r.BloodProductId)?.ComponentClass)).ToList();
        return new(from, to, cases.Count(c => c.Category is null || c.Imputability is null),
            cases.GroupBy(c => (Category: c.Category ?? None, c.Severity, Imputability: c.Imputability ?? None))
                .Select(g => new HemovigilanceCountDto(g.Key.Category, g.Key.Severity.ToString(), g.Key.Imputability, g.Count())).OrderBy(c => c.Category == None).ThenBy(c => c.Category).ThenBy(c => c.Severity).ToList(),
            given.GroupBy(id => ProductOf(id)?.ComponentClass.ToString() ?? "Other").OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count()), cases);
    }

    /// <summary>The summary, or one row for each case. Neither names a patient or a unit.</summary>
    public async Task<byte[]> ExportAsync(DateOnly from, DateOnly to, bool cases, CancellationToken ct = default)
    {
        var data = await SummaryAsync(from, to, ct);
        var file = cases
            ? CsvFormat.Write(["Case", "Reported (UTC)", "Status", "Category", "Severity", "Imputability", "Component", "Product"],
                data.Cases.Select(c => (IReadOnlyList<string?>)[c.InvestigationId.ToString(), c.ReportedUtc.ToString("yyyy-MM-dd"), c.Status.ToString(), c.Category ?? None, c.Severity.ToString(), c.Imputability ?? None, c.Component?.ToString(), c.ProductName]).ToList())
            : CsvFormat.Write(["Row", "Category or component", "Severity", "Imputability", "Count"],
                data.Counts.Select(c => (IReadOnlyList<string?>)["Reactions", c.Category, c.Severity, c.Imputability, c.Cases.ToString()])
                    .Concat(data.TransfusedByComponent.Select(t => (IReadOnlyList<string?>)["Units transfused", t.Key, null, null, t.Value.ToString()])).ToList());
        audit.Record(AuditEventType.Export, "Hemovigilance", null, newValue: new { data.From, data.To, Kind = cases ? "cases" : "summary", Cases = data.Cases.Count });
        await unitOfWork.SaveChangesAsync(ct);
        return file;
    }

    /// <summary>An entry taken out of use stays valid on the reaction that already has it.</summary>
    private async Task<bool> IsAsync(long? id, long? current, HemovigilanceListKind kind, CancellationToken ct) =>
        id is null || id == current || await terms.AnyAsync(t => t.Id == id && t.Kind == kind && t.IsActive, ct);
}
