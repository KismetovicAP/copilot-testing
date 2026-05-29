namespace GloboticketWeb.Services;

/// <summary>
/// Service for managing discount codes and calculations.
/// </summary>
public interface IDiscountService
{
    /// <summary>
    /// Checks if a discount code is valid.
    /// </summary>
    /// <param name="discountCode">The discount code to validate.</param>
    /// <returns>True if the code is valid, otherwise false.</returns>
    bool IsValidDiscountCode(string discountCode);

    /// <summary>
    /// Applies a discount to the given price.
    /// </summary>
    /// <param name="originalPrice">The original price before discount.</param>
    /// <param name="discountCode">The discount code to apply.</param>
    /// <returns>The discounted price.</returns>
    decimal ApplyDiscount(decimal originalPrice, string discountCode);
}
