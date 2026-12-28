using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Printing;

/// <summary>Options for a print request. Template/printer default by job type when omitted.</summary>
public sealed record PrintRequest(
    LabelFormat Format = LabelFormat.Zpl,
    string? TemplateCode = null,
    string? TargetPrinter = null);

/// <param name="Items">Accession numbers for specimen labels, unit numbers for the other two.</param>
public sealed record PrintManyRequest(PrintJobType JobType, IReadOnlyList<string> Items, LabelFormat Format = LabelFormat.Pdf);

public sealed record PrintManyRow(string Item, long? JobId, string? Problem);

/// <summary>Labels for aliquots split from a specimen: how many, on which aliquot design (the default when none).</summary>
public sealed record PrintAliquotLabelsRequest(
    int Count,
    LabelFormat Format = LabelFormat.Zpl,
    string? TemplateCode = null,
    string? TargetPrinter = null);

/// <summary>Read model for a print job (rendered output included on single-job reads).</summary>
public sealed record PrintJobDto(
    long Id,
    PrintJobType JobType,
    string TemplateCode,
    LabelFormat Format,
    string? TargetPrinter,
    string? ContextType,
    long? ContextId,
    PrintJobStatus Status,
    bool IsReprint,
    string? ReprintReason,
    string PrintedBy,
    DateTime? PrintedUtc,
    string? RenderedZpl,
    PrintDeliveryStatus DeliveryStatus,
    string? DeliveryError,
    bool HasPdf)
{
    /// <summary>The printed record as staff know it (accession, unit number, unit and patient); null when not named.</summary>
    public string? ContextName { get; init; }

    public static PrintJobDto Summary(PrintJob j) => new(
        j.Id, j.JobType, j.TemplateCode, j.Format, j.TargetPrinter, j.ContextType, j.ContextId,
        j.Status, j.IsReprint, j.ReprintReason, j.PrintedBy, j.PrintedUtc, null,
        j.DeliveryStatus, j.DeliveryError, j.RenderedPdf is { Length: > 0 });

    public static PrintJobDto Full(PrintJob j) => new(
        j.Id, j.JobType, j.TemplateCode, j.Format, j.TargetPrinter, j.ContextType, j.ContextId,
        j.Status, j.IsReprint, j.ReprintReason, j.PrintedBy, j.PrintedUtc, j.RenderedZpl,
        j.DeliveryStatus, j.DeliveryError, j.RenderedPdf is { Length: > 0 });
}
