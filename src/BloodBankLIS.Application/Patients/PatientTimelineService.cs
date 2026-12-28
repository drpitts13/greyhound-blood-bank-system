using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Patients;

/// <summary>One dated entry on the chart's timeline.</summary>
public sealed record TimelineEntryDto(
    DateTime OccurredUtc, string Category, string Title, string? Detail, string? By, string? Link, bool NeedsAttention);

/// <summary>Everything recorded for one patient, newest first. Reads only.</summary>
public sealed class PatientStoryService
{
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<TestResult> _results;
    private readonly IRepository<Order> _orders;
    private readonly IRepository<Crossmatch> _crossmatches;
    private readonly IRepository<Issue> _issues;
    private readonly IRepository<Return> _returns;
    private readonly IRepository<TransfusionEvent> _transfusions;
    private readonly IRepository<ReactionInvestigation> _reactions;
    private readonly IRepository<AntibodyHistory> _antibodies;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IRepository<SpecialTransfusionRequirement> _requirements;
    private readonly IRepository<PatientTransplant> _transplants;
    private readonly IRepository<AntibodyTiter>? _titers;
    private readonly IRepository<ReferenceSendOut>? _sendOuts;
    private readonly IRepository<CriticalResultNotice>? _notices;
    private readonly IRepository<BloodUnit> _units;

    public PatientStoryService(
        IRepository<Specimen> specimens,
        IRepository<TestResult> results,
        IRepository<Order> orders,
        IRepository<Crossmatch> crossmatches,
        IRepository<Issue> issues,
        IRepository<Return> returns,
        IRepository<TransfusionEvent> transfusions,
        IRepository<ReactionInvestigation> reactions,
        IRepository<AntibodyHistory> antibodies,
        IRepository<PatientBloodTypeHistory> bloodTypes,
        IRepository<SpecialTransfusionRequirement> requirements,
        IRepository<PatientTransplant> transplants,
        IRepository<BloodUnit> units,
        IRepository<AntibodyTiter>? titers = null,
        IRepository<ReferenceSendOut>? sendOuts = null,
        IRepository<CriticalResultNotice>? notices = null)
    {
        _specimens = specimens;
        _results = results;
        _orders = orders;
        _crossmatches = crossmatches;
        _issues = issues;
        _returns = returns;
        _transfusions = transfusions;
        _reactions = reactions;
        _antibodies = antibodies;
        _bloodTypes = bloodTypes;
        _requirements = requirements;
        _transplants = transplants;
        _titers = titers;
        _sendOuts = sendOuts;
        _notices = notices;
        _units = units;
    }

