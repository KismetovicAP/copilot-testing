using Microsoft.Extensions.Logging;

namespace GloboticketWeb.Services;

/// <summary>
/// Implementation of discount service.
/// </summary>
public class DiscountService : IDiscountService
{
    private const decimal EarlyBirdDiscountPercentage = 0.10m; // 10%
    private const decimal VipDiscountPercentage = 0.20m; // 20%
    private const decimal StudentDiscountPercentage = 0.15m; // 15%

    private readonly ILogger<DiscountService> _logger;

    public DiscountService(ILogger<DiscountService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Checks if a discount code is valid.
    /// </summary>
    public bool IsValidDiscountCode(string discountCode)
    {
        if (string.IsNullOrWhiteSpace(discountCode))
        {
            return false;
        }

        var validCodes = new[] { "EARLYBIRD", "VIP2024", "STUDENT" };
        return validCodes.Contains(discountCode.ToUpperInvariant());
    }

    /// <summary>
    /// Applies a discount to the given price.
    /// </summary>
    public decimal ApplyDiscount(decimal originalPrice, string discountCode)
    {
        if (!IsValidDiscountCode(discountCode))
        {
            _logger.LogWarning("Invalid discount code attempted: {DiscountCode}", discountCode);
            return originalPrice;
        }

        var normalizedCode = discountCode.ToUpperInvariant();
        decimal discountPercentage = normalizedCode switch
        {
            "EARLYBIRD" => EarlyBirdDiscountPercentage,
            "VIP2024" => VipDiscountPercentage,
            "STUDENT" => StudentDiscountPercentage,
            _ => 0m
        };

        var discountAmount = originalPrice * discountPercentage;
        var discountedPrice = originalPrice - discountAmount;

        _logger.LogInformation(
            "Applied {DiscountCode} discount ({Percentage:P0}): ${OriginalPrice:F2} -> ${DiscountedPrice:F2}",
            normalizedCode, discountPercentage, originalPrice, discountedPrice);

        return discountedPrice;
    }
}