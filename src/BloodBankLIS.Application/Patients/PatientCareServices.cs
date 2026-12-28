using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Application.Immunohematology;
using BloodBankLIS.Application.Operations;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Patients;

internal static class CareGate
{
    /// <summary>Null when new records may be written on this chart.</summary>
    public static async Task<string?> ProblemAsync(IRepository<Patient> patients, long patientId, CancellationToken ct)
    {
        if (await patients.GetByIdAsync(patientId, ct) is not { } patient) return "Patient not found.";
        var use = PatientMergeRule.EvaluateClinicalUse(patient.Status);
        return use.Severity == RuleSeverity.HardStop ? use.Message : null;
    }

    public static async Task<string?> SpecimenProblemAsync(IRepository<Specimen> specimens, long? specimenId, long patientId, CancellationToken ct) =>
        specimenId is not long id ? null
        : await specimens.GetByIdAsync(id, ct) is not { } specimen || specimen.PatientId != patientId ? "That specimen does not belong to this patient."
        : specimen.Status is SpecimenStatus.Rejected or SpecimenStatus.Cancelled ? $"That specimen is {specimen.Status.ToString().ToLowerInvariant()}." : null;
}

// ---- Consent ----

public sealed record SaveConsentRequest(ConsentKind Kind, IReadOnlyList<ComponentClass>? Components, DateTime SignedUtc, DateOnly? LastDay, string ObtainedBy, string? Comment);

public sealed record ConsentDto(long Id, ConsentKind Kind, string Products, DateTime SignedUtc, DateOnly? LastDay, string ObtainedBy, string? Comment, string RecordedBy, bool IsActive, DateTime? EndedUtc, string? EndedBy, string? EndReason);

public sealed class ConsentService(IRepository<TransfusionConsent> consents, IRepository<Patient> patients, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    private DateOnly Today => FacilityTime.Day(clock.UtcNow);

    public async Task<IReadOnlyList<ConsentDto>> ListAsync(long patientId, CancellationToken ct = default) =>
        (await consents.ListAsync(c => c.PatientId == patientId, ct))
            .OrderByDescending(c => ConsentRule.IsActive(c, Today)).ThenByDescending(c => c.SignedUtc)
            .Select(c => new ConsentDto(c.Id, c.Kind, ConsentRule.ComponentNames(c.Components), c.SignedUtc, c.LastDay, c.ObtainedBy, c.Comment, c.RecordedBy, ConsentRule.IsActive(c, Today), c.EndedUtc, c.EndedBy, c.EndReason))
            .ToList();

    public async Task<OperationResult<TransfusionConsent>> AddAsync(long patientId, SaveConsentRequest request, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, patientId, ct) is { } problem) return OperationResult<TransfusionConsent>.Fail(problem);
        if (Optional.Text(request.ObtainedBy) is not { } by) return OperationResult<TransfusionConsent>.Fail("Enter who obtained it.");
        if (request.SignedUtc > clock.UtcNow.AddMinutes(5)) return OperationResult<TransfusionConsent>.Fail("The signing time cannot be in the future.");
        if (request.LastDay < Today) return OperationResult<TransfusionConsent>.Fail("The last day has passed.");
        var components = string.Join(",", (request.Components ?? []).Distinct().Order());
        var opposite = (await consents.ListAsync(c => c.PatientId == patientId && c.Kind != request.Kind && c.EndedUtc == null, ct))
            .FirstOrDefault(c => ConsentRule.IsActive(c, Today) && ConsentRule.Overlap(c.Components, components));
        if (opposite is not null)
        {
            return OperationResult<TransfusionConsent>.Fail(opposite.Kind == ConsentKind.Refusal
                ? "A refusal for the same products is active. End it first."
                : "A consent for the same products is active. End it first.");
        }

        var row = new TransfusionConsent { PatientId = patientId, Kind = request.Kind, Components = components, SignedUtc = request.SignedUtc, LastDay = request.LastDay, ObtainedBy = by, Comment = Optional.Text(request.Comment), RecordedBy = user.UserName };
        await consents.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransfusionConsent>.Ok(row);
    }

    public async Task<OperationResult<TransfusionConsent>> EndAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<TransfusionConsent>.Fail("A reason is required.");
        if (await consents.GetByIdAsync(id, ct) is not { EndedUtc: null } row) return OperationResult<TransfusionConsent>.Fail("Active record not found.");
        (row.EndedUtc, row.EndedBy, row.EndReason) = (clock.UtcNow, user.UserName, why);
        consents.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransfusionConsent>.Ok(row);
    }

    public async Task<string?> NoticeAsync(long patientId, ComponentClass? component, CancellationToken ct = default) =>
        (await ReaderAsync([patientId], ct))(patientId, component);

    /// <summary>One read for many rows, so a worklist does not ask once per unit.</summary>
    public async Task<Func<long, ComponentClass?, string?>> ReaderAsync(IReadOnlyCollection<long> patientIds, CancellationToken ct = default)
    {
        var warn = await policy.GetBoolAsync(FacilityPolicyKeys.ConsentWarnWhenMissing, true, ct);
        var rows = (await consents.ListAsync(c => patientIds.Contains(c.PatientId) && c.EndedUtc == null, ct)).ToLookup(c => c.PatientId);
        var today = Today;
        return (patientId, component) => ConsentRule.Notice(rows[patientId], component, warn, today);
    }
}

// ---- Mother and newborn, cord blood ----

