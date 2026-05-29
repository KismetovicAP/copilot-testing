namespace GloboticketWeb.Domain.Entities;

using GloboticketWeb.Domain.Common;

/// <summary>
/// Event entity - represents a ticketed event
/// </summary>
public sealed class Event : Entity
{
    public string Name { get; private set; }
    public string Description { get; private set; }
    public decimal TicketPrice { get; private set; }
    public string Artist { get; private set; }
    public DateTime Date { get; private set; }
    public string Venue { get; private set; }
    public string ImageUrl { get; private set; }
    public int TotalSeats { get; private set; }
    public int AvailableSeats { get; private set; }

    // Private constructor for EF Core
    private Event()
    {
        Name = string.Empty;
        Description = string.Empty;
        Artist = string.Empty;
        Venue = string.Empty;
        ImageUrl = string.Empty;
    }

    private Event(
        string name,
        string description,
        decimal ticketPrice,
        string artist,
        DateTime date,
        string venue,
        string imageUrl,
        int totalSeats)
    {
        Name = name;
        Description = description;
        TicketPrice = ticketPrice;
        Artist = artist;
        Date = date;
        Venue = venue;
        ImageUrl = imageUrl;
        TotalSeats = totalSeats;
        AvailableSeats = totalSeats;
    }

    public static Event Create(
        string name,
        string description,
        decimal ticketPrice,
        string artist,
        DateTime date,
        string venue,
        string imageUrl,
        int totalSeats)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Event name is required", nameof(name));

        if (ticketPrice < 0)
            throw new ArgumentException("Ticket price cannot be negative", nameof(ticketPrice));

        if (totalSeats <= 0)
            throw new ArgumentException("Total seats must be positive", nameof(totalSeats));

        return new Event(name, description, ticketPrice, artist, date, venue, imageUrl, totalSeats);
    }

    public bool HasAvailableSeats(int requestedSeats)
    {
        return AvailableSeats >= requestedSeats;
    }

    public void ReserveSeats(int numberOfSeats)
    {
        if (numberOfSeats <= 0)
            throw new ArgumentException("Number of seats must be positive", nameof(numberOfSeats));

        if (!HasAvailableSeats(numberOfSeats))
            throw new InvalidOperationException($"Not enough seats available. Requested: {numberOfSeats}, Available: {AvailableSeats}");

        AvailableSeats -= numberOfSeats;
    }

    public void ReleaseSeats(int numberOfSeats)
    {
        if (numberOfSeats <= 0)
            throw new ArgumentException("Number of seats must be positive", nameof(numberOfSeats));

        AvailableSeats += numberOfSeats;

        if (AvailableSeats > TotalSeats)
            AvailableSeats = TotalSeats;
    }

    public bool IsInThePast()
    {
        return Date < DateTime.UtcNow;
    }
}
