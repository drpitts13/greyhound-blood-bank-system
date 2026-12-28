using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Patients;

public sealed record DuplicateCandidateDto(PatientDto First, PatientDto Second, string Reason);

public sealed record NotDuplicateRequest(long FirstPatientId, long SecondPatientId, string Reason);

/// <summary>Lists records that may be the same person. Merging stays with <see cref="PatientMergeService"/>.</summary>
public sealed class DuplicatePatientService
{
    public const int MaxPairs = 200;

    private readonly IRepository<Patient> _patients;
    private readonly IRepository<DuplicatePatientReview> _reviews;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;

    public DuplicatePatientService(
        IRepository<Patient> patients,
        IRepository<DuplicatePatientReview> reviews,
        IUnitOfWork unitOfWork,
        IClock clock,
        ICurrentUser currentUser)
    {
        _patients = patients;
        _reviews = reviews;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DuplicateCandidateDto>> FindAsync(CancellationToken ct = default)
    {
        var patients = (await _patients.ListAsync(p => p.Status != PatientStatus.Merged, ct)).ToDictionary(p => p.Id);
        var decided = (await _reviews.ListAsync(ct)).Select(r => (r.FirstPatientId, r.SecondPatientId)).ToHashSet();
        return DuplicatePatientRule.Find(patients.Values.Select(p =>
                new DuplicatePatientRule.Person(p.Id, p.LastName, p.FirstName, p.DateOfBirth, p.Sex)))
            .Where(f => !decided.Contains((f.First.Id, f.Second.Id)))
            .Take(MaxPairs)
            .Select(f => new DuplicateCandidateDto(
                PatientDto.From(patients[f.First.Id]), PatientDto.From(patients[f.Second.Id]), f.Reason))
            .ToList();
    }

    public async Task<OperationResult<bool>> MarkNotDuplicateAsync(NotDuplicateRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<bool>.Fail("Say how you know these are different people.");
        }

        var (first, second) = (Math.Min(request.FirstPatientId, request.SecondPatientId), Math.Max(request.FirstPatientId, request.SecondPatientId));
        if (first == second || await _patients.GetByIdAsync(first, ct) is null || await _patients.GetByIdAsync(second, ct) is null)
        {
            return OperationResult<bool>.Fail("Two different patients are required.");
        }

        if (!await _reviews.AnyAsync(r => r.FirstPatientId == first && r.SecondPatientId == second, ct))
        {
            await _reviews.AddAsync(new DuplicatePatientReview
            {
                FirstPatientId = first,
                SecondPatientId = second,
                Reason = request.Reason.Trim(),
                ReviewedBy = _currentUser.UserName,
                ReviewedUtc = _clock.UtcNow
            }, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return OperationResult<bool>.Ok(true);
    }
}