public sealed record FamilyMemberDto(long LinkId, long PatientId, string Mrn, string Name, string BloodType, IReadOnlyList<string> Antibodies, string LinkedBy);

public sealed record FamilyDto(FamilyMemberDto? Mother, IReadOnlyList<FamilyMemberDto> Newborns);

public sealed record LinkMotherRequest(string MotherMrn);

public sealed record SaveCordWorkupRequest(long? SpecimenId, AboGroup Abo, RhType Rh, DatWorkupResult Dat, string? DatDetail, string? Comment);

public sealed record CordWorkupDto(long Id, long? SpecimenId, string? AccessionNumber, AboGroup Abo, RhType Rh, DatWorkupResult Dat, string? DatDetail, string? Comment, DatElutionWorkupStatus Status, string RecordedBy, DateTime RecordedUtc, string? CompletedBy, DateTime? CompletedUtc, string? VoidedBy, string? VoidReason);

public sealed class MaternalService(
    IRepository<MaternalLink> links, IRepository<CordBloodWorkup> cords, IRepository<Patient> patients, IRepository<Specimen> specimens,
    IRepository<PatientBloodTypeHistory> types, IRepository<AntibodyHistory> antibodies, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<FamilyDto> GetAsync(long patientId, CancellationToken ct = default)
    {
        var mother = (await links.ListAsync(l => l.PatientId == patientId && l.EndedUtc == null, ct)).OrderBy(l => l.Id).LastOrDefault();
        // A mother whose chart was merged is found through the chart that survived.
        var merged = (await patients.ListAsync(p => p.MergedIntoPatientId == patientId, ct)).Select(p => p.Id).Append(patientId).ToList();
        var newborns = await links.ListAsync(l => merged.Contains(l.MotherPatientId) && l.EndedUtc == null, ct);
        var rows = new List<FamilyMemberDto>();
        foreach (var n in newborns.OrderBy(n => n.Id)) if (await MemberAsync(n, n.PatientId, ct) is { } m) rows.Add(m);
        return new FamilyDto(mother is null ? null : await MemberAsync(mother, mother.MotherPatientId, ct), rows);
    }

    public async Task<OperationResult<MaternalLink>> LinkAsync(long newbornId, string? motherMrn, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, newbornId, ct) is { } problem) return OperationResult<MaternalLink>.Fail(problem);
        if (Optional.Text(motherMrn) is not { } mrn) return OperationResult<MaternalLink>.Fail("Enter the mother's record number.");
        if (await patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct) is not { } mother) return OperationResult<MaternalLink>.Fail("No patient has that record number.");
        if (await CareGate.ProblemAsync(patients, mother.Id, ct) is { } motherProblem) return OperationResult<MaternalLink>.Fail(motherProblem);
        var newborn = (await patients.GetByIdAsync(newbornId, ct))!;
        if (mother.Id == newbornId) return OperationResult<MaternalLink>.Fail("A patient cannot be their own mother.");
        if (mother.DateOfBirth >= newborn.DateOfBirth) return OperationResult<MaternalLink>.Fail("The mother's birth date must be before the newborn's.");
        if (await links.AnyAsync(l => l.PatientId == newbornId && l.EndedUtc == null, ct)) return OperationResult<MaternalLink>.Fail("This chart is already linked to a mother. End that link first.");
        var row = new MaternalLink { PatientId = newbornId, MotherPatientId = mother.Id, LinkedBy = user.UserName };
        await links.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MaternalLink>.Ok(row);
    }

    public async Task<OperationResult<MaternalLink>> UnlinkAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<MaternalLink>.Fail("A reason is required.");
        if (await links.GetByIdAsync(id, ct) is not { EndedUtc: null } row) return OperationResult<MaternalLink>.Fail("Active link not found.");
        (row.EndedUtc, row.EndedBy, row.EndReason) = (clock.UtcNow, user.UserName, why);
        links.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<MaternalLink>.Ok(row);
    }

    public async Task<IReadOnlyList<CordWorkupDto>> ListCordAsync(long patientId, CancellationToken ct = default)
    {
        var rows = await cords.ListAsync(c => c.PatientId == patientId, ct);
        var ids = rows.Select(r => r.SpecimenId).OfType<long>().Distinct().ToList();
        var names = (await specimens.ListAsync(s => ids.Contains(s.Id), ct)).ToDictionary(s => s.Id, s => s.AccessionNumber);
        return rows.OrderByDescending(r => r.Id).Select(r => new CordWorkupDto(r.Id, r.SpecimenId, r.SpecimenId is long id ? names.GetValueOrDefault(id) : null, r.Abo, r.Rh, r.Dat, r.DatDetail, r.Comment, r.Status, r.RecordedBy, r.CreatedUtc, r.CompletedBy, r.CompletedUtc, r.VoidedBy, r.VoidReason)).ToList();
    }

    public async Task<OperationResult<CordBloodWorkup>> SaveCordAsync(long patientId, long? id, SaveCordWorkupRequest request, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, patientId, ct) is { } problem) return OperationResult<CordBloodWorkup>.Fail(problem);
        if (await CareGate.SpecimenProblemAsync(specimens, request.SpecimenId, patientId, ct) is { } specimenProblem) return OperationResult<CordBloodWorkup>.Fail(specimenProblem);
        var row = id is long existing ? await cords.GetByIdAsync(existing, ct) : new CordBloodWorkup { PatientId = patientId };
        if (row is null || row.PatientId != patientId || row.Status != DatElutionWorkupStatus.Open) return OperationResult<CordBloodWorkup>.Fail("Open cord blood record not found.");
        (row.SpecimenId, row.Abo, row.Rh, row.Dat, row.DatDetail, row.Comment, row.RecordedBy) =
            (request.SpecimenId, request.Abo, request.Rh, request.Dat, Optional.Text(request.DatDetail), Optional.Text(request.Comment), user.UserName);
        if (id is null) await cords.AddAsync(row, ct); else cords.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CordBloodWorkup>.Ok(row);
    }

    public async Task<OperationResult<CordBloodWorkup>> CompleteCordAsync(long id, CancellationToken ct = default)
    {
        if (await cords.GetByIdAsync(id, ct) is not { Status: DatElutionWorkupStatus.Open } row) return OperationResult<CordBloodWorkup>.Fail("Open cord blood record not found.");
        if (row.Abo == AboGroup.Unknown || row.Rh == RhType.Unknown || row.Dat == DatWorkupResult.NotRecorded)
        {
            return OperationResult<CordBloodWorkup>.Fail("Record the ABO, the Rh, and the DAT, or that the DAT was not performed, before completing.");
        }

        (row.Status, row.CompletedBy, row.CompletedUtc) = (DatElutionWorkupStatus.Completed, user.UserName, clock.UtcNow);
        cords.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CordBloodWorkup>.Ok(row);
    }

    public async Task<OperationResult<CordBloodWorkup>> VoidCordAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<CordBloodWorkup>.Fail("A reason is required.");
        if (await cords.GetByIdAsync(id, ct) is not { } row || row.Status == DatElutionWorkupStatus.Voided) return OperationResult<CordBloodWorkup>.Fail("Cord blood record not found.");
        (row.Status, row.VoidedBy, row.VoidedUtc, row.VoidReason) = (DatElutionWorkupStatus.Voided, user.UserName, clock.UtcNow, why);
        cords.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<CordBloodWorkup>.Ok(row);
    }

    private async Task<FamilyMemberDto?> MemberAsync(MaternalLink link, long patientId, CancellationToken ct)
    {
        var patient = await PatientMergeFollow.ResolveClinicalRecordAsync(patients, await patients.GetByIdAsync(patientId, ct), ct);
        if (patient is null) return null;
        var type = (await types.ListAsync(t => t.PatientId == patient.Id && t.IsCurrent, ct)).OrderBy(t => t.Id).LastOrDefault();
        var found = (await antibodies.ListAsync(a => a.PatientId == patient.Id && a.IsActive, ct)).Select(a => a.AntibodySpecificity).Distinct(StringComparer.Ordinal).ToList();
        return new FamilyMemberDto(link.Id, patient.Id, patient.MedicalRecordNumber, $"{patient.LastName}, {patient.FirstName}", type?.BloodType.ToString() ?? "No type on file", found, link.LinkedBy);
    }
}

