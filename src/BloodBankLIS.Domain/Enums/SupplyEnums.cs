namespace BloodBankLIS.Domain.Enums;

public enum UnitOfferKind { Transfer = 0, SupplierReturn = 1 }

public enum UnitOfferStatus { Open = 0, Accepted = 1, Declined = 2, Withdrawn = 3, Shipped = 4 }

public enum DiscrepancyKind { Short = 0, Extra = 1, WrongProduct = 2, Damaged = 3, Temperature = 4, Label = 5, Paperwork = 6, Other = 7 }

public enum ClaimStatus { None = 0, Claimed = 1, Credited = 2, Refused = 3 }

public enum SupplyKind { Reagent = 0, Bag = 1, Filter = 2, Other = 3 }

public enum SupplyMoveKind { Received = 0, Used = 1, Discarded = 2, Counted = 3 }
