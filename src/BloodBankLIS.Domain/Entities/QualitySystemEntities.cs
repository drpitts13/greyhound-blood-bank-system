using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Domain.Entities;

/// <summary>A controlled procedure. Its text is in the files of its versions.</summary>
public class Procedure : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Category { get; set; }

    /// <summary>0 means it has no set review.</summary>
    public int ReviewMonths { get; set; }

    /// <summary>Every active person must read it, in place of the named readers.</summary>
    public bool EveryoneReads { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>One version. After approval only the review date and a withdrawal can be added.</summary>
public class ProcedureVersion : BaseEntity
{
    public long ProcedureId { get; set; }
    public Procedure? Procedure { get; set; }
    public string Label { get; set; } = string.Empty;
    public long RecordFileId { get; set; }
    public RecordFile? File { get; set; }
    public string ChangeSummary { get; set; } = string.Empty;
    public string AddedBy { get; set; } = "system";
    public DateTime AddedUtc { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedUtc { get; set; }
    public long? ApprovalSignatureId { get; set; }
    public DateOnly? EffectiveOn { get; set; }
    public DateOnly? ReviewedOn { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? WithdrawnUtc { get; set; }
    public string? WithdrawnBy { get; set; }
    public string? WithdrawReason { get; set; }
}

public class ProcedureReader : BaseEntity
{
    public long ProcedureId { get; set; }
    public Procedure? Procedure { get; set; }
    public string UserName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

/// <summary>One person signed that they read one version.</summary>
public class ProcedureReceipt : BaseEntity
{
    public long ProcedureVersionId { get; set; }
    public ProcedureVersion? Version { get; set; }
    public string UserName { get; set; } = string.Empty;
    public DateTime SignedUtc { get; set; }
    public long SignatureId { get; set; }
}

/// <summary>A set of samples from an outside program, tested like patient samples and judged by that program.</summary>
public class ProficiencySurvey : BaseEntity
{
    public string Provider { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateOnly ReceivedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public string? Notes { get; set; }
    public DateOnly? SubmittedOn { get; set; }
    public string? SubmittedBy { get; set; }
    public DateOnly? EvaluatedOn { get; set; }
    public string? EvaluatedBy { get; set; }
    public long? DeviationId { get; set; }
}

public class ProficiencyResult : BaseEntity
{
    public long ProficiencySurveyId { get; set; }
    public ProficiencySurvey? Survey { get; set; }
    public string Sample { get; set; } = string.Empty;
    public string TestName { get; set; } = string.Empty;
    public string TestedBy { get; set; } = string.Empty;
    public DateOnly? TestedOn { get; set; }
    public string? Result { get; set; }
    public string? Expected { get; set; }
    public bool? Acceptable { get; set; }
    public string? EvaluationNote { get; set; }
}

/// <summary>A checklist the facility wrote. None ship with the software.</summary>
public class InspectionForm : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>0 means it is done only when someone starts it.</summary>
    public int IntervalDays { get; set; }
    public DateOnly? NextDueOn { get; set; }
    public bool IsActive { get; set; } = true;
}

public class InspectionQuestion : BaseEntity
{
    public long InspectionFormId { get; set; }
    public InspectionForm? Form { get; set; }
    public string Text { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Inspection : BaseEntity
{
    public long InspectionFormId { get; set; }
    public InspectionForm? Form { get; set; }
    public string? Area { get; set; }
    public DateTime StartedUtc { get; set; }
    public string StartedBy { get; set; } = "system";
    public DateTime? FinishedUtc { get; set; }
    public string? FinishedBy { get; set; }
    public string? CancelReason { get; set; }
}

/// <summary>The question is copied here, so a later change to the checklist does not change a past inspection.</summary>
public class InspectionAnswer : BaseEntity
{
    public long InspectionId { get; set; }
    public Inspection? Inspection { get; set; }
    public string Question { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public InspectionResult? Result { get; set; }
    public string? Note { get; set; }
    public long? DeviationId { get; set; }
}
