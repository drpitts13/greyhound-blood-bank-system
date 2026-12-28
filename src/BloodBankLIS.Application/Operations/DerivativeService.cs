using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Bench;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Application.Operations;

public sealed record SaveDerivativeProductRequest(string Code, string Name, string UnitOfIssue, int MinimumOnHand, bool IsActive);

public sealed record ReceiveDerivativeRequest(long ProductId, string LotNumber, string? Manufacturer, DateOnly ExpiresOn, int Quantity);

/// <summary>Both identifiers must match the chart before anything is given out.</summary>
public sealed record DispenseDerivativeRequest(long LotId, string Mrn, string DateOfBirth, int Quantity, string DispensedTo);

/// <param name="Quantity">How many leave the lot. For a correction, the number counted on the shelf.</param>
public sealed record DerivativeStockRequest(DerivativeMoveKind Kind, int Quantity, string Reason);

public sealed record DerivativeLotDto(long Id, string LotNumber, string? Manufacturer, DateOnly ExpiresOn, int QuantityOnHand, string? HoldReason, bool IsExpired);

public sealed record DerivativeProductDto(long Id, string Code, string Name, string UnitOfIssue, int MinimumOnHand, bool IsActive, int UsableOnHand, bool IsLow, IReadOnlyList<DerivativeLotDto> Lots);

public sealed record DerivativeMoveDto(DateTime MovedUtc, string MovedBy, DerivativeMoveKind Kind, int Change, int QuantityAfter, string? Reason);

public sealed record DerivativeRecipientDto(long DispenseId, long PatientId, string PatientName, string Mrn, int Quantity, int QuantityReturned, string DispensedTo, DateTime DispensedUtc, string DispensedBy);

public sealed record DerivativeLotDetailDto(DerivativeLotDto Lot, string ProductName, string UnitOfIssue, IReadOnlyList<DerivativeRecipientDto> Recipients, IReadOnlyList<DerivativeMoveDto> Moves);

