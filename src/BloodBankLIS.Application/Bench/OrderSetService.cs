using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Bench;

public sealed record SaveOrderSetRequest(string Name, OrderPriority Priority, IReadOnlyList<string> TestCodes, IReadOnlyList<string> ProductCodes, string? Comment, bool IsActive);

/// <param name="Unavailable">Listed codes that are no longer active, so they cannot be ordered.</param>
public sealed record OrderSetDto(
    long Id, string Name, OrderPriority Priority, IReadOnlyList<string> TestCodes, IReadOnlyList<string> ProductCodes, string? Comment, bool IsActive, IReadOnlyList<string> Unavailable);

/// <summary>Order sets fill in the order form. The order itself still passes every order check.</summary>
public sealed class OrderSetService
{
    private readonly IRepository<OrderSet> _sets;
    private readonly IRepository<TestDefinition> _tests;
    private readonly IRepository<ProductType> _products;
    private readonly IUnitOfWork _unitOfWork;

    public OrderSetService(IRepository<OrderSet> sets, IRepository<TestDefinition> tests, IRepository<ProductType> products, IUnitOfWork unitOfWork)
    {
        _sets = sets;
        _tests = tests;
        _products = products;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<OrderSetDto>> ListAsync(bool includeInactive, CancellationToken ct = default)
    {
        var (tests, products) = await ActiveCodesAsync(ct);
        return (await _sets.ListAsync(s => includeInactive || s.IsActive, ct))
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .Select(s =>
            {
                var (t, p) = (Split(s.TestCodes), Split(s.ProductCodes));
                return new OrderSetDto(s.Id, s.Name, s.Priority, t, p, s.Comment, s.IsActive,
                    t.Where(c => !tests.Contains(c)).Concat(p.Where(c => !products.Contains(c))).ToList());
            }).ToList();
    }

    public async Task<OperationResult<OrderSet>> SaveAsync(long? id, SaveOrderSetRequest request, CancellationToken ct = default)
    {
        var row = id is long existing ? await _sets.GetByIdAsync(existing, ct) : new OrderSet();
        if (row is null) return OperationResult<OrderSet>.Fail("Order set not found.");
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) return OperationResult<OrderSet>.Fail("Enter a name.");
        if ((await _sets.ListAsync(ct)).Any(s => s.Id != row.Id && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult<OrderSet>.Fail($"An order set named {name} already exists.");
        }

        var (tests, products) = await ActiveCodesAsync(ct);
        var testCodes = Clean(request.TestCodes);
        var productCodes = Clean(request.ProductCodes);
        if (testCodes.Count + productCodes.Count == 0) return OperationResult<OrderSet>.Fail("Choose at least one test or product.");
        var unknown = testCodes.Where(c => !tests.Contains(c)).Concat(productCodes.Where(c => !products.Contains(c))).ToList();
        if (unknown.Count > 0) return OperationResult<OrderSet>.Fail($"Not active: {string.Join(", ", unknown)}.");

        (row.Name, row.Priority, row.IsActive) = (name, request.Priority, request.IsActive);
        (row.TestCodes, row.ProductCodes) = (string.Join(",", testCodes), string.Join(",", productCodes));
        row.Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        if (id is null) await _sets.AddAsync(row, ct);
        else _sets.Update(row);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<OrderSet>.Ok(row);
    }

    private async Task<(HashSet<string> Tests, HashSet<string> Products)> ActiveCodesAsync(CancellationToken ct) => (
        (await _tests.ListAsync(t => t.IsActive, ct)).Select(t => t.Code).ToHashSet(StringComparer.OrdinalIgnoreCase),
        (await _products.ListAsync(p => p.IsActive, ct)).Select(p => p.ProductCode).ToHashSet(StringComparer.OrdinalIgnoreCase));

    private static List<string> Split(string codes) => codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static List<string> Clean(IReadOnlyList<string>? codes) =>
        (codes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim().ToUpperInvariant()).Distinct(StringComparer.Ordinal).ToList();
}
