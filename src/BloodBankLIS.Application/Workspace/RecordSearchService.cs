using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Workspace;

/// <summary>One record found by the search box. <see cref="Exact"/> is true when a whole identifier matched.</summary>
public sealed record SearchHitDto(string Kind, long Id, string Title, string Detail, string Link, bool Exact);

/// <summary>
/// Finds patients, specimens, units, and orders from one box, and keeps each user's
/// recently opened records. Finding a record grants nothing: the page it opens applies
/// its own permissions and logs its own access.
/// </summary>
public sealed class RecordSearchService
{
    public const string PatientKind = "Patient";
    public const string SpecimenKind = "Specimen";
    public const string UnitKind = "Unit";
    public const string OrderKind = "Order";

    private const int PerKind = 8;
    private const int RecentCount = 10;

    private readonly IRepository<Patient> _patients;
    private readonly IRepository<PatientIdentifier> _identifiers;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<BloodUnit> _units;
    private readonly IRepository<Order> _orders;
    private readonly IRepository<RecentItem> _recent;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public RecordSearchService(
        IRepository<Patient> patients,
        IRepository<PatientIdentifier> identifiers,
        IRepository<Specimen> specimens,
        IRepository<BloodUnit> units,
        IRepository<Order> orders,
        IRepository<RecentItem> recent,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser)
    {
        _patients = patients;
        _identifiers = identifiers;
        _specimens = specimens;
        _units = units;
        _orders = orders;
        _recent = recent;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<SearchHitDto>> SearchAsync(string? query, CancellationToken ct = default)
    {
        var text = ScanTextRule.Clean(query);
        if (text.Length < 2)
        {
            return [];
        }

        var hits = new List<SearchHitDto>();
        var din = ScanTextRule.DonationNumber(text);
        if (din is null)
        {
            hits.AddRange(await FindPatientsAsync(text, ct));
            hits.AddRange(await FindSpecimensAsync(text, ct));
            hits.AddRange(await FindOrdersAsync(text, ct));
        }

        hits.AddRange(await FindUnitsAsync(din ?? text, ct));
        return hits.OrderByDescending(h => h.Exact).ToList();
    }

    /// <summary>
    /// Filters patients by every search word, in the current name, MRN, or a prior name or MRN.
    /// </summary>
    public static IQueryable<Patient> MatchPatients(
        IQueryable<Patient> patients, IQueryable<PatientIdentifier> identifiers, string? query)
    {
        foreach (var word in ScanTextRule.Words(query))
        {
            // A word that is not a date gives an empty range, which matches no one.
            var (from, to) = PatientSearchMatch.BirthDates(word) ?? (DateOnly.MaxValue, DateOnly.MinValue);
            patients = patients.Where(p =>
                (p.DateOfBirth >= from && p.DateOfBirth <= to)
                || p.MedicalRecordNumber.ToLower().Contains(word)
                || p.LastName.ToLower().Contains(word)
                || p.FirstName.ToLower().Contains(word)
                || (p.MiddleName != null && p.MiddleName.ToLower().Contains(word))
                || identifiers.Any(i => i.PatientId == p.Id
                    && (i.IdentifierType == IdentityTokenType.PriorFullName
                        || i.IdentifierType == IdentityTokenType.PriorMedicalRecordNumber)
                    && i.Value.ToLower().Contains(word)));
        }

        return patients;
    }

    private async Task<IEnumerable<SearchHitDto>> FindPatientsAsync(string text, CancellationToken ct)
    {
        var lower = text.ToLowerInvariant();
        var rows = await _patients.PageAsync(
            q => MatchPatients(q, _identifiers.Query(), text)
                .OrderBy(p => p.MedicalRecordNumber.ToLower() == lower ? 0 : 1)
                .ThenBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.Id),
            0, PerKind, ct);
        return rows.Select(p => PatientHit(p, string.Equals(p.MedicalRecordNumber, text, StringComparison.OrdinalIgnoreCase)));
    }

    private async Task<IEnumerable<SearchHitDto>> FindSpecimensAsync(string text, CancellationToken ct)
    {
        var lower = text.ToLowerInvariant();
        var rows = await _specimens.PageAsync(
            q => q.Where(s => s.AccessionNumber.ToLower().StartsWith(lower)
                    || (s.Barcode != null && s.Barcode.ToLower() == lower))
                .OrderByDescending(s => s.CollectedUtc).ThenBy(s => s.Id),
            0, PerKind, ct);
        var names = await PatientNamesAsync(rows.Select(s => s.PatientId), ct);
        return rows.Select(s => new SearchHitDto(
            SpecimenKind, s.Id, s.AccessionNumber,
            $"{names.GetValueOrDefault(s.PatientId, $"Patient {s.PatientId}")} \u00b7 {s.Status} \u00b7 collected {s.CollectedUtc.FacilityStamp()}",
            $"/patients/{s.PatientId}?tab=specimens",
            string.Equals(s.AccessionNumber, text, StringComparison.OrdinalIgnoreCase)
                || string.Equals(s.Barcode, text, StringComparison.OrdinalIgnoreCase)));
    }

