using GloboticketWeb.Models;

namespace GloboticketWeb.Services;

/// <summary>
/// Service for processing payments.
/// </summary>
public interface IPaymentProcessor
{
    /// <summary>
    /// Processes a payment for the given amount.
    /// </summary>
    /// <param name="amount">The amount to charge.</param>
    /// <param name="paymentInfo">The payment information.</param>
    /// <exception cref="PaymentException">Thrown when payment processing fails.</exception>
    Task ProcessPayment(decimal amount, Payment paymentInfo);
}