/// <summary>
/// Stock of derivatives kept by lot and quantity. It traces each lot to the patients who got it. It
/// does not check a dose or decide who should get a product.
/// </summary>
public sealed class DerivativeService(
    IRepository<DerivativeProduct> products, IRepository<DerivativeLot> lots, IRepository<DerivativeMove> moves, IRepository<DerivativeDispense> dispenses, IRepository<Patient> patients,
    IUnitOfWork unitOfWork, IClock clock, ICurrentUser currentUser)
{
    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow);

    public async Task<IReadOnlyList<DerivativeProductDto>> ListAsync(bool includeInactive, CancellationToken ct = default)
    {
        var byProduct = (await lots.ListAsync(ct)).ToLookup(l => l.DerivativeProductId);
        return (await products.ListAsync(ct)).Where(p => includeInactive || p.IsActive || byProduct[p.Id].Any(l => l.QuantityOnHand > 0)).OrderBy(p => p.Name).Select(p =>
        {
            var usable = byProduct[p.Id].Where(l => DerivativeRule.IsUsable(l, Today)).Sum(l => l.QuantityOnHand);
            return new DerivativeProductDto(p.Id, p.Code, p.Name, p.UnitOfIssue, p.MinimumOnHand, p.IsActive, usable, p.IsActive && usable < p.MinimumOnHand,
                byProduct[p.Id].Where(l => l.QuantityOnHand > 0).OrderBy(l => l.ExpiresOn).ThenBy(l => l.Id).Select(ToDto).ToList());
        }).ToList();
    }

    public async Task<DerivativeLotDetailDto?> GetLotAsync(long lotId, CancellationToken ct = default)
    {
        var lot = await lots.GetByIdAsync(lotId, ct);
        if (lot is null) return null;
        var product = await products.GetByIdAsync(lot.DerivativeProductId, ct);
        var given = await dispenses.ListAsync(d => d.LotId == lotId, ct);
        var ids = given.Select(d => d.PatientId).Distinct().ToList();
        var people = (await patients.ListAsync(p => ids.Contains(p.Id), ct)).ToDictionary(p => p.Id);
        return new(ToDto(lot), product?.Name ?? "—", product?.UnitOfIssue ?? "",
            given.OrderByDescending(d => d.DispensedUtc).Select(d => new DerivativeRecipientDto(d.Id, d.PatientId, PatientText.Name(people.GetValueOrDefault(d.PatientId)),
                people.GetValueOrDefault(d.PatientId)?.MedicalRecordNumber ?? "—", d.Quantity, d.QuantityReturned, d.DispensedTo, d.DispensedUtc, d.DispensedBy)).ToList(),
            (await moves.ListAsync(m => m.LotId == lotId, ct)).OrderByDescending(m => m.Id).Select(m => new DerivativeMoveDto(m.MovedUtc, m.MovedBy, m.Kind, m.Change, m.QuantityAfter, m.Reason)).ToList());
    }

    /// <summary>Finds lots by number, including empty ones, to answer a recall.</summary>
    public async Task<IReadOnlyList<DerivativeLotDto>> FindLotsAsync(string? lotNumber, CancellationToken ct = default)
    {
        var text = lotNumber?.Trim().ToUpperInvariant() ?? string.Empty;
        return text.Length == 0 ? [] : (await lots.ListAsync(l => l.LotNumber.Contains(text), ct)).OrderBy(l => l.LotNumber).Take(50).Select(ToDto).ToList();
    }

    public async Task<OperationResult<DerivativeProduct>> SaveProductAsync(long? id, SaveDerivativeProductRequest request, CancellationToken ct = default)
    {
        var code = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (code.Length == 0 || string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.UnitOfIssue)) return OperationResult<DerivativeProduct>.Fail("Enter a code, a name, and what one item is.");
        if (request.MinimumOnHand < 0) return OperationResult<DerivativeProduct>.Fail("The minimum cannot be negative.");
        if (await products.AnyAsync(p => p.Code == code && p.Id != (id ?? 0), ct)) return OperationResult<DerivativeProduct>.Fail("Another product has that code.");
        var row = id is null ? new DerivativeProduct() : await products.GetByIdAsync(id.Value, ct);
        if (row is null) return OperationResult<DerivativeProduct>.Fail("Product not found.");
        (row.Code, row.Name, row.UnitOfIssue, row.MinimumOnHand, row.IsActive) = (code, request.Name.Trim(), request.UnitOfIssue.Trim(), request.MinimumOnHand, request.IsActive);
        if (id is null) await products.AddAsync(row, ct);
        else products.Update(row);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DerivativeProduct>.Ok(row);
    }

    public async Task<OperationResult<DerivativeLot>> ReceiveAsync(ReceiveDerivativeRequest request, CancellationToken ct = default)
    {
        var number = request.LotNumber?.Trim().ToUpperInvariant() ?? string.Empty;
        if (await products.GetByIdAsync(request.ProductId, ct) is not { IsActive: true }) return OperationResult<DerivativeLot>.Fail("Choose a product that is in use.");
        if (number.Length == 0) return OperationResult<DerivativeLot>.Fail("Enter the lot number.");
        if (request.Quantity is < 1 or > 100_000) return OperationResult<DerivativeLot>.Fail("Enter how many arrived.");
        if (request.ExpiresOn < Today) return OperationResult<DerivativeLot>.Fail("This lot has already expired.");
        var lot = await lots.FirstOrDefaultAsync(l => l.DerivativeProductId == request.ProductId && l.LotNumber == number, ct);
        if (lot is not null && lot.ExpiresOn != request.ExpiresOn) return OperationResult<DerivativeLot>.Fail($"Lot {number} is on file with the expiry {lot.ExpiresOn:yyyy-MM-dd}. Check the label.");
        if (lot is null)
        {
            lot = new DerivativeLot { DerivativeProductId = request.ProductId, LotNumber = number, Manufacturer = Optional.Text(request.Manufacturer), ExpiresOn = request.ExpiresOn };
            await lots.AddAsync(lot, ct);
        }

        return await ChangeAsync(lot, DerivativeMoveKind.Received, request.Quantity, null, null, ct);
    }

    public async Task<OperationResult<DerivativeLot>> DispenseAsync(DispenseDerivativeRequest request, CancellationToken ct = default)
    {
        var lot = await lots.GetByIdAsync(request.LotId, ct);
        if (lot is null) return OperationResult<DerivativeLot>.Fail("Lot not found.");
        if (DerivativeRule.TakeProblem(lot, request.Quantity, Today) is { } problem) return OperationResult<DerivativeLot>.Fail(problem);
        var mrn = request.Mrn?.Trim() ?? string.Empty;
        var patient = mrn.Length == 0 ? null : await patients.FirstOrDefaultAsync(p => p.MedicalRecordNumber == mrn, ct);
        if (patient is null) return OperationResult<DerivativeLot>.Fail("No patient has that MRN.");
        if (patient.Status == PatientStatus.Merged) return OperationResult<DerivativeLot>.Fail("That record was merged. Use the patient's current MRN.");
        var identity = PatientIdentityMatchRule.Evaluate(patient.MedicalRecordNumber, patient.DateOfBirth, patient.LastName, patient.FirstName,
            new(IdentityTokenType.MedicalRecordNumber, mrn), new(IdentityTokenType.DateOfBirth, request.DateOfBirth ?? string.Empty));
        if (identity.Severity == RuleSeverity.HardStop) return OperationResult<DerivativeLot>.Fail(identity.Message);
        if (string.IsNullOrWhiteSpace(request.DispensedTo)) return OperationResult<DerivativeLot>.Fail("Enter who took it, or where it went.");
        var dispense = new DerivativeDispense
        {
            LotId = lot.Id, PatientId = patient.Id, Quantity = request.Quantity, DispensedTo = request.DispensedTo.Trim(), DispensedUtc = clock.UtcNow, DispensedBy = currentUser.UserName
        };
        await dispenses.AddAsync(dispense, ct);
        return await ChangeAsync(lot, DerivativeMoveKind.Dispensed, -request.Quantity, null, dispense, ct);
    }

    public async Task<OperationResult<DerivativeLot>> ReturnAsync(long dispenseId, int quantity, string? reason, CancellationToken ct = default)
    {
        var dispense = await dispenses.GetByIdAsync(dispenseId, ct);
        if (dispense is null) return OperationResult<DerivativeLot>.Fail("That record was not found.");
        if (quantity < 1 || quantity > dispense.Quantity - dispense.QuantityReturned) return OperationResult<DerivativeLot>.Fail($"Up to {dispense.Quantity - dispense.QuantityReturned} can come back.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult<DerivativeLot>.Fail("Say why it came back and that it was stored correctly.");
        dispense.QuantityReturned += quantity;
        dispenses.Update(dispense);
        return await ChangeAsync((await lots.GetByIdAsync(dispense.LotId, ct))!, DerivativeMoveKind.Returned, quantity, reason, dispense, ct);
    }

    public async Task<OperationResult<DerivativeLot>> AdjustAsync(long lotId, DerivativeStockRequest request, CancellationToken ct = default)
    {
        var lot = await lots.GetByIdAsync(lotId, ct);
        if (lot is null) return OperationResult<DerivativeLot>.Fail("Lot not found.");
        if (string.IsNullOrWhiteSpace(request.Reason)) return OperationResult<DerivativeLot>.Fail("Give a reason.");
        switch (request.Kind)
        {
            case DerivativeMoveKind.SentToWard:
                return DerivativeRule.TakeProblem(lot, request.Quantity, Today) is { } problem
                    ? OperationResult<DerivativeLot>.Fail(problem)
                    : await ChangeAsync(lot, request.Kind, -request.Quantity, request.Reason, null, ct);
            case DerivativeMoveKind.Discarded:
                return request.Quantity < 1 || request.Quantity > lot.QuantityOnHand
                    ? OperationResult<DerivativeLot>.Fail($"Discard 1 to {lot.QuantityOnHand}.")
                    : await ChangeAsync(lot, request.Kind, -request.Quantity, request.Reason, null, ct);
            case DerivativeMoveKind.Corrected:
                return request.Quantity < 0 || request.Quantity == lot.QuantityOnHand
                    ? OperationResult<DerivativeLot>.Fail("Enter the number counted, if it differs.")
                    : await ChangeAsync(lot, request.Kind, request.Quantity - lot.QuantityOnHand, request.Reason, null, ct);
            default:
                return OperationResult<DerivativeLot>.Fail("Choose what happened.");
        }
    }

    /// <summary>Puts a lot on hold with a reason, or takes the hold off when the reason is blank.</summary>
    public async Task<OperationResult<DerivativeLot>> HoldAsync(long lotId, string? reason, CancellationToken ct = default)
    {
        var lot = await lots.GetByIdAsync(lotId, ct);
        if (lot is null) return OperationResult<DerivativeLot>.Fail("Lot not found.");
        lot.HoldReason = Optional.Text(reason);
        lots.Update(lot);
        await unitOfWork.SaveChangesAsync(ct);
        return OperationResult<DerivativeLot>.Ok(lot);
    }

    private DerivativeLotDto ToDto(DerivativeLot l) => new(l.Id, l.LotNumber, l.Manufacturer, l.ExpiresOn, l.QuantityOnHand, l.HoldReason, l.ExpiresOn < Today);

    private async Task<OperationResult<DerivativeLot>> ChangeAsync(DerivativeLot lot, DerivativeMoveKind kind, int change, string? reason, DerivativeDispense? dispense, CancellationToken ct)
    {
        lot.QuantityOnHand += change;
        if (lot.Id != 0) lots.Update(lot);
        await moves.AddAsync(new DerivativeMove
        {
            Lot = lot, Kind = kind, Change = change, QuantityAfter = lot.QuantityOnHand, Dispense = dispense, Reason = Optional.Text(reason), MovedUtc = clock.UtcNow, MovedBy = currentUser.UserName
        }, ct);
        try
        {
            // The lot carries a row version, so two people taking the last items cannot both succeed.
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (InventoryConcurrency.AsFailure<DerivativeLot>(ex) is not null)
        {
            return OperationResult<DerivativeLot>.Fail("Someone else changed this lot. Refresh and try again.");
        }

        return OperationResult<DerivativeLot>.Ok(lot);
    }
}
