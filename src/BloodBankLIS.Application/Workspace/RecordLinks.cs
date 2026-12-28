using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Workspace;

/// <summary>Whether a record exists, and who may read or add notes and files on it.</summary>
public sealed class RecordLinks(
    IRepository<Patient> patients, IRepository<BloodUnit> units, IRepository<Order> orders, IRepository<ReferenceSendOut> sendOuts, IRepository<Deviation> deviations,
    IRepository<EquipmentItem> equipment, IPermissionEvaluator permissions, ICurrentUser currentUser)
{
    private static readonly string[] Bench =
        [PermissionCodes.PatientWrite, PermissionCodes.SpecimenAccession, PermissionCodes.ResultEnter, PermissionCodes.InventoryReceive, PermissionCodes.CompatibilityAllocate, PermissionCodes.IssueCreate, PermissionCodes.DeviationManage];

    public Task<bool> ExistsAsync(RecordKind kind, long id, CancellationToken ct = default) => kind switch
    {
        RecordKind.Patient => patients.AnyAsync(r => r.Id == id, ct),
        RecordKind.Unit => units.AnyAsync(r => r.Id == id, ct),
        RecordKind.Order => orders.AnyAsync(r => r.Id == id, ct),
        RecordKind.SendOut => sendOuts.AnyAsync(r => r.Id == id, ct),
        RecordKind.Deviation => deviations.AnyAsync(r => r.Id == id, ct),
        RecordKind.Equipment => equipment.AnyAsync(r => r.Id == id, ct),
        _ => Task.FromResult(false)
    };

    /// <summary>Deviations are read only by those who manage them. Every other kind can be read by anyone signed in, as its page can.</summary>
    public async Task<bool> MayReadAsync(RecordKind kind, CancellationToken ct = default) =>
        kind != RecordKind.Deviation || await HasAnyAsync([PermissionCodes.DeviationManage], ct);

    public Task<bool> MayWriteAsync(RecordKind kind, CancellationToken ct = default) =>
        kind == RecordKind.Procedure ? Task.FromResult(false) : HasAnyAsync(kind == RecordKind.Deviation ? [PermissionCodes.DeviationManage] : kind == RecordKind.Equipment ? [.. Bench, PermissionCodes.AdminConfigEdit] : Bench, ct);

    private async Task<bool> HasAnyAsync(string[] codes, CancellationToken ct)
    {
        foreach (var code in codes)
            if (await permissions.HasPermissionAsync(currentUser.UserName, code, ct)) return true;
        return false;
    }
}