// ---- Red cell genotype ----

public sealed record GenotypeFindingRequest(long BloodAttributeDefinitionId, AntigenResult Predicted, string? Allele);

public sealed record SaveGenotypeRequest(string Laboratory, string ReportNumber, DateOnly ReportedOn, IReadOnlyList<GenotypeFindingRequest> Findings);

public sealed record ReviewGenotypeRequest(bool Accept, string? Note);

/// <param name="OnFile">What the antigen profile says now, or null when it says nothing.</param>
public sealed record GenotypeFindingDto(string Code, AntigenResult Predicted, string? Allele, AntigenResult? OnFile);

public sealed record GenotypeReportDto(long Id, string Laboratory, string ReportNumber, DateOnly ReportedOn, GenotypeStatus Status, string EnteredBy, string? ReviewedBy, DateTime? ReviewedUtc, string? ReviewNote, IReadOnlyList<GenotypeFindingDto> Findings);

public sealed class GenotypeService(
    IRepository<GenotypeReport> reports, IRepository<GenotypeFinding> findings, IRepository<AntigenProfile> profiles, IRepository<BloodAttributeDefinition> attributes,
    IRepository<Patient> patients, ImmunohematologyService immuno, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<IReadOnlyList<GenotypeReportDto>> ListAsync(long patientId, CancellationToken ct = default)
    {
        var rows = await reports.ListAsync(r => r.PatientId == patientId, ct);
        if (rows.Count == 0) return [];
        var ids = rows.Select(r => r.Id).ToList();
        var found = (await findings.ListAsync(f => ids.Contains(f.GenotypeReportId), ct)).ToLookup(f => f.GenotypeReportId);
        var codes = (await attributes.ListAsync(ct)).ToDictionary(a => a.Id, a => a.Code);
        var onFile = await OnFileAsync(patientId, ct);
        return rows.OrderByDescending(r => r.Id).Select(r => new GenotypeReportDto(
            r.Id, r.Laboratory, r.ReportNumber, r.ReportedOn, r.Status, r.EnteredBy, r.ReviewedBy, r.ReviewedUtc, r.ReviewNote,
            found[r.Id].OrderBy(f => f.Id).Select(f => new GenotypeFindingDto(codes.GetValueOrDefault(f.BloodAttributeDefinitionId, "?"), f.Predicted, f.Allele, onFile.TryGetValue(f.BloodAttributeDefinitionId, out var now) ? now : null)).ToList())).ToList();
    }

    public async Task<OperationResult<GenotypeReport>> AddAsync(long patientId, SaveGenotypeRequest request, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, patientId, ct) is { } problem) return OperationResult<GenotypeReport>.Fail(problem);
        if (Optional.Text(request.Laboratory) is not { } lab || Optional.Text(request.ReportNumber) is not { } number) return OperationResult<GenotypeReport>.Fail("Enter the laboratory and the report number.");
        if (request.ReportedOn > FacilityTime.Day(clock.UtcNow)) return OperationResult<GenotypeReport>.Fail("The report date cannot be in the future.");
        if (request.Findings is not { Count: > 0 } || request.Findings.Any(f => f.Predicted is not (AntigenResult.Positive or AntigenResult.Negative))) return OperationResult<GenotypeReport>.Fail("Enter at least one antigen, each predicted positive or negative.");
        if (request.Findings.GroupBy(f => f.BloodAttributeDefinitionId).Any(g => g.Count() > 1)) return OperationResult<GenotypeReport>.Fail("An antigen is listed twice.");
        var ids = request.Findings.Select(f => f.BloodAttributeDefinitionId).ToList();
        if ((await attributes.ListAsync(a => ids.Contains(a.Id) && a.IsActive, ct)).Count != ids.Count) return OperationResult<GenotypeReport>.Fail("An antigen is not in the active catalog.");
        if (await reports.AnyAsync(r => r.PatientId == patientId && r.Laboratory == lab && r.ReportNumber == number && r.Status != GenotypeStatus.Rejected, ct)) return OperationResult<GenotypeReport>.Fail("That report is already on this chart.");
        var row = new GenotypeReport
        {
            PatientId = patientId, Laboratory = lab, ReportNumber = number, ReportedOn = request.ReportedOn, EnteredBy = user.UserName,
            Findings = request.Findings.Select(f => new GenotypeFinding { BloodAttributeDefinitionId = f.BloodAttributeDefinitionId, Predicted = f.Predicted, Allele = Optional.Text(f.Allele) }).ToList()
        };
        await reports.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<GenotypeReport>.Ok(row);
    }

    /// <summary>
    /// Accepting fills antigens the profile does not have. An antigen already on file with the
    /// opposite result is left alone and named, so a person settles it.
    /// </summary>
    public async Task<OperationResult<GenotypeReport>> ReviewAsync(long id, ReviewGenotypeRequest request, CancellationToken ct = default)
    {
        if (await reports.GetByIdAsync(id, ct) is not { Status: GenotypeStatus.WaitingForReview } row) return OperationResult<GenotypeReport>.Fail("No report is waiting for review.");
        if (string.Equals(row.EnteredBy, user.UserName, StringComparison.OrdinalIgnoreCase)) return OperationResult<GenotypeReport>.Fail("A second person must review this report.");
        var note = Optional.Text(request.Note);
        if (!request.Accept && note is null) return OperationResult<GenotypeReport>.Fail("Say why the report is rejected.");
        if (request.Accept)
        {
            if (await CareGate.ProblemAsync(patients, row.PatientId, ct) is { } problem) return OperationResult<GenotypeReport>.Fail(problem);
            var codes = (await attributes.ListAsync(ct)).ToDictionary(a => a.Id, a => a.Code);
            var onFile = await OnFileAsync(row.PatientId, ct);
            List<string> added = [], differ = [];
            foreach (var f in await findings.ListAsync(f => f.GenotypeReportId == id, ct))
            {
                var code = codes.GetValueOrDefault(f.BloodAttributeDefinitionId, "?");
                if (onFile.TryGetValue(f.BloodAttributeDefinitionId, out var now))
                {
                    if (now != f.Predicted) differ.Add(code);
                    continue;
                }

                var saved = await immuno.SaveAntigenProfileAsync(row.PatientId, new(f.BloodAttributeDefinitionId, f.Predicted, "Genotype"), ct);
                if (!saved.Succeeded) return OperationResult<GenotypeReport>.Fail($"{code}: {saved.Error}");
                added.Add(code);
            }

            note = string.Join(" ", new[]
            {
                added.Count == 0 ? "No antigen was added." : $"Added {string.Join(", ", added)}.",
                differ.Count == 0 ? null : $"Not changed because the chart says the opposite: {string.Join(", ", differ)}.",
                note
            }.OfType<string>());
        }

        (row.Status, row.ReviewedBy, row.ReviewedUtc, row.ReviewNote) = (request.Accept ? GenotypeStatus.Accepted : GenotypeStatus.Rejected, user.UserName, clock.UtcNow, note!.Length > 1000 ? note[..1000] : note);
        reports.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<GenotypeReport>.Ok(row);
    }

    private async Task<Dictionary<long, AntigenResult>> OnFileAsync(long patientId, CancellationToken ct) =>
        (await profiles.ListAsync(p => p.PatientId == patientId && p.Result != AntigenResult.NotTested, ct))
            .GroupBy(p => p.BloodAttributeDefinitionId).ToDictionary(g => g.Key, g => g.OrderBy(p => p.Id).Last().Result);
}

