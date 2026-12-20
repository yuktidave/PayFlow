namespace PayFlow.Api.Enums;

public enum OrderStatus { Unpaid = 0, Paid = 1, Cancelled = 2 }

public enum TransactionStatus { Pending = 0, Successful = 1, Failed = 2 }

public enum PaymentMethod { Card = 0, BankTransfer = 1, Wallet = 2 }

/// <summary>Result of reconciling one successful transaction.</summary>
public enum ReconciliationStatus
{
    Unmatched = 0,      // successful payment with no order
    AmountMismatch = 1, // order found, but amounts differ
    Duplicate = 2,      // order already covered by an earlier successful payment
    Matched = 3,        // order found and amounts equal, awaiting owner sign-off
    Reconciled = 4      // signed off by a user
}

/// <summary>What the person running the simulation wants the "bank" to answer.</summary>
public enum SimulatedOutcome { Successful = 0, Failed = 1, Pending = 2, Random = 3 }