    private async Task<IEnumerable<SearchHitDto>> FindOrdersAsync(string text, CancellationToken ct)
    {
        var lower = text.ToLowerInvariant();
        var rows = await _orders.PageAsync(
            q => q.Where(o => o.OrderNumber.ToLower().StartsWith(lower)
                    || (o.FillerOrderNumber != null && o.FillerOrderNumber.ToLower() == lower))
                .OrderByDescending(o => o.OrderedUtc).ThenBy(o => o.Id),
            0, PerKind, ct);
        var names = await PatientNamesAsync(rows.Select(o => o.PatientId), ct);
        return rows.Select(o => new SearchHitDto(
            OrderKind, o.Id, o.OrderNumber,
            $"{names.GetValueOrDefault(o.PatientId, $"Patient {o.PatientId}")} \u00b7 {o.OrderName} \u00b7 {o.Status}",
            $"/patients/{o.PatientId}?tab=orders",
            string.Equals(o.OrderNumber, text, StringComparison.OrdinalIgnoreCase)
                || string.Equals(o.FillerOrderNumber, text, StringComparison.OrdinalIgnoreCase)));
    }

    private async Task<IEnumerable<SearchHitDto>> FindUnitsAsync(string text, CancellationToken ct)
    {
        var lower = text.ToLowerInvariant();
        var rows = await _units.PageAsync(
            q => q.Where(u => u.UnitNumber.ToLower().StartsWith(lower)
                    || (u.Din != null && u.Din.ToLower().StartsWith(lower)))
                .OrderBy(u => u.UnitNumber).ThenBy(u => u.Id),
            0, PerKind, ct);

        // One donation can yield several products, so a donation number alone is exact only when one unit has it.
        return rows.Select(u => UnitHit(u, rows.Count == 1
            && (string.Equals(u.UnitNumber, text, StringComparison.OrdinalIgnoreCase)
                || string.Equals(u.Din, text, StringComparison.OrdinalIgnoreCase))));
    }

    private async Task<Dictionary<long, string>> PatientNamesAsync(IEnumerable<long> ids, CancellationToken ct)
    {
        var wanted = ids.Distinct().ToList();
        return wanted.Count == 0
            ? []
            : (await _patients.ListAsync(p => wanted.Contains(p.Id), ct))
                .ToDictionary(p => p.Id, p => $"{p.LastName}, {p.FirstName}");
    }

    private static SearchHitDto PatientHit(Patient p, bool exact) => new(
        PatientKind, p.Id, $"{p.LastName}, {p.FirstName}",
        $"MRN {p.MedicalRecordNumber} \u00b7 born {p.DateOfBirth:yyyy-MM-dd}"
            + (p.Status == PatientStatus.Active ? "" : $" \u00b7 {p.Status}"),
        $"/patients/{p.Id}", exact);

    private static SearchHitDto UnitHit(BloodUnit u, bool exact) => new(
        UnitKind, u.Id, u.UnitNumber,
        $"{BloodTypeText(u)} \u00b7 {u.Status} \u00b7 expires {u.ExpiresUtc.FacilityStamp()}",
        $"/inventory/units/{u.Id}", exact);

    private static string BloodTypeText(BloodUnit u) =>
        $"{u.Abo} {(u.RhD == RhType.Positive ? "Pos" : u.RhD == RhType.Negative ? "Neg" : u.RhD.ToString())}";

    // ---- Recently opened ----

    public async Task RecordOpenedAsync(string kind, long recordId, CancellationToken ct = default)
    {
        if (kind is not (PatientKind or UnitKind))
        {
            return;
        }

        var user = _currentUser.UserName;
        var row = await _recent.FirstOrDefaultAsync(r => r.UserName == user && r.Kind == kind && r.RecordId == recordId, ct);
        if (row is null)
        {
            await _recent.AddAsync(new RecentItem { UserName = user, Kind = kind, RecordId = recordId, OpenedUtc = _clock.UtcNow }, ct);
        }
        else
        {
            row.OpenedUtc = _clock.UtcNow;
            _recent.Update(row);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>The user's last opened records, newest first, described as they are now.</summary>
    public async Task<IReadOnlyList<SearchHitDto>> ListRecentAsync(CancellationToken ct = default)
    {
        var user = _currentUser.UserName;
        var rows = await _recent.PageAsync(
            q => q.Where(r => r.UserName == user).OrderByDescending(r => r.OpenedUtc).ThenByDescending(r => r.Id),
            0, RecentCount, ct);
        var patientIds = rows.Where(r => r.Kind == PatientKind).Select(r => r.RecordId).ToList();
        var unitIds = rows.Where(r => r.Kind == UnitKind).Select(r => r.RecordId).ToList();
        var patients = (await _patients.ListAsync(p => patientIds.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        var units = (await _units.ListAsync(u => unitIds.Contains(u.Id), ct)).ToDictionary(u => u.Id);

        var hits = new List<SearchHitDto>();
        foreach (var row in rows)
        {
            if (row.Kind == PatientKind && patients.TryGetValue(row.RecordId, out var patient))
            {
                hits.Add(PatientHit(patient, exact: false));
            }
            else if (row.Kind == UnitKind && units.TryGetValue(row.RecordId, out var unit))
            {
                hits.Add(UnitHit(unit, exact: false));
            }
        }

        return hits;
    }
}
