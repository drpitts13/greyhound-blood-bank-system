using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compliance;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Reporting;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.Patients;

public sealed record UploadHistoryRequest(string BatchName, string Csv);

public sealed record ReviewHistoryRequest(IReadOnlyList<long> RowIds, bool Accept, string? Reason);

public sealed record ReviewHistoryResult(int Done, IReadOnlyList<string> NotDone);

public sealed record HistoricalImportRowDto(
    long Id, string BatchName, int LineNumber, string MedicalRecordNumber, string LastName, string FirstName,
    string DateOfBirth, string? Sex, string? AboRh, string? Antibodies, string? Requirements, string? Comment,
    HistoricalImportStatus Status, string UploadedBy, string? ReviewedBy, long? PatientId,
    bool PatientExists, IReadOnlyList<string> Problems, IReadOnlyList<string> Notes);

/// <summary>
/// Brings blood types, antibodies, and requirements over from an earlier system. Nothing reaches a
/// chart until a person accepts the row. An imported blood type is history only: it never becomes
/// the current type, so issue still needs a type tested here.
/// </summary>
public sealed class HistoricalImportService
{
    public const int MaxRows = 5000;

    private readonly IRepository<HistoricalImportRow> _rows;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<PatientBloodTypeHistory> _bloodTypes;
    private readonly IRepository<AntibodyHistory> _antibodies;
    private readonly IRepository<SpecialTransfusionRequirement> _requirements;
    private readonly IRepository<BloodAttributeDefinition> _attributes;
    private readonly IRepository<SpecialRequirementDefinition> _definitions;
    private readonly FacilityPolicyService _policy;
    private readonly IAuditWriter _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public HistoricalImportService(
        IRepository<HistoricalImportRow> rows,
        IRepository<Patient> patients,
        IRepository<PatientBloodTypeHistory> bloodTypes,
        IRepository<AntibodyHistory> antibodies,
        IRepository<SpecialTransfusionRequirement> requirements,
        IRepository<BloodAttributeDefinition> attributes,
        IRepository<SpecialRequirementDefinition> definitions,
        FacilityPolicyService policy,
        IAuditWriter audit,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser)
    {
        _rows = rows;
        _patients = patients;
        _bloodTypes = bloodTypes;
        _antibodies = antibodies;
        _requirements = requirements;
        _attributes = attributes;
        _definitions = definitions;
        _policy = policy;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    /// <summary>Holds the rows for review. A file with a wrong heading or a row of the wrong width is refused whole.</summary>
    public async Task<OperationResult<int>> UploadAsync(UploadHistoryRequest request, CancellationToken ct = default)
    {
        var batch = (request.BatchName ?? string.Empty).Trim();
        if (batch.Length is 0 or > 100)
        {
            return OperationResult<int>.Fail("Name this import (up to 100 characters), such as the old system and date.");
        }

        if (await _rows.AnyAsync(r => r.BatchName == batch, ct))
        {
            return OperationResult<int>.Fail($"An import named \"{batch}\" already exists.");
        }

        var lines = CsvReader.Parse(request.Csv ?? string.Empty);
        var columns = HistoricalImportRule.Columns;
        if (lines.Count == 0 || !lines[0].Select(c => c.Trim()).SequenceEqual(columns, StringComparer.OrdinalIgnoreCase))
        {
            return OperationResult<int>.Fail($"The first line must be the headings: {string.Join(",", columns)}");
        }

        if (lines.Count - 1 is 0 or > MaxRows)
        {
            return OperationResult<int>.Fail($"Import between 1 and {MaxRows} rows at a time.");
        }

        int[] limits = [50, 100, 100, 30, 20, 30, 1000, 1000, 1000];
        for (var i = 1; i < lines.Count; i++)
        {
            if (lines[i].Count != columns.Length)
            {
                return OperationResult<int>.Fail($"Line {i + 1} has {lines[i].Count} columns; {columns.Length} are needed. Nothing was imported.");
            }

            var tooLong = Enumerable.Range(0, limits.Length).FirstOrDefault(c => lines[i][c].Trim().Length > limits[c], -1);
            if (tooLong >= 0)
            {
                return OperationResult<int>.Fail($"Line {i + 1}: {columns[tooLong]} is longer than {limits[tooLong]} characters. Nothing was imported.");
            }
        }

        for (var i = 1; i < lines.Count; i++)
        {
            var c = lines[i].Select(v => v.Trim()).ToArray();
            await _rows.AddAsync(new HistoricalImportRow
            {
                BatchName = batch, LineNumber = i + 1, MedicalRecordNumber = c[0], LastName = c[1], FirstName = c[2],
                DateOfBirth = c[3], Sex = Blank(c[4]), AboRh = Blank(c[5]), Antibodies = Blank(c[6]),
                Requirements = Blank(c[7]), Comment = Blank(c[8]), UploadedBy = _currentUser.UserName
            }, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<int>.Ok(lines.Count - 1);

        static string? Blank(string value) => value.Length == 0 ? null : value;
    }

    public async Task<PagedResult<HistoricalImportRowDto>> ListAsync(
        HistoricalImportStatus status, int? skip, int? take, CancellationToken ct = default)
    {
        var (from, size) = PagedResult<HistoricalImportRowDto>.Clamp(skip, take);
        var total = await _rows.CountAsync(q => q.Where(r => r.Status == status), ct);
        var rows = await _rows.PageAsync(
            q => q.Where(r => r.Status == status).OrderBy(r => r.BatchName).ThenBy(r => r.LineNumber), from, size, ct);
        var catalog = await LoadCatalogAsync(ct);
        var mrns = rows.Select(r => r.MedicalRecordNumber).Distinct().ToList();
        var patients = (await _patients.ListAsync(p => mrns.Contains(p.MedicalRecordNumber), ct)).ToDictionary(p => p.MedicalRecordNumber);
        var items = new List<HistoricalImportRowDto>();
        foreach (var r in rows)
        {
            var patient = patients.GetValueOrDefault(r.MedicalRecordNumber);
            var check = Check(r, patient, catalog);
            var notes = check.Notes.ToList();
            if (status == HistoricalImportStatus.Pending && patient is not null && check.Type is AboRh type)
            {
                var current = await _bloodTypes.FirstOrDefaultAsync(h => h.PatientId == patient.Id && h.IsCurrent, ct);
                if (current is { BloodType.IsKnown: true } && current.BloodType != type)
                {
                    notes.Add($"The chart's current type is {current.BloodType}; the import says {type}. Accepting keeps both on the chart; the current type does not change. Resolve the difference before transfusing.");
                }
            }

            items.Add(new HistoricalImportRowDto(
                r.Id, r.BatchName, r.LineNumber, r.MedicalRecordNumber, r.LastName, r.FirstName, r.DateOfBirth, r.Sex, r.AboRh,
                r.Antibodies, r.Requirements, r.Comment, r.Status, r.UploadedBy, r.ReviewedBy, r.PatientId,
                patient is not null, status == HistoricalImportStatus.Pending ? check.Problems : [], notes));
        }

        return new PagedResult<HistoricalImportRowDto>(items, total, from, size);
    }

    /// <summary>Accepts or rejects rows. Each row stands alone: one that cannot be accepted stays pending and is named.</summary>
    public async Task<OperationResult<ReviewHistoryResult>> ReviewAsync(ReviewHistoryRequest request, CancellationToken ct = default)
    {
        if (request.RowIds.Count is 0 or > PagedResult<object>.MaxTake)
        {
            return OperationResult<ReviewHistoryResult>.Fail($"Choose between 1 and {PagedResult<object>.MaxTake} rows.");
        }

        if (!request.Accept && string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<ReviewHistoryResult>.Fail("A reason is required to reject a row.");
        }

        var needsSecondPerson = await _policy.GetHistoricalImportSecondReviewerAsync(ct);
        var catalog = await LoadCatalogAsync(ct);
        var (done, notDone) = (0, new List<string>());
        foreach (var id in request.RowIds.Distinct())
        {
            var row = await _rows.GetByIdAsync(id, ct);
            if (row is null || row.Status != HistoricalImportStatus.Pending)
            {
                notDone.Add($"Row {id} is no longer pending.");
                continue;
            }

            var where = $"{row.BatchName} line {row.LineNumber} ({row.MedicalRecordNumber})";
            if (request.Accept)
            {
                if (needsSecondPerson && string.Equals(row.UploadedBy, _currentUser.UserName, StringComparison.OrdinalIgnoreCase))
                {
                    notDone.Add($"{where}: someone other than the person who uploaded it must accept it.");
                    continue;
                }

                var patient = await _patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == row.MedicalRecordNumber, ct);
                var check = Check(row, patient, catalog);
                if (check.Problems.Count > 0)
                {
                    notDone.Add($"{where}: {string.Join(" ", check.Problems)}");
                    continue;
                }

                row.PatientId = await ApplyAsync(row, patient, check, ct);
                row.Status = HistoricalImportStatus.Accepted;
            }
            else
            {
                row.Status = HistoricalImportStatus.Rejected;
            }

            row.ReviewedBy = _currentUser.UserName;
            row.ReviewedUtc = _clock.UtcNow;
            row.ReviewReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            _rows.Update(row);
            await _unitOfWork.SaveChangesAsync(ct);
            done++;
        }

        return OperationResult<ReviewHistoryResult>.Ok(new ReviewHistoryResult(done, notDone));
    }

    private async Task<long> ApplyAsync(HistoricalImportRow row, Patient? patient, RowCheck check, CancellationToken ct)
    {
        if (patient is null)
        {
            patient = new Patient
            {
                MedicalRecordNumber = row.MedicalRecordNumber, LastName = row.LastName, FirstName = row.FirstName,
                DateOfBirth = check.DateOfBirth, Sex = check.Sex
            };
            await _patients.AddAsync(patient, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        var source = $"Imported from {row.BatchName}, line {row.LineNumber}.";
        var note = row.Comment is null ? source : $"{source} {row.Comment}";
        var patientId = patient.Id;
        if (check.Type is AboRh type
            && !await _bloodTypes.AnyAsync(h => h.PatientId == patientId && h.Source == BloodTypeSource.HistoricalImport
                && h.Abo == type.Abo && h.RhD == type.Rh, ct))
        {
            await _bloodTypes.AddAsync(new PatientBloodTypeHistory
            {
                PatientId = patientId, Abo = type.Abo, RhD = type.Rh,
                AboSubgroup = SpecialRequirementCatalog.DefaultSubgroup(type.Abo),
                Source = BloodTypeSource.HistoricalImport, IsCurrent = false, Reason = Trim(source, 500)
            }, ct);
        }

        var existing = (await _antibodies.ListAsync(a => a.PatientId == patientId, ct))
            .Select(a => AntibodyKey(a.AntibodySpecificity)).ToHashSet(StringComparer.Ordinal);
        foreach (var (name, definitionId) in check.Antibodies.Where(a => existing.Add(AntibodyKey(a.Name))))
        {
            await _antibodies.AddAsync(new AntibodyHistory
            {
                PatientId = patientId, AntibodySpecificity = name, BloodAttributeDefinitionId = definitionId,
                Status = AntibodyStatus.HistoricalOnly, Comment = Trim(note, 500)
            }, ct);
        }

        var active = (await _requirements.ListAsync(r => r.PatientId == patientId && r.IsActive, ct))
            .Select(r => r.RequirementDefinitionId).ToHashSet();
        foreach (var definition in check.Requirements.Where(d => active.Add(d.Id)))
        {
            await _requirements.AddAsync(new SpecialTransfusionRequirement
            {
                PatientId = patientId, RequirementDefinitionId = definition.Id,
                RequirementType = SpecialRequirementCatalog.TypeFor(definition.Code) ?? SpecialTransfusionRequirementType.Other,
                Reason = Trim(note, 500), EffectiveUtc = _clock.UtcNow, EnteredBy = _currentUser.UserName
            }, ct);
        }

        _audit.Record(AuditEventType.Create, nameof(HistoricalImportRow), row.Id,
            newValue: new { PatientId = patientId, row.AboRh, row.Antibodies, row.Requirements, row.UploadedBy },
            reason: "Historical record accepted into the chart.");
        return patientId;

        static string Trim(string text, int max) => text.Length <= max ? text : text[..max];
    }

    private sealed record Catalog(
        IReadOnlyDictionary<string, BloodAttributeDefinition> Antibodies,
        IReadOnlyDictionary<string, SpecialRequirementDefinition> Requirements);

    private sealed record RowCheck(
        DateOnly DateOfBirth, Sex Sex, AboRh? Type,
        IReadOnlyList<(string Name, long? DefinitionId)> Antibodies,
        IReadOnlyList<SpecialRequirementDefinition> Requirements,
        IReadOnlyList<string> Problems, IReadOnlyList<string> Notes);

    private async Task<Catalog> LoadCatalogAsync(CancellationToken ct)
    {
        var antibodies = new Dictionary<string, BloodAttributeDefinition>(StringComparer.Ordinal);
        foreach (var d in await _attributes.ListAsync(a => a.IsActive, ct))
        {
            antibodies.TryAdd(AntibodyKey(d.AntibodyName), d);
        }

        var requirements = new Dictionary<string, SpecialRequirementDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in await _definitions.ListAsync(d => d.IsActive, ct))
        {
            requirements.TryAdd(d.Code, d);
            requirements.TryAdd(d.Name, d);
        }

        return new Catalog(antibodies, requirements);
    }

    /// <summary>Case matters after the prefix: anti-C and anti-c are different antibodies.</summary>
    private static string AntibodyKey(string name)
    {
        var key = string.Concat(name.Where(c => !char.IsWhiteSpace(c)));
        return key.StartsWith("anti-", StringComparison.OrdinalIgnoreCase) ? key[5..] : key;
    }

    private static RowCheck Check(HistoricalImportRow row, Patient? patient, Catalog catalog)
    {
        var (problems, notes) = (new List<string>(), new List<string>());
        if (row.MedicalRecordNumber.Length == 0 || row.LastName.Length == 0 || row.FirstName.Length == 0)
        {
            problems.Add("MRN, last name, and first name are required.");
        }

        if (!HistoricalImportRule.TryDate(row.DateOfBirth, out var born)) problems.Add("Date of birth must be yyyy-MM-dd.");
        if (!HistoricalImportRule.TrySex(row.Sex, out var sex)) problems.Add($"Sex \"{row.Sex}\" is not M, F, or U.");

        AboRh? type = null;
        if (row.AboRh is not null)
        {
            if (HistoricalImportRule.TryAboRh(row.AboRh, out var parsed)) type = parsed;
            else problems.Add($"Blood type \"{row.AboRh}\" is not a full ABO/Rh.");
        }

        var antibodies = new List<(string, long?)>();
        foreach (var name in HistoricalImportRule.SplitList(row.Antibodies))
        {
            if (catalog.Antibodies.TryGetValue(AntibodyKey(name), out var definition))
            {
                antibodies.Add((definition.AntibodyName, definition.Id));
            }
            else
            {
                antibodies.Add((name, null));
                notes.Add($"\"{name}\" is not in the antibody catalog. It is kept as text, so units are not checked for that antigen.");
            }
        }

        var requirements = new List<SpecialRequirementDefinition>();
        foreach (var name in HistoricalImportRule.SplitList(row.Requirements))
        {
            if (!catalog.Requirements.TryGetValue(name, out var definition))
                problems.Add($"Requirement \"{name}\" is not in the special requirement catalog.");
            else if (definition.EnforcementKind == SpecialRequirementEnforcementKind.RequireAntigenNegative)
                problems.Add($"Requirement \"{name}\" needs an antigen; add it on the chart instead.");
            else
                requirements.Add(definition);
        }

        if (patient is not null)
        {
            if (patient.Status == PatientStatus.Merged) problems.Add("That MRN belongs to a merged record.");
            else if (patient.DateOfBirth != born
                || !string.Equals(patient.LastName, row.LastName, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(patient.FirstName, row.FirstName, StringComparison.OrdinalIgnoreCase))
            {
                problems.Add($"That MRN is {patient.LastName}, {patient.FirstName}, born {patient.DateOfBirth:yyyy-MM-dd} here. Name and date of birth must match.");
            }
        }

        if (type is null && antibodies.Count == 0 && requirements.Count == 0 && problems.Count == 0)
        {
            problems.Add("There is no blood type, antibody, or requirement to import.");
        }

        return new RowCheck(born, sex, type, antibodies, requirements, problems, notes);
    }
}
