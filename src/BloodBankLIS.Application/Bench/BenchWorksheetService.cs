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

public sealed record WorksheetRow(string PatientName, string Mrn, string? Accession, string? BloodType, string? Antibodies, string Priority, DateTime? DueUtc);

/// <param name="Columns">Blank boxes to write in, one for each reaction plus the interpretation.</param>
public sealed record WorksheetTest(string Code, string Name, IReadOnlyList<string> Columns, IReadOnlyList<WorksheetRow> Rows);

public sealed record WorksheetModel(DateTime PrintedUtc, string PrintedBy, IReadOnlyList<WorksheetTest> Tests);

public interface IBenchWorksheetRenderer
{
    byte[] ToPdf(WorksheetModel model);
}

/// <summary>Prints what is waiting on the bench, with boxes to write reactions in. Printing changes nothing.</summary>
public sealed class BenchWorksheetService
{
    private readonly TestWorklistService _worklist;
    private readonly IRepository<TestDefinition> _tests;
    private readonly IBenchWorksheetRenderer _renderer;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public BenchWorksheetService(
        TestWorklistService worklist, IRepository<TestDefinition> tests,
        IBenchWorksheetRenderer renderer, IClock clock, ICurrentUser currentUser)
    {
        _worklist = worklist;
        _tests = tests;
        _renderer = renderer;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>Every test that can be started now, or only one test. Tests that already hold a value are left out.</summary>
    public async Task<OperationResult<byte[]>> PrintAsync(string? testCode, CancellationToken ct = default)
    {
        var items = (await _worklist.ListPendingGlobalAsync(ct))
            .Where(i => i.CanEnterResults && i.CurrentResultStatus is null or ResultStatus.Invalidated)
            .Where(i => string.IsNullOrWhiteSpace(testCode) || string.Equals(i.TestCode, testCode.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (items.Count == 0) return OperationResult<byte[]>.Fail("Nothing is ready to start, so there is no worksheet to print.");

        var codes = items.Select(i => i.TestCode).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var definitions = (await _tests.ListAsync(t => t.IsActive && codes.Contains(t.Code), ct))
            .GroupBy(t => t.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(t => t.Version).First(), StringComparer.OrdinalIgnoreCase);
        var sheets = items
            .GroupBy(i => i.TestCode, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new WorksheetTest(g.Key, g.First().TestName, Columns(definitions.GetValueOrDefault(g.Key)),
                g.Select(i => new WorksheetRow(i.PatientName, i.Mrn, i.AccessionNumber, i.CurrentBloodType, i.AntibodySummary, i.Priority.ToString(), i.DueUtc)).ToList()))
            .ToList();
        return OperationResult<byte[]>.Ok(_renderer.ToPdf(new(_clock.UtcNow, _currentUser.UserName, sheets)));
    }

    private static IReadOnlyList<string> Columns(TestDefinition? definition)
    {
        if (definition is null) return ["Result"];
        var columns = new List<string>();
        foreach (var a in PanelSubtestAssignments.Parse(definition.PanelSubtestsJson))
        {
            var assigned = a.PhaseCodes ?? [];
            if (assigned.Count == 0) columns.Add(a.SubtestCode);
            else columns.AddRange(assigned.Select(phase => $"{a.SubtestCode} {phase}"));
        }

        columns.Add(columns.Count == 0 ? "Result" : "Interpretation");
        return columns;
    }
}
