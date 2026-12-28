using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Rules;

public static class RecordNoteRule
{
    public const int MaxLength = 500;

    public static bool Shows(RecordNote note, DateOnly today) => note.EndedUtc is null && (note.LastDay is null || note.LastDay >= today);
}

public static class AnnouncementRule
{
    public static bool Shows(Announcement a, DateOnly today) => a.WithdrawnUtc is null && (a.LastDay is null || a.LastDay >= today);
}

public static class StaffTaskRule
{
    /// <summary>Only a page inside this site, so a task can never send someone to another address.</summary>
    public static bool IsOwnPage(string? link) =>
        string.IsNullOrWhiteSpace(link) || (link.StartsWith('/') && !link.StartsWith("//", StringComparison.Ordinal) && !link.Contains('\\') && !link.Any(char.IsControl) && link.Length <= 300);
}

/// <summary>What may be kept as a file. The name and the first bytes must agree, so a program cannot be saved as a picture.</summary>
public static class RecordFileRule
{
    public const int MaxBytes = 10 * 1024 * 1024;

    private static readonly Dictionary<string, (string ContentType, byte[]? Start)> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ("application/pdf", "%PDF"u8.ToArray()),
        [".png"] = ("image/png", [0x89, 0x50, 0x4E, 0x47]),
        [".jpg"] = ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        [".jpeg"] = ("image/jpeg", [0xFF, 0xD8, 0xFF]),
        [".docx"] = ("application/vnd.openxmlformats-officedocument.wordprocessingml.document", "PK"u8.ToArray()),
        [".xlsx"] = ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "PK"u8.ToArray()),
        [".csv"] = ("text/csv", null),
        [".txt"] = ("text/plain", null)
    };

    public static string Accept => string.Join(",", Types.Keys);

    public static string? Problem(string? fileName, byte[] content)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 200 || fileName.IndexOfAny(['/', '\\', '\r', '\n', '"']) >= 0) return "The file needs a plain name of up to 200 characters.";
        if (!Types.TryGetValue(Path.GetExtension(fileName), out var type)) return "Choose a PDF, picture (PNG or JPG), Word, Excel, CSV, or text file.";
        if (content.Length == 0) return "The file is empty.";
        if (content.Length > MaxBytes) return "The file is larger than 10 MB.";
        if (type.Start is { } start ? !content.AsSpan().StartsWith(start) : content.AsSpan(0, Math.Min(content.Length, 8000)).Contains((byte)0)) return "The contents do not match the file type.";
        return null;
    }

    public static string ContentType(string fileName) => Types[Path.GetExtension(fileName)].ContentType;
}

public static class AccessKeyRule
{
    /// <summary>The wall display. It carries no patient names, MRNs, or full specimen numbers.</summary>
    public const string Wall = "wall";

    /// <summary>Another system sends HL7 messages over HTTPS.</summary>
    public const string Hl7Inbound = "hl7-inbound";

    /// <summary>An instrument or its middleware sends results over HTTPS.</summary>
    public const string InstrumentInbound = "instrument-inbound";

    /// <summary>A monitoring tool reads whether the system is well. No patient or unit is named.</summary>
    public const string Status = "status";

    public const int LongestDays = 366, NoticeDays = 14, LongestOverlapDays = 30;

    /// <summary>A key that another system uses always ends, so a forgotten one stops by itself.</summary>
    public static bool MustEnd(string scope) => scope != Wall;

    /// <summary>In its last two weeks, or ended without being replaced while it was still in use.</summary>
    public static bool IsEnding(AccessKey key, DateOnly today) =>
        key.RevokedUtc is null && key.ReplacedById is null && key.LastDay is DateOnly last && last <= today.AddDays(NoticeDays)
        && (last >= today || key.LastUsedUtc is DateTime used && FacilityTime.Day(used) >= last.AddDays(-7) && last >= today.AddDays(-NoticeDays));

    public static IReadOnlyDictionary<string, string> Scopes { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Wall] = "Wall display: work waiting in the lab, without patient names",
        [Hl7Inbound] = "Send HL7 messages to this system",
        [InstrumentInbound] = "Send instrument results to this system",
        [Status] = "Read whether this system is well, for a monitoring tool"
    };

    public static bool IsUsable(AccessKey key, DateOnly today) => key.RevokedUtc is null && (key.LastDay is null || key.LastDay >= today);
}