// ---- Laboratory values ----

public sealed record LabValueDto(long Id, string Code, string Name, decimal Value, string? Unit, DateTime CollectedUtc, string Source);

public sealed record AddLabValueRequest(string Code, decimal Value, string? Unit, DateTime CollectedUtc);

public sealed class LabValueService(
    IRepository<PatientLabValue> values, IRepository<TestResult> results, IRepository<Patient> patients, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<IReadOnlyDictionary<string, string>> CodesAsync(CancellationToken ct = default) =>
        LabValueRule.Parse(await policy.GetTextAsync(FacilityPolicyKeys.LabValueCodes, LabValueRule.DefaultCodes, ct));

    /// <summary>Newest first: values other laboratories sent, values typed in, and verified results of the same codes done here.</summary>
    public async Task<IReadOnlyList<LabValueDto>> ListAsync(long patientId, int days = 90, CancellationToken ct = default)
    {
        var since = clock.UtcNow.AddDays(-Math.Clamp(days, 1, 3650));
        var codes = await CodesAsync(ct);
        var rows = (await values.ListAsync(v => v.PatientId == patientId && v.CollectedUtc >= since, ct))
            .Select(v => new LabValueDto(v.Id, v.Code, v.Name, v.Value, v.Unit, v.CollectedUtc, v.MessageControlId is null ? $"Typed in by {v.RecordedBy}" : "Laboratory system"));
        var ours = (await results.ListAsync(r => r.PatientId == patientId && r.SupersededByResultId == null && r.VerifiedUtc != null && r.VerifiedUtc >= since && (r.Status == ResultStatus.Verified || r.Status == ResultStatus.Corrected), ct))
            .Where(r => codes.ContainsKey(r.TestCode.Trim()) && LabValueRule.TryValue(r.Value, out _))
            .Select(r => new LabValueDto(0, r.TestCode, codes[r.TestCode.Trim()], decimal.Parse(r.Value, System.Globalization.CultureInfo.InvariantCulture), r.Units, r.VerifiedUtc!.Value, "Blood bank result"));
        return rows.Concat(ours).OrderByDescending(v => v.CollectedUtc).ThenByDescending(v => v.Id).ToList();
    }

    public async Task<OperationResult<PatientLabValue>> AddAsync(long patientId, AddLabValueRequest request, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, patientId, ct) is { } problem) return OperationResult<PatientLabValue>.Fail(problem);
        var codes = await CodesAsync(ct);
        if (Optional.Text(request.Code) is not { } code || !codes.TryGetValue(code, out var name)) return OperationResult<PatientLabValue>.Fail("Choose one of the facility's laboratory values.");
        if (request.CollectedUtc > clock.UtcNow.AddMinutes(5)) return OperationResult<PatientLabValue>.Fail("The collection time cannot be in the future.");
        var row = new PatientLabValue { PatientId = patientId, Code = code.ToUpperInvariant(), Name = name, Value = request.Value, Unit = Optional.Text(request.Unit), CollectedUtc = request.CollectedUtc, RecordedBy = user.UserName };
        await values.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PatientLabValue>.Ok(row);
    }

    /// <summary>Keeps a value from a message. The same code and collection time sent again replaces the first.</summary>
    public async Task RecordFromInterfaceAsync(long patientId, string code, string name, decimal value, string? unit, DateTime collectedUtc, string messageControlId, CancellationToken ct = default)
    {
        var key = code.Trim().ToUpperInvariant();
        var row = await values.FirstOrDefaultAsync(v => v.PatientId == patientId && v.Code == key && v.CollectedUtc == collectedUtc && v.MessageControlId != null, ct);
        var isNew = row is null;
        row ??= new PatientLabValue { PatientId = patientId, Code = key, CollectedUtc = collectedUtc };
        (row.Name, row.Value, row.Unit, row.MessageControlId, row.RecordedBy) = (name, value, Optional.Text(unit), messageControlId, "interface");
        if (isNew) await values.AddAsync(row, ct); else values.Update(row);
    }
}

