namespace GloboticketWeb.Domain.Entities;

using GloboticketWeb.Domain.Common;
using GloboticketWeb.Domain.Enums;
using GloboticketWeb.Domain.Events;
using GloboticketWeb.Domain.ValueObjects;

/// <summary>
/// Order aggregate root - encapsulates all order business logic
/// </summary>
public sealed class Order : Entity
{
    private const int MaxTicketsPerOrder = 10;
    private readonly List<OrderLine> _orderLines = new();

    public CustomerInfo CustomerInfo { get; private set; }
    public PaymentInfo PaymentInfo { get; private set; }
    public Money TotalAmount { get; private set; }
    public string? DiscountCode { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? PaidAt { get; private set; }

    public IReadOnlyCollection<OrderLine> OrderLines => _orderLines.AsReadOnly();

    // Private constructor for EF Core
    private Order() 
    {
        CustomerInfo = null!;
        PaymentInfo = null!;
        TotalAmount = Money.Zero;
    }

    private Order(
        CustomerInfo customerInfo,
        PaymentInfo paymentInfo,
        string? discountCode = null)
    {
        CustomerInfo = customerInfo ?? throw new ArgumentNullException(nameof(customerInfo));
        PaymentInfo = paymentInfo ?? throw new ArgumentNullException(nameof(paymentInfo));
        DiscountCode = discountCode;
        Status = OrderStatus.Pending;
        TotalAmount = Money.Zero;
        CreatedAt = DateTime.UtcNow;

        AddDomainEvent(new OrderCreatedEvent(this));
    }

    public static Order Create(
        CustomerInfo customerInfo,
        PaymentInfo paymentInfo,
        string? discountCode = null)
    {
        return new Order(customerInfo, paymentInfo, discountCode);
    }

    /// <summary>
    /// Add a ticket to the order
    /// </summary>
    public void AddTicket(int eventId, string eventName, int numberOfSeats, Money pricePerSeat)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Cannot add tickets to a non-pending order");

        if (numberOfSeats <= 0)
            throw new ArgumentException("Number of seats must be positive", nameof(numberOfSeats));

        if (numberOfSeats > MaxTicketsPerOrder)
            throw new ArgumentException($"Cannot order more than {MaxTicketsPerOrder} tickets per order", nameof(numberOfSeats));

        var totalSeatsInOrder = _orderLines.Sum(ol => ol.NumberOfSeats) + numberOfSeats;
        if (totalSeatsInOrder > MaxTicketsPerOrder)
            throw new InvalidOperationException($"Total tickets in order would exceed maximum of {MaxTicketsPerOrder}");

        var orderLine = OrderLine.Create(eventId, eventName, numberOfSeats, pricePerSeat);
        _orderLines.Add(orderLine);

        RecalculateTotal();
    }

    /// <summary>
    /// Remove a ticket from the order
    /// </summary>
    public void RemoveTicket(int orderLineId)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Cannot remove tickets from a non-pending order");

        var orderLine = _orderLines.FirstOrDefault(ol => ol.Id == orderLineId);
        if (orderLine is null)
            throw new InvalidOperationException($"Order line {orderLineId} not found");

        _orderLines.Remove(orderLine);
        RecalculateTotal();
    }

    /// <summary>
    /// Apply a discount to the order
    /// </summary>
    public void ApplyDiscount(decimal discountPercentage)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Cannot apply discount to a non-pending order");

        if (discountPercentage < 0 || discountPercentage > 100)
            throw new ArgumentException("Discount percentage must be between 0 and 100", nameof(discountPercentage));

        TotalAmount = TotalAmount.ApplyDiscount(discountPercentage);
    }

    /// <summary>
    /// Confirm the order after validation
    /// </summary>
    public void Confirm()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm order in {Status} status");

        if (_orderLines.Count == 0)
            throw new InvalidOperationException("Cannot confirm order with no tickets");

        Status = OrderStatus.Confirmed;
        AddDomainEvent(new OrderConfirmedEvent(this));
    }

    /// <summary>
    /// Mark order as paid after successful payment
    /// </summary>
    public void MarkAsPaid()
    {
        if (Status != OrderStatus.Confirmed)
            throw new InvalidOperationException($"Cannot mark order as paid from {Status} status");

        Status = OrderStatus.Paid;
        PaidAt = DateTime.UtcNow;
        AddDomainEvent(new OrderPaidEvent(this));
    }

    /// <summary>
    /// Mark order as failed
    /// </summary>
    public void MarkAsFailed(string reason)
    {
        if (Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered)
            throw new InvalidOperationException($"Cannot mark order as failed from {Status} status");

        Status = OrderStatus.Failed;
        AddDomainEvent(new OrderFailedEvent(this, reason));
    }

    /// <summary>
    /// Cancel the order
    /// </summary>
    public void Cancel()
    {
        if (Status is OrderStatus.Shipped or OrderStatus.Delivered)
            throw new InvalidOperationException($"Cannot cancel order in {Status} status");

        Status = OrderStatus.Cancelled;
        AddDomainEvent(new OrderCancelledEvent(this));
    }

    private void RecalculateTotal()
    {
        TotalAmount = _orderLines
            .Select(ol => ol.TotalPrice)
            .Aggregate(Money.Zero, (acc, price) => acc + price);
    }
}
