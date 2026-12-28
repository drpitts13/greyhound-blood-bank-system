using System.Globalization;
using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Reporting;

public sealed record SaveReportScheduleRequest(long ReportId, string Format, ReportFrequency Frequency, int Day, int HourUtc, int DaysBack, int KeepCount, bool IsActive);

public sealed record ReportScheduleDto(
    long Id, long ReportId, string ReportName, string Format, ReportFrequency Frequency, int Day, int HourUtc, int DaysBack, int KeepCount, bool IsActive, DateTime NextRunUtc, DateTime? LastRunUtc, string? LastError);

public sealed record StoredReportDto(long Id, string Name, string FileName, int SizeBytes, DateTime RunUtc, string RunBy)
{
    public static StoredReportDto From(StoredReport r) => new(r.Id, r.Name, r.FileName, r.SizeBytes, r.RunUtc, r.RunBy);
}

/// <summary>Runs reports on a schedule and keeps the files in the app. Nothing is sent anywhere.</summary>
public sealed class ReportScheduleService(
    IRepository<ReportSchedule> schedules, IReportDefinitionStore definitions, ReportService reports, IStoredReportStore files, IAuditWriter audit, IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    private static readonly string[] Formats = ["pdf", "xlsx", "csv"];

    public async Task<IReadOnlyList<ReportScheduleDto>> ListAsync(CancellationToken ct = default)
    {
        var names = (await definitions.ListAsync(ct)).ToDictionary(d => d.Id, d => d.Name);
        return (await schedules.ListAsync(ct)).Select(s => new ReportScheduleDto(s.Id, s.ReportDefinitionId, names.GetValueOrDefault(s.ReportDefinitionId, "(deleted report)"), s.Format, s.Frequency, s.Day, s.HourUtc,
            s.DaysBack, s.KeepCount, s.IsActive, s.NextRunUtc, s.LastRunUtc, s.LastError)).OrderBy(s => s.ReportName).ThenBy(s => s.Id).ToList();
    }

    public async Task<IReadOnlyList<StoredReportDto>> ListFilesAsync(CancellationToken ct = default) => (await files.ListAsync(StoredReportKind.Report, 200, ct)).Select(StoredReportDto.From).ToList();

    /// <summary>Opens a stored file of one kind. Each opening is written to the audit trail, because files hold patient data.</summary>
    public async Task<StoredReport?> OpenAsync(long id, StoredReportKind kind, CancellationToken ct = default)
    {
        var file = await files.GetAsync(id, ct);
        if (file is null || file.Kind != kind) return null;
        audit.Record(AuditEventType.Export, nameof(StoredReport), id, newValue: new { file.Name, file.FileName, file.RunUtc });
        await unitOfWork.SaveChangesAsync(ct);
        return file;
    }

    public async Task<OperationResult<ReportSchedule>> SaveAsync(long? id, SaveReportScheduleRequest request, CancellationToken ct = default)
    {
        if (ReportScheduleRule.Problem(request.Frequency, request.Day, request.HourUtc, request.KeepCount, request.DaysBack) is { } problem) return OperationResult<ReportSchedule>.Fail(problem);
        if (!Formats.Contains(request.Format)) return OperationResult<ReportSchedule>.Fail("Choose PDF, Excel, or CSV.");
        if (await definitions.GetAsync(request.ReportId, ct) is null) return OperationResult<ReportSchedule>.Fail("Report not found.");
        var row = id is null ? new ReportSchedule() : await schedules.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<ReportSchedule>.Fail("Schedule not found.");
        (row.ReportDefinitionId, row.Format, row.Frequency, row.Day, row.HourUtc) = (request.ReportId, request.Format, request.Frequency, request.Day, request.HourUtc);
        (row.DaysBack, row.KeepCount, row.IsActive, row.LastError) = (request.DaysBack, request.KeepCount, request.IsActive, null);
        row.NextRunUtc = ReportScheduleRule.Next(request.Frequency, request.Day, request.HourUtc, clock.UtcNow);
        if (id is null) await schedules.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<ReportSchedule>.Ok(row);
    }

    /// <summary>Runs every schedule that is due. One that fails is noted and waits for its next time.</summary>
    public async Task<int> RunDueAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var done = 0;
        foreach (var due in await schedules.ListAsync(s => s.IsActive && s.NextRunUtc <= now, ct))
        {
            if ((await RunAsync(due.Id, ct)).Succeeded) done++;
        }

        return done;
    }

    public async Task<OperationResult<ReportSchedule>> RunAsync(long id, CancellationToken ct = default)
    {
        var row = await schedules.GetByIdAsync(id, ct);
        if (row is null) return OperationResult<ReportSchedule>.Fail("Schedule not found.");
        var now = clock.UtcNow;
        var definition = await definitions.GetAsync(row.ReportDefinitionId, ct);
        var built = await reports.BuildFileAsync(row.ReportDefinitionId, row.Format, Answers(definition, row.DaysBack, now), ct);
        (row.LastRunUtc, row.LastError) = (now, built.Succeeded ? null : built.Error);
        if (row.NextRunUtc <= now) row.NextRunUtc = ReportScheduleRule.Next(row.Frequency, row.Day, row.HourUtc, now);
        if (built.Value is { } file)
        {
            await files.AddAsync(new StoredReport
            {
                Kind = StoredReportKind.Report, ScheduleId = row.Id, Name = definition!.Name, FileName = $"{Path.GetFileNameWithoutExtension(file.FileName)}-{now:yyyyMMdd-HHmm}{Path.GetExtension(file.FileName)}",
                ContentType = file.ContentType, Content = file.Bytes, SizeBytes = file.Bytes.Length, RunUtc = now, RunBy = currentUser.UserName
            }, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        await files.PruneAsync(StoredReportKind.Report, row.Id, row.KeepCount, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return built.Succeeded ? OperationResult<ReportSchedule>.Ok(row) : OperationResult<ReportSchedule>.Fail(built.Error!);
    }

    /// <summary>Answers each date question with the days the schedule covers. Other questions keep the report's own value.</summary>
    private static Dictionary<string, string?> Answers(ReportDefinition? definition, int daysBack, DateTime now)
    {
        var answers = new Dictionary<string, string?>();
        if (definition?.LayoutJson is null || definition.Kind != ReportKind.Visual || ReportLayoutJson.Deserialize(definition.LayoutJson) is not { } layout) return answers;
        var fields = ReportSourceCatalog.Find(layout.SourceCode)?.Fields.ToDictionary(f => f.Code, f => f.Kind, StringComparer.OrdinalIgnoreCase) ?? [];
        string Day(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        foreach (var filter in layout.Filters.Where(f => f.PromptAtRun && fields.GetValueOrDefault(f.Field) == ReportValueKind.Date))
        {
            if (filter.Operator is ReportFilterOperator.Between or ReportFilterOperator.After) answers[filter.Id] = Day(now.AddDays(-daysBack));
            if (filter.Operator == ReportFilterOperator.Between) answers[filter.Id + ":to"] = Day(now);
        }

        return answers;
    }
}