// ---- Platelet response ----

public sealed record SavePlateletResponseRequest(long? TransfusionEventId, string? UnitNumber, DateTime TransfusedUtc, decimal CountBefore, decimal CountAfter, DateTime AfterUtc, decimal BodySurfaceArea, decimal PlateletsGiven, string? Comment);

/// <param name="Poor">Null when the facility has entered no cutoff.</param>
public sealed record PlateletResponseDto(long Id, string? UnitNumber, DateTime TransfusedUtc, decimal CountBefore, decimal CountAfter, DateTime AfterUtc, decimal BodySurfaceArea, decimal PlateletsGiven, decimal Cci, bool Early, bool? Poor, string? Comment, string RecordedBy, bool IsVoided, string? VoidReason);

public sealed record PlateletTransfusionDto(long TransfusionEventId, string UnitNumber, DateTime EndedUtc, decimal? SuggestedBefore, decimal? SuggestedAfter, DateTime? SuggestedAfterUtc);

public sealed record PlateletSheetDto(IReadOnlyList<PlateletResponseDto> Responses, IReadOnlyList<PlateletTransfusionDto> Transfusions, bool HasCutoffs, int EarlyMinutes);

public sealed class PlateletResponseService(
    IRepository<PlateletResponse> responses, IRepository<TransfusionEvent> transfusions, IInventoryRepository inventory, IRepository<ProductType> products,
    IRepository<Patient> patients, LabValueService labs, FacilityPolicyService policy, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<PlateletSheetDto> GetAsync(long patientId, CancellationToken ct = default)
    {
        var early = await policy.GetIntAsync(FacilityPolicyKeys.PlateletEarlyMinutes, 60, ct);
        var earlyCutoff = await policy.GetIntAsync(FacilityPolicyKeys.PlateletEarlyCutoff, 0, ct);
        var laterCutoff = await policy.GetIntAsync(FacilityPolicyKeys.PlateletLaterCutoff, 0, ct);
        var rows = (await responses.ListAsync(r => r.PatientId == patientId, ct)).OrderByDescending(r => r.TransfusedUtc).ThenByDescending(r => r.Id).Select(r =>
        {
            var cci = PlateletResponseRule.Cci(r.CountBefore, r.CountAfter, r.BodySurfaceArea, r.PlateletsGiven);
            var isEarly = PlateletResponseRule.IsEarly(r.TransfusedUtc, r.AfterUtc, early);
            return new PlateletResponseDto(r.Id, r.UnitNumber, r.TransfusedUtc, r.CountBefore, r.CountAfter, r.AfterUtc, r.BodySurfaceArea, r.PlateletsGiven, cci, isEarly,
                r.VoidedUtc is null ? PlateletResponseRule.IsPoor(cci, isEarly, earlyCutoff, laterCutoff) : null, r.Comment, r.RecordedBy, r.VoidedUtc is not null, r.VoidReason);
        }).ToList();
        return new PlateletSheetDto(rows, await TransfusionsAsync(patientId, ct), earlyCutoff > 0 || laterCutoff > 0, early);
    }

    public async Task<OperationResult<PlateletResponse>> AddAsync(long patientId, SavePlateletResponseRequest request, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, patientId, ct) is { } problem) return OperationResult<PlateletResponse>.Fail(problem);
        if (PlateletResponseRule.Problem(request.CountBefore, request.CountAfter, request.BodySurfaceArea, request.PlateletsGiven, request.TransfusedUtc, request.AfterUtc, clock.UtcNow) is { } wrong) return OperationResult<PlateletResponse>.Fail(wrong);
        if (request.TransfusionEventId is long eventId && (await transfusions.GetByIdAsync(eventId, ct))?.PatientId != patientId) return OperationResult<PlateletResponse>.Fail("That transfusion does not belong to this patient.");
        var row = new PlateletResponse
        {
            PatientId = patientId, TransfusionEventId = request.TransfusionEventId, UnitNumber = Optional.Text(request.UnitNumber), TransfusedUtc = request.TransfusedUtc, CountBefore = request.CountBefore,
            CountAfter = request.CountAfter, AfterUtc = request.AfterUtc, BodySurfaceArea = request.BodySurfaceArea, PlateletsGiven = request.PlateletsGiven, Comment = Optional.Text(request.Comment), RecordedBy = user.UserName
        };
        await responses.AddAsync(row, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PlateletResponse>.Ok(row);
    }

    public async Task<OperationResult<PlateletResponse>> VoidAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<PlateletResponse>.Fail("A reason is required.");
        if (await responses.GetByIdAsync(id, ct) is not { VoidedUtc: null } row) return OperationResult<PlateletResponse>.Fail("Platelet response not found.");
        (row.VoidedUtc, row.VoidedBy, row.VoidReason) = (clock.UtcNow, user.UserName, why);
        responses.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<PlateletResponse>.Ok(row);
    }

    /// <summary>Platelet units given in the last 30 days, with counts on file on either side of each.</summary>
    private async Task<IReadOnlyList<PlateletTransfusionDto>> TransfusionsAsync(long patientId, CancellationToken ct)
    {
        var since = clock.UtcNow.AddDays(-30);
        var events = (await transfusions.ListAsync(t => t.PatientId == patientId && (t.StopUtc ?? t.StartUtc) >= since, ct)).OrderByDescending(t => t.StopUtc ?? t.StartUtc).ToList();
        if (events.Count == 0) return [];
        var platelets = (await products.ListAsync(p => p.ComponentClass == ComponentClass.Platelets, ct)).Select(p => p.Id).ToHashSet();
        var counts = (await labs.ListAsync(patientId, 31, ct)).Where(v => v.Name.Contains("platelet", StringComparison.OrdinalIgnoreCase)).ToList();
        var rows = new List<PlateletTransfusionDto>();
        foreach (var t in events)
        {
            if (await inventory.GetUnitAsync(t.BloodProductId, ct) is not { } unit || !platelets.Contains(unit.ProductTypeId)) continue;
            var start = (t.StartUtc ?? t.StopUtc)!.Value;
            var stop = (t.StopUtc ?? t.StartUtc)!.Value;
            var before = counts.FirstOrDefault(v => v.CollectedUtc <= start && v.CollectedUtc >= start.AddHours(-24));
            var after = counts.LastOrDefault(v => v.CollectedUtc >= stop && v.CollectedUtc <= stop.AddHours(24));
            rows.Add(new PlateletTransfusionDto(t.Id, unit.UnitNumber, stop, before?.Value, after?.Value, after?.CollectedUtc));
        }

        return rows;
    }
}

