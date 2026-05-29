namespace GloboticketWeb.Domain.ValueObjects;

using GloboticketWeb.Domain.Common;

/// <summary>
/// Payment information value object
/// </summary>
public sealed class PaymentInfo : ValueObject
{
    public string PaymentMethod { get; private set; }
    public string? CreditCardNumber { get; private set; }
    public string? CreditCardType { get; private set; }
    public DateOnly? CreditCardExpiry { get; private set; }
    public string? CreditCardName { get; private set; }
    public string? PaypalAddress { get; private set; }
    public string? GooglePayEmail { get; private set; }

    private PaymentInfo(
        string paymentMethod,
        string? creditCardNumber = null,
        string? creditCardType = null,
        DateOnly? creditCardExpiry = null,
        string? creditCardName = null,
        string? paypalAddress = null,
        string? googlePayEmail = null)
    {
        PaymentMethod = paymentMethod;
        CreditCardNumber = creditCardNumber;
        CreditCardType = creditCardType;
        CreditCardExpiry = creditCardExpiry;
        CreditCardName = creditCardName;
        PaypalAddress = paypalAddress;
        GooglePayEmail = googlePayEmail;
    }

    public static PaymentInfo CreateCreditCard(
        string cardholderName,
        string cardNumber,
        string cardType,
        DateOnly expiry)
    {
        if (string.IsNullOrWhiteSpace(cardholderName))
            throw new ArgumentException("Cardholder name is required", nameof(cardholderName));

        if (string.IsNullOrWhiteSpace(cardNumber))
            throw new ArgumentException("Card number is required", nameof(cardNumber));

        return new PaymentInfo(
            "CreditCard",
            cardNumber,
            cardType,
            expiry,
            cardholderName);
    }

    public static PaymentInfo CreatePayPal(string paypalAddress)
    {
        if (string.IsNullOrWhiteSpace(paypalAddress))
            throw new ArgumentException("PayPal address is required", nameof(paypalAddress));

        return new PaymentInfo("PayPal", paypalAddress: paypalAddress);
    }

    public static PaymentInfo CreateGooglePay(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Google Pay email is required", nameof(email));

        return new PaymentInfo("GooglePay", googlePayEmail: email);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return PaymentMethod;
        yield return CreditCardNumber;
        yield return PaypalAddress;
        yield return GooglePayEmail;
    }

    // EF Core constructor
    private PaymentInfo() { }
}
