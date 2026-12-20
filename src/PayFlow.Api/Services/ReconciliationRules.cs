using PayFlow.Api.Enums;

namespace PayFlow.Api.Services;

/// <summary>
/// The reconciliation decision in one pure function (no database), so it is easy to read and unit test.
/// </summary>
public static class ReconciliationRules
{
    /// <param name="receivedAmount">Amount of the successful payment.</param>
    /// <param name="expectedAmount">Amount of the linked order, or null when the payment has no order.</param>
    /// <param name="isDuplicate">True when an earlier successful payment already covers the same order.</param>
    public static ReconciliationStatus Classify(decimal receivedAmount, decimal? expectedAmount, bool isDuplicate)
    {
        if (expectedAmount is null) return ReconciliationStatus.Unmatched;
        if (isDuplicate) return ReconciliationStatus.Duplicate;
        return receivedAmount == expectedAmount.Value
            ? ReconciliationStatus.Matched
            : ReconciliationStatus.AmountMismatch;
    }
}
