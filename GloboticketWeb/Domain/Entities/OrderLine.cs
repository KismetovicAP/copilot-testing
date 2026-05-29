namespace GloboticketWeb.Domain.Entities;

using GloboticketWeb.Domain.Common;
using GloboticketWeb.Domain.ValueObjects;

/// <summary>
/// Represents a line item in an order (ticket purchase)
/// </summary>
public sealed class OrderLine : Entity
{
    public int EventId { get; private set; }
    public string EventName { get; private set; }
    public int NumberOfSeats { get; private set; }
    public Money PricePerSeat { get; private set; }
    public Money TotalPrice { get; private set; }

    // Private constructor for EF Core
    private OrderLine() 
    {
        EventName = string.Empty;
        PricePerSeat = Money.Zero;
        TotalPrice = Money.Zero;
    }

    private OrderLine(int eventId, string eventName, int numberOfSeats, Money pricePerSeat)
    {
        if (numberOfSeats <= 0)
            throw new ArgumentException("Number of seats must be positive", nameof(numberOfSeats));

        if (string.IsNullOrWhiteSpace(eventName))
            throw new ArgumentException("Event name is required", nameof(eventName));

        EventId = eventId;
        EventName = eventName;
        NumberOfSeats = numberOfSeats;
        PricePerSeat = pricePerSeat;
        TotalPrice = pricePerSeat * numberOfSeats;
    }

    public static OrderLine Create(int eventId, string eventName, int numberOfSeats, Money pricePerSeat)
    {
        return new OrderLine(eventId, eventName, numberOfSeats, pricePerSeat);
    }
}
