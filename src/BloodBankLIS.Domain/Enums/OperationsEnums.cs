namespace BloodBankLIS.Domain.Enums;

public enum PickupStatus { Waiting = 0, Ready = 1, PickedUp = 2, Cancelled = 3 }

public enum VitalStage { Before = 0, During = 1, After = 2 }

/// <summary>What a physical count found for one unit or one scan.</summary>
public enum CountOutcome
{
    Found = 0,

    /// <summary>The record says the unit is here, and nobody scanned it.</summary>
    Missing = 1,

    /// <summary>Scanned here, but the record places it somewhere else.</summary>
    WrongLocation = 2,

    /// <summary>Scanned here, but the record says it left stock, such as issued or discarded.</summary>
    NotInStock = 3,

    /// <summary>The scan matches no single unit on file.</summary>
    NotRecognized = 4
}

public enum DerivativeMoveKind { Received = 0, Dispensed = 1, Returned = 2, SentToWard = 3, Discarded = 4, Corrected = 5 }
