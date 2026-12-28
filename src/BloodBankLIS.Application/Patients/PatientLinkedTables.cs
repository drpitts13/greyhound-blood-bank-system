using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;

namespace BloodBankLIS.Application.Patients;

/// <summary>Records that a merge moves by changing the patient, and nothing else.</summary>
public sealed class PatientLinkedTables
{
    private readonly IReadOnlyDictionary<string, ITable> _tables;

    public PatientLinkedTables(
        IRepository<AntibodyTiter> titers,
        IRepository<ReferenceSendOut> sendOuts,
        IRepository<CriticalResultNotice> notices,
        IRepository<SurgicalCase> surgicalCases,
        IRepository<MassiveTransfusionEvent> mtpEvents,
        IRepository<BloodPickupRequest> pickups,
        IRepository<TransfusionVital> vitals,
        IRepository<DerivativeDispense> derivatives,
        IRepository<RecordNote>? notes = null,
        IRepository<RecordFile>? files = null,
        IRepository<TransfusionConsent>? consents = null,
        IRepository<MaternalLink>? maternalLinks = null,
        IRepository<CordBloodWorkup>? cordWorkups = null,
        IRepository<GenotypeReport>? genotypes = null,
        IRepository<PlateletResponse>? plateletResponses = null,
        IRepository<PatientLabValue>? labValues = null,
        IRepository<TransfusionCarePlan>? carePlans = null,
        IRepository<AdsorptionWorkup>? adsorptions = null,
        IRepository<SpecimenRejection>? specimenRejections = null)
    {
        _tables = new ITable[] 
        {
            For(titers), For(sendOuts), For(notices), For(surgicalCases), For(mtpEvents), For(pickups), For(vitals), For(derivatives)
        }
        .Concat(notes is null ? [] : [ForLinked(notes)])
        .Concat(files is null ? [] : [ForLinked(files)])
        .Concat(Maybe(consents))
        .Concat(Maybe(maternalLinks))
        .Concat(Maybe(cordWorkups))
        .Concat(Maybe(genotypes))
        .Concat(Maybe(plateletResponses))
        .Concat(Maybe(labValues))
        .Concat(Maybe(carePlans))
        .Concat(Maybe(adsorptions))
        .Concat(Maybe(specimenRejections))
        .ToDictionary(t => t.Name, StringComparer.Ordinal);
    }

    public bool Handles(string entityType) => _tables.ContainsKey(entityType);

    /// <summary>Moves every row from one patient to the other and returns what moved.</summary>
    public async Task<IReadOnlyList<(string EntityType, long Id)>> MoveAllAsync(long fromPatientId, long toPatientId, CancellationToken ct)
    {
        var moved = new List<(string, long)>();
        foreach (var table in _tables.Values)
        {
            moved.AddRange((await table.MoveAsync(fromPatientId, toPatientId, ct)).Select(id => (table.Name, id)));
        }

        return moved;
    }

    /// <summary>True when the row is gone, belongs to someone else, or was edited after the merge.</summary>
    public Task<bool> ChangedAsync(string entityType, long id, long patientId, DateTime mergedUtc, CancellationToken ct) =>
        _tables[entityType].ChangedAsync(id, patientId, mergedUtc, ct);

    public Task AssignAsync(string entityType, long id, long patientId, CancellationToken ct) =>
        _tables[entityType].AssignAsync(id, patientId, ct);

    private static ITable For<T>(IRepository<T> repository) where T : BaseEntity, IPatientOwned => new Table<T>(repository);

    private static ITable[] Maybe<T>(IRepository<T>? repository) where T : BaseEntity, IPatientOwned => repository is null ? [] : [For(repository)];

    private static ITable ForLinked<T>(IRepository<T> repository) where T : BaseEntity, IRecordLinked => new LinkedTable<T>(repository);

    private interface ITable
    {
        string Name { get; }

        Task<List<long>> MoveAsync(long from, long to, CancellationToken ct);

        Task<bool> ChangedAsync(long id, long patientId, DateTime mergedUtc, CancellationToken ct);

        Task AssignAsync(long id, long patientId, CancellationToken ct);
    }

    /// <summary>Notes and files on the patient. Those on a unit, order, or other record follow that record.</summary>
    private sealed class LinkedTable<T>(IRepository<T> repository) : ITable where T : BaseEntity, IRecordLinked
    {
        public string Name => typeof(T).Name;

        public async Task<List<long>> MoveAsync(long from, long to, CancellationToken ct)
        {
            var ids = (await repository.ListAsync(r => r.Kind == RecordKind.Patient && r.RecordId == from, ct)).Select(r => r.Id).ToList();
            foreach (var id in ids) await AssignAsync(id, to, ct);
            return ids;
        }

        public async Task<bool> ChangedAsync(long id, long patientId, DateTime mergedUtc, CancellationToken ct) =>
            await repository.GetByIdAsync(id, ct) is not { } row || row.RecordId != patientId || row.ModifiedUtc > mergedUtc;

        public async Task AssignAsync(long id, long patientId, CancellationToken ct)
        {
            if (await repository.GetByIdAsync(id, ct) is not { } row) return;
            row.RecordId = patientId;
            repository.Update(row);
        }
    }

    private sealed class Table<T>(IRepository<T> repository) : ITable where T : BaseEntity, IPatientOwned
    {
        public string Name => typeof(T).Name;

        public async Task<List<long>> MoveAsync(long from, long to, CancellationToken ct)
        {
            var ids = (await repository.ListAsync(r => r.PatientId == from, ct)).Select(r => r.Id).ToList();
            foreach (var id in ids) await AssignAsync(id, to, ct);
            return ids;
        }

        public async Task<bool> ChangedAsync(long id, long patientId, DateTime mergedUtc, CancellationToken ct) =>
            await repository.GetByIdAsync(id, ct) is not { } row || row.PatientId != patientId || row.ModifiedUtc > mergedUtc;

        public async Task AssignAsync(long id, long patientId, CancellationToken ct)
        {
            if (await repository.GetByIdAsync(id, ct) is not { } row) return;
            row.PatientId = patientId;
            repository.Update(row);
        }
    }
}