// ---- Care plans ----

public sealed record SaveCarePlanRequest(string Reason, long ProductTypeId, int Quantity, int IntervalDays, DateOnly NextDue, string? Instructions);

public sealed record CarePlanDto(long Id, long PatientId, string Mrn, string PatientName, string BloodType, string Reason, long ProductTypeId, string Product, int Quantity, int IntervalDays, DateOnly NextDue, DueState Due, string? Instructions, IReadOnlyList<string> Antibodies, string SavedBy, bool IsActive, string? EndReason);

public sealed class CarePlanService(
    IRepository<TransfusionCarePlan> plans, IRepository<Patient> patients, IRepository<ProductType> products, IRepository<PatientBloodTypeHistory> types, IRepository<AntibodyHistory> antibodies,
    IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public const int LeadDays = 7;

    public async Task<IReadOnlyList<CarePlanDto>> ListForPatientAsync(long patientId, CancellationToken ct = default) => await MapAsync(await plans.ListAsync(p => p.PatientId == patientId, ct), ct);

    /// <summary>Active plans due on or before a day this many days ahead, soonest first.</summary>
    public async Task<IReadOnlyList<CarePlanDto>> ListDueAsync(int withinDays, CancellationToken ct = default)
    {
        var last = FacilityTime.Day(clock.UtcNow).AddDays(Math.Clamp(withinDays, 0, 366));
        return await MapAsync(await plans.ListAsync(p => p.EndedUtc == null && p.NextDue <= last, ct), ct);
    }

    public async Task<OperationResult<TransfusionCarePlan>> SaveAsync(long patientId, long? id, SaveCarePlanRequest request, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, patientId, ct) is { } problem) return OperationResult<TransfusionCarePlan>.Fail(problem);
        if (Optional.Text(request.Reason) is not { } reason) return OperationResult<TransfusionCarePlan>.Fail("Enter the reason for the plan.");
        if (request.Quantity is < 1 or > 50 || request.IntervalDays is < 1 or > 366) return OperationResult<TransfusionCarePlan>.Fail("Enter 1 to 50 units, every 1 to 366 days.");
        if (await products.GetByIdAsync(request.ProductTypeId, ct) is not { IsActive: true }) return OperationResult<TransfusionCarePlan>.Fail("Choose an active product.");
        var row = id is long existing ? await plans.GetByIdAsync(existing, ct) : new TransfusionCarePlan { PatientId = patientId };
        if (row is null || row.PatientId != patientId || row.EndedUtc is not null) return OperationResult<TransfusionCarePlan>.Fail("Active plan not found.");
        (row.Reason, row.ProductTypeId, row.Quantity, row.IntervalDays, row.NextDue, row.Instructions, row.SavedBy) =
            (reason, request.ProductTypeId, request.Quantity, request.IntervalDays, request.NextDue, Optional.Text(request.Instructions), user.UserName);
        if (id is null) await plans.AddAsync(row, ct); else plans.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransfusionCarePlan>.Ok(row);
    }

    /// <summary>The visit happened: the next one is due one interval after it.</summary>
    public async Task<OperationResult<TransfusionCarePlan>> TransfusedAsync(long id, DateOnly on, CancellationToken ct = default)
    {
        if (await plans.GetByIdAsync(id, ct) is not { EndedUtc: null } row) return OperationResult<TransfusionCarePlan>.Fail("Active plan not found.");
        if (on > FacilityTime.Day(clock.UtcNow)) return OperationResult<TransfusionCarePlan>.Fail("The day cannot be in the future.");
        if (on.AddDays(row.IntervalDays) <= row.NextDue) return OperationResult<TransfusionCarePlan>.Fail("The next due date is already later than that visit would set it.");
        (row.NextDue, row.SavedBy) = (on.AddDays(row.IntervalDays), user.UserName);
        plans.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransfusionCarePlan>.Ok(row);
    }

    public async Task<OperationResult<TransfusionCarePlan>> EndAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<TransfusionCarePlan>.Fail("A reason is required.");
        if (await plans.GetByIdAsync(id, ct) is not { EndedUtc: null } row) return OperationResult<TransfusionCarePlan>.Fail("Active plan not found.");
        (row.EndedUtc, row.EndedBy, row.EndReason) = (clock.UtcNow, user.UserName, why);
        plans.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<TransfusionCarePlan>.Ok(row);
    }

    private async Task<IReadOnlyList<CarePlanDto>> MapAsync(IReadOnlyList<TransfusionCarePlan> rows, CancellationToken ct)
    {
        if (rows.Count == 0) return [];
        var ids = rows.Select(r => r.PatientId).Distinct().ToList();
        var productIds = rows.Select(r => r.ProductTypeId).Distinct().ToList();
        var people = (await patients.ListAsync(p => ids.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var names = (await products.ListAsync(p => productIds.Contains(p.Id), ct)).ToDictionary(p => p.Id, p => p.Name);
        var type = (await types.ListAsync(t => ids.Contains(t.PatientId) && t.IsCurrent, ct)).GroupBy(t => t.PatientId).ToDictionary(g => g.Key, g => g.OrderBy(t => t.Id).Last().BloodType.ToString());
        var found = (await antibodies.ListAsync(a => ids.Contains(a.PatientId) && a.IsActive, ct)).ToLookup(a => a.PatientId, a => a.AntibodySpecificity);
        var today = FacilityTime.Day(clock.UtcNow);
        return rows.OrderBy(r => r.EndedUtc is not null).ThenBy(r => r.NextDue).ThenBy(r => r.Id).Select(r => new CarePlanDto(
            r.Id, r.PatientId, people[r.PatientId].MedicalRecordNumber, $"{people[r.PatientId].LastName}, {people[r.PatientId].FirstName}", type.GetValueOrDefault(r.PatientId, "No type on file"),
            r.Reason, r.ProductTypeId, names.GetValueOrDefault(r.ProductTypeId, "?"), r.Quantity, r.IntervalDays, r.NextDue, DueRule.State(r.NextDue, today, LeadDays), r.Instructions,
            found[r.PatientId].Distinct(StringComparer.Ordinal).ToList(), r.SavedBy, r.EndedUtc is null, r.EndReason)).ToList();
    }
}

// ---- Adsorption ----

public sealed record SaveAdsorptionRequest(long? SpecimenId, AdsorptionKind Kind, string Cells, string? CellTreatment, int TimesAdsorbed, string? AdsorbedPlasmaResult, string? Comment);

public sealed record AdsorptionDto(long Id, long? SpecimenId, string? AccessionNumber, AdsorptionKind Kind, string Cells, string? CellTreatment, int TimesAdsorbed, string? AdsorbedPlasmaResult, string? Comment, DatElutionWorkupStatus Status, string RecordedBy, DateTime RecordedUtc, string? CompletedBy, DateTime? CompletedUtc, string? VoidedBy, string? VoidReason);

/// <param name="LastTransfusedUtc">Shown because the patient's own cells may be mixed with transfused ones.</param>
public sealed record AdsorptionSheetDto(DateTime? LastTransfusedUtc, IReadOnlyList<AdsorptionDto> Workups);

public sealed class AdsorptionService(
    IRepository<AdsorptionWorkup> workups, IRepository<Patient> patients, IRepository<Specimen> specimens, IRepository<TransfusionEvent> transfusions, IUnitOfWork unitOfWork, IClock clock, ICurrentUser user)
{
    public async Task<AdsorptionSheetDto> GetAsync(long patientId, CancellationToken ct = default)
    {
        var rows = await workups.ListAsync(w => w.PatientId == patientId, ct);
        var ids = rows.Select(r => r.SpecimenId).OfType<long>().Distinct().ToList();
        var names = (await specimens.ListAsync(s => ids.Contains(s.Id), ct)).ToDictionary(s => s.Id, s => s.AccessionNumber);
        var last = (await transfusions.ListAsync(t => t.PatientId == patientId, ct)).Max(t => t.StopUtc ?? t.StartUtc);
        return new AdsorptionSheetDto(last, rows.OrderByDescending(r => r.Id).Select(r => new AdsorptionDto(r.Id, r.SpecimenId, r.SpecimenId is long id ? names.GetValueOrDefault(id) : null, r.Kind, r.Cells, r.CellTreatment, r.TimesAdsorbed, r.AdsorbedPlasmaResult, r.Comment, r.Status, r.RecordedBy, r.CreatedUtc, r.CompletedBy, r.CompletedUtc, r.VoidedBy, r.VoidReason)).ToList());
    }

    public async Task<OperationResult<AdsorptionWorkup>> SaveAsync(long patientId, long? id, SaveAdsorptionRequest request, CancellationToken ct = default)
    {
        if (await CareGate.ProblemAsync(patients, patientId, ct) is { } problem) return OperationResult<AdsorptionWorkup>.Fail(problem);
        if (await CareGate.SpecimenProblemAsync(specimens, request.SpecimenId, patientId, ct) is { } specimenProblem) return OperationResult<AdsorptionWorkup>.Fail(specimenProblem);
        if (Optional.Text(request.Cells) is not { } cells) return OperationResult<AdsorptionWorkup>.Fail("Enter the cells used.");
        if (request.TimesAdsorbed is < 1 or > 20) return OperationResult<AdsorptionWorkup>.Fail("Enter how many times the plasma was adsorbed, 1 to 20.");
        var row = id is long existing ? await workups.GetByIdAsync(existing, ct) : new AdsorptionWorkup { PatientId = patientId };
        if (row is null || row.PatientId != patientId || row.Status != DatElutionWorkupStatus.Open) return OperationResult<AdsorptionWorkup>.Fail("Open adsorption not found.");
        (row.SpecimenId, row.Kind, row.Cells, row.CellTreatment, row.TimesAdsorbed, row.AdsorbedPlasmaResult, row.Comment, row.RecordedBy) =
            (request.SpecimenId, request.Kind, cells, Optional.Text(request.CellTreatment), request.TimesAdsorbed, Optional.Text(request.AdsorbedPlasmaResult), Optional.Text(request.Comment), user.UserName);
        if (id is null) await workups.AddAsync(row, ct); else workups.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AdsorptionWorkup>.Ok(row);
    }

    public async Task<OperationResult<AdsorptionWorkup>> CompleteAsync(long id, CancellationToken ct = default)
    {
        if (await workups.GetByIdAsync(id, ct) is not { Status: DatElutionWorkupStatus.Open } row) return OperationResult<AdsorptionWorkup>.Fail("Open adsorption not found.");
        if (row.AdsorbedPlasmaResult is null) return OperationResult<AdsorptionWorkup>.Fail("Record what the adsorbed plasma showed before completing.");
        (row.Status, row.CompletedBy, row.CompletedUtc) = (DatElutionWorkupStatus.Completed, user.UserName, clock.UtcNow);
        workups.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AdsorptionWorkup>.Ok(row);
    }

    public async Task<OperationResult<AdsorptionWorkup>> VoidAsync(long id, string? reason, CancellationToken ct = default)
    {
        if (Optional.Text(reason) is not { } why) return OperationResult<AdsorptionWorkup>.Fail("A reason is required.");
        if (await workups.GetByIdAsync(id, ct) is not { } row || row.Status == DatElutionWorkupStatus.Voided) return OperationResult<AdsorptionWorkup>.Fail("Adsorption not found.");
        (row.Status, row.VoidedBy, row.VoidedUtc, row.VoidReason) = (DatElutionWorkupStatus.Voided, user.UserName, clock.UtcNow, why);
        workups.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<AdsorptionWorkup>.Ok(row);
    }
}