    public async Task<IReadOnlyList<TimelineEntryDto>> GetAsync(long patientId, CancellationToken ct = default)
    {
        var entries = new List<TimelineEntryDto>();
        var chart = $"/patients/{patientId}";

        foreach (var o in await _orders.ListAsync(o => o.PatientId == patientId, ct))
        {
            entries.Add(new(o.OrderedUtc, "Orders", $"{o.OrderName} ordered", $"{o.OrderNumber} \u00b7 {o.Priority} \u00b7 {o.Status}",
                o.OrderedByUser ?? o.OrderingProvider, $"{chart}?tab=orders", false));
        }

        foreach (var s in await _specimens.ListAsync(s => s.PatientId == patientId, ct))
        {
            entries.Add(new(s.CollectedUtc, "Specimens", $"Specimen {s.AccessionNumber} collected",
                s.RejectionReason is null ? $"{s.SpecimenType} \u00b7 {s.Status}" : $"{s.SpecimenType} \u00b7 {s.Status}: {s.RejectionReason}",
                s.Collector, $"{chart}?tab=specimens", s.Status == SpecimenStatus.Rejected));
        }

        foreach (var r in await _results.ListAsync(r => r.PatientId == patientId, ct))
        {
            var value = string.Join(" ", new[] { r.Value, r.Units }.Where(v => !string.IsNullOrWhiteSpace(v)));
            entries.Add(new(r.VerifiedUtc ?? r.EnteredUtc ?? r.CreatedUtc, "Results",
                $"{r.TestCode}: {(string.IsNullOrWhiteSpace(r.Interpretation) ? value : r.Interpretation).Replace("|", " ")}",
                r.InvalidatedUtc is null
                    ? $"{r.Status}{(r.SupersededByResultId is null ? "" : " \u00b7 replaced by a later version")}"
                    : $"Invalidated: {r.InvalidationReason}",
                r.VerifiedBy ?? r.EnteredBy, $"{chart}?tab=test-history", r.InvalidatedUtc is not null));
        }

        var crossmatches = await _crossmatches.ListAsync(x => x.PatientId == patientId, ct);
        var issues = await _issues.ListAsync(i => i.PatientId == patientId, ct);
        var issueIds = issues.Select(i => i.Id).ToList();
        var returns = await _returns.ListAsync(r => issueIds.Contains(r.IssueId), ct);
        var transfusions = await _transfusions.ListAsync(t => t.PatientId == patientId, ct);
        var reactions = await _reactions.ListAsync(r => r.PatientId == patientId, ct);
        var unitIds = crossmatches.Select(x => x.BloodProductId)
            .Concat(issues.Select(i => i.BloodProductId))
            .Concat(transfusions.Select(t => t.BloodProductId))
            .Concat(reactions.Select(r => r.BloodProductId))
            .Distinct().ToList();
        var units = (await _units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id);
        string Unit(long id) => units.TryGetValue(id, out var u) ? $"{u.UnitNumber} ({u.BloodType})" : $"unit {id}";
        static string UnitLink(long id) => $"/inventory/units/{id}";

        foreach (var x in crossmatches)
        {
            entries.Add(new(x.PerformedUtc, "Products", $"Crossmatch {x.Result}: {Unit(x.BloodProductId)}", x.Method.ToString(),
                x.PerformedBy, UnitLink(x.BloodProductId), x.Result == CrossmatchResult.Incompatible));
        }

        foreach (var i in issues)
        {
            entries.Add(new(i.IssuedUtc, "Products", $"Issued {Unit(i.BloodProductId)}",
                string.Join(" \u00b7 ", new[] { i.IssueType.ToString(), i.IssuedToLocation, i.OverrideId is null ? null : "with override" }
                    .Where(v => !string.IsNullOrWhiteSpace(v))),
                i.IssuedBy, UnitLink(i.BloodProductId), i.OverrideId is not null));
        }

        foreach (var r in returns)
        {
            entries.Add(new(r.ReturnedUtc, "Products", $"Returned {Unit(r.BloodProductId)}", r.Reason, r.ReturnedBy, UnitLink(r.BloodProductId), false));
        }

        foreach (var t in transfusions)
        {
            entries.Add(new(t.StartUtc ?? t.CreatedUtc, "Products", $"Transfused {Unit(t.BloodProductId)}",
                $"{t.FinalDisposition}{(t.VolumeTransfused is decimal v ? $" \u00b7 {v:0.#} mL" : "")}{(t.ReactionSuspected ? " \u00b7 reaction suspected" : "")}",
                t.Transfusionist ?? t.DocumentedBy, $"{chart}?tab=history", t.ReactionSuspected));
        }

        foreach (var r in reactions)
        {
            entries.Add(new(r.ReportedUtc, "Reactions", $"Reaction reported: {(string.IsNullOrWhiteSpace(r.ReactionType) ? "type not recorded" : r.ReactionType)}",
                $"{Unit(r.BloodProductId)} \u00b7 {r.Severity} \u00b7 {r.Status}", r.ReportedBy, "/reactions", true));
        }

        foreach (var h in await _bloodTypes.ListAsync(h => h.PatientId == patientId, ct))
        {
            entries.Add(new(h.CreatedUtc, "History", $"ABO/Rh {h.BloodType} recorded",
                string.Join(" \u00b7 ", new[] { SourceText(h.Source), h.IsCurrent ? "current" : null, h.Reason }.Where(v => !string.IsNullOrWhiteSpace(v))),
                h.CreatedBy, chart, false));
        }

        foreach (var a in await _antibodies.ListAsync(a => a.PatientId == patientId, ct))
        {
            entries.Add(new(a.CreatedUtc, "History", $"Antibody {a.AntibodySpecificity} added",
                a.IsActive ? a.Status.ToString() : $"Now inactive: {a.DeactivationReason}", a.CreatedBy, chart, true));
        }

        foreach (var r in await _requirements.ListAsync(r => r.PatientId == patientId, ct))
        {
            entries.Add(new(r.EffectiveUtc, "History", $"Special requirement: {r.RequirementType}{(r.AntigenCode is null ? "" : $" {r.AntigenCode}")}",
                r.IsActive ? r.Reason : $"Ended: {r.DeactivationReason}", r.EnteredBy, chart, false));
        }

        foreach (var t in await _transplants.ListAsync(t => t.PatientId == patientId, ct))
        {
            entries.Add(new(t.PhaseSetUtc, "History", $"Transplant phase: {TransplantPhaseRule.Label(t.Phase)}",
                $"Recipient {t.RecipientType}, donor {t.DonorType}{(t.IsActive ? "" : " \u00b7 ended")} \u00b7 {t.Reason}", t.PhaseSetBy, chart, false));
        }

        foreach (var t in _titers is null ? [] : await _titers.ListAsync(t => t.PatientId == patientId, ct))
        {
            entries.Add(new(t.TestedUtc, "Results", $"{t.AntibodyName} titer {AntibodyTiterRule.Label(t.Titer)}",
                t.VoidedUtc is null ? t.Method ?? "" : $"Voided: {t.VoidReason}", t.RecordedBy, $"{chart}?tab=test-history", t.VoidedUtc is not null));
        }

        foreach (var s in _sendOuts is null ? [] : await _sendOuts.ListAsync(s => s.PatientId == patientId, ct))
        {
            entries.Add(new(s.SentUtc, "Specimens", $"Sent to {s.LaboratoryName}: {s.TestsRequested}",
                s.ResultText ?? (s.CancelReason is null ? "Report not back yet" : $"Cancelled: {s.CancelReason}"), s.SentBy, "/send-outs", false));
        }

        foreach (var n in _notices is null ? [] : await _notices.ListAsync(n => n.PatientId == patientId, ct))
        {
            entries.Add(new(n.NotifiedUtc, "Results", $"Critical result: {n.RuleName}",
                n.Outcome switch
                {
                    CriticalNoticeOutcome.Notified => $"Told {n.PersonNotified}, read back",
                    CriticalNoticeOutcome.AttemptFailed => $"Not reached: {n.Comment}",
                    _ => $"Call not needed: {n.Comment}"
                }, n.NotifiedBy, "/critical-results", true));
        }

        return entries.OrderByDescending(e => e.OccurredUtc).ToList();
    }

    private static string SourceText(BloodTypeSource source) => source switch
    {
        BloodTypeSource.TestResult => "test result",
        BloodTypeSource.Hl7 => "interface",
        BloodTypeSource.HistoricalImport => "earlier record",
        _ => "entered by hand"
    };
}
