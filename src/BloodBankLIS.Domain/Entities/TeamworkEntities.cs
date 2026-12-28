using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>A short note that stays at the top of a record until it ends. It informs; no rule reads it.</summary>
public class RecordNote : BaseEntity, IRecordLinked
{
    public RecordKind Kind { get; set; }
    public long RecordId { get; set; }
    public string Text { get; set; } = string.Empty;

    /// <summary>Last day it shows. Null means until someone ends it.</summary>
    public DateOnly? LastDay { get; set; }
    public DateTime WrittenUtc { get; set; }
    public string WrittenBy { get; set; } = "system";
    public DateTime? EndedUtc { get; set; }
    public string? EndedBy { get; set; }
}

public class Announcement : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public bool MustAcknowledge { get; set; }
    public DateOnly? LastDay { get; set; }
    public DateTime PostedUtc { get; set; }
    public string PostedBy { get; set; } = "system";
    public DateTime? WithdrawnUtc { get; set; }
    public string? WithdrawnBy { get; set; }
}

/// <summary>One person has read one announcement. Rows are never edited.</summary>
public class AnnouncementReceipt : BaseEntity
{
    public long AnnouncementId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime ReadUtc { get; set; }
}

public class StaffTask : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string AssignedTo { get; set; } = string.Empty;
    public string AssignedBy { get; set; } = "system";
    public DateOnly DueOn { get; set; }

    /// <summary>A page in this site, such as /patients/12.</summary>
    public string? Link { get; set; }
    public DateTime? DoneUtc { get; set; }
    public string? DoneBy { get; set; }
    public bool Cancelled { get; set; }
    public string? Outcome { get; set; }
}

/// <summary>A file kept with a record. Removing it hides it and keeps the file, the person, and the reason.</summary>
public class RecordFile : BaseEntity, IRecordLinked
{
    public RecordKind Kind { get; set; }
    public long RecordId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public int SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime AddedUtc { get; set; }
    public string AddedBy { get; set; } = "system";
    public DateTime? RemovedUtc { get; set; }
    public string? RemovedBy { get; set; }
    public string? RemoveReason { get; set; }
}

/// <summary>The bytes, apart from the row that describes them, so listing files never reads them.</summary>
public class RecordFileContent : BaseEntity
{
    public long RecordFileId { get; set; }
    public RecordFile? File { get; set; }
    public byte[] Content { get; set; } = [];
}

/// <summary>Lets a screen or another system use one narrow part of the API without a person signing in. The key itself is never stored.</summary>
public class AccessKey : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;

    /// <summary>The first characters, so a person can tell keys apart.</summary>
    public string Prefix { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public DateOnly? LastDay { get; set; }
    public DateTime? LastUsedUtc { get; set; }

    /// <summary>The key made to take over from this one.</summary>
    public long? ReplacedById { get; set; }
    public DateTime? RevokedUtc { get; set; }
    public string? RevokedBy { get; set; }
    public string? RevokeReason { get; set; }
}
