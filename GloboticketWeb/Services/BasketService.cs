using GloboticketWeb.Models;
using Microsoft.Extensions.Logging;

namespace GloboticketWeb.Services;

public class BasketService : IBasketService
{
    private const int MaxSeatsPerTicket = 10;

    private readonly GloboticketDbContext _context;
    private readonly Dictionary<string, List<Ticket>> _sessionBaskets = new();
    private readonly ILogger<BasketService> _logger;

    public BasketService(GloboticketDbContext context, ILogger<BasketService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Ticket>> GetBasketItems(string sessionId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                _logger.LogWarning("GetBasketItems called with null or empty session ID");
                return new List<Ticket>();
            }

            if (_sessionBaskets.TryGetValue(sessionId, out var basketItems))
            {
                _logger.LogInformation("Retrieved {Count} basket items for session {SessionId}", 
                    basketItems.Count, sessionId);
                return basketItems;
            }

            _logger.LogInformation("No basket found for session {SessionId}", sessionId);
            return new List<Ticket>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving basket items for session {SessionId}", sessionId);
            return new List<Ticket>();
        }
    }

    public async Task<BasketResult> AddToBasket(string sessionId, int eventId, int numberOfSeats)
    {
        try
        {
            // Step 1: Validate session ID
            var sessionValidation = ValidateSessionId(sessionId);
            if (!sessionValidation.isValid)
            {
                return BasketResult.Failed(sessionValidation.errorMessage);
            }

            // Step 2: Validate number of seats
            var seatsValidation = ValidateNumberOfSeats(numberOfSeats);
            if (!seatsValidation.isValid)
            {
                return BasketResult.Failed(seatsValidation.errorMessage);
            }

            // Step 3: Initialize basket if needed
            if (!_sessionBaskets.ContainsKey(sessionId))
            {
                _sessionBaskets[sessionId] = new List<Ticket>();
                _logger.LogInformation("Created new basket for session {SessionId}", sessionId);
            }

            // Step 4: Retrieve event from database
            var @event = await _context.Events.FindAsync(eventId);
            if (@event is null)
            {
                return BasketResult.Failed($"Event with ID {eventId} not found");
            }

            // Step 5: Validate event
            var eventValidation = ValidateEvent(@event);
            if (!eventValidation.isValid)
            {
                return BasketResult.Failed(eventValidation.errorMessage);
            }

            // Step 6: Create and add ticket
            var ticket = new Ticket
            {
                Event = @event,
                EventId = @event.Id,
                NumberOfSeats = numberOfSeats,
                Price = @event.TicketPrice
            };

            _sessionBaskets[sessionId].Add(ticket);

            _logger.LogInformation(
                "Added ticket for event {EventId} with {Seats} seats to basket for session {SessionId}", 
                eventId, numberOfSeats, sessionId);

            return BasketResult.Successful();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error adding to basket: SessionId={SessionId}, EventId={EventId}, Seats={Seats}", 
                sessionId, eventId, numberOfSeats);
            return BasketResult.Failed("An unexpected error occurred while adding to basket");
        }
    }

    public async Task<BasketResult> RemoveFromBasket(string sessionId, int ticketId)
    {
        try
        {
            // Step 1: Validate session ID
            var sessionValidation = ValidateSessionId(sessionId);
            if (!sessionValidation.isValid)
            {
                return BasketResult.Failed(sessionValidation.errorMessage);
            }

            // Step 2: Check if basket exists
            if (!_sessionBaskets.TryGetValue(sessionId, out var basketItems))
            {
                _logger.LogWarning("Attempted to remove from non-existent basket for session {SessionId}", 
                    sessionId);
                return BasketResult.Failed("Basket not found");
            }

            // Step 3: Find and remove ticket
            var ticketToRemove = basketItems.FirstOrDefault(t => t.Id == ticketId);
            if (ticketToRemove is null)
            {
                _logger.LogWarning(
                    "Ticket {TicketId} not found in basket for session {SessionId}", 
                    ticketId, sessionId);
                return BasketResult.Failed("Ticket not found in basket");
            }

            basketItems.Remove(ticketToRemove);

            _logger.LogInformation(
                "Removed ticket {TicketId} from basket for session {SessionId}", 
                ticketId, sessionId);

            return BasketResult.Successful();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Error removing from basket: SessionId={SessionId}, TicketId={TicketId}", 
                sessionId, ticketId);
            return BasketResult.Failed("An unexpected error occurred while removing from basket");
        }
    }

    public async Task<BasketResult> ClearBasket(string sessionId)
    {
        try
        {
            // Step 1: Validate session ID
            var sessionValidation = ValidateSessionId(sessionId);
            if (!sessionValidation.isValid)
            {
                return BasketResult.Failed(sessionValidation.errorMessage);
            }

            // Step 2: Remove basket
            var removed = _sessionBaskets.Remove(sessionId);

            if (removed)
            {
                _logger.LogInformation("Cleared basket for session {SessionId}", sessionId);
            }
            else
            {
                _logger.LogInformation("No basket to clear for session {SessionId}", sessionId);
            }

            return BasketResult.Successful();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing basket for session {SessionId}", sessionId);
            return BasketResult.Failed("An unexpected error occurred while clearing basket");
        }
    }

    public async Task<decimal> GetBasketTotal(string sessionId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                _logger.LogWarning("GetBasketTotal called with null or empty session ID");
                return 0;
            }

            if (_sessionBaskets.TryGetValue(sessionId, out var basketItems))
            {
                var total = basketItems.Sum(item => item.Price * item.NumberOfSeats);
                _logger.LogInformation(
                    "Calculated basket total {Total:C} for session {SessionId}", 
                    total, sessionId);
                return total;
            }

            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating basket total for session {SessionId}", sessionId);
            return 0;
        }
    }

    public async Task<int> GetBasketItemCount(string sessionId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                _logger.LogWarning("GetBasketItemCount called with null or empty session ID");
                return 0;
            }

            if (_sessionBaskets.TryGetValue(sessionId, out var basketItems))
            {
                var count = basketItems.Sum(item => item.NumberOfSeats);
                _logger.LogInformation(
                    "Calculated basket item count {Count} for session {SessionId}", 
                    count, sessionId);
                return count;
            }

            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating basket item count for session {SessionId}", sessionId);
            return 0;
        }
    }

    // Private validation methods
    private static (bool isValid, string errorMessage) ValidateSessionId(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return (false, "Session ID is required");
        }

        return (true, string.Empty);
    }

    private static (bool isValid, string errorMessage) ValidateNumberOfSeats(int numberOfSeats)
    {
        if (numberOfSeats < 0)
        {
            return (false, "Number of seats cannot be negative");
        }

        if (numberOfSeats > MaxSeatsPerTicket)
        {
            return (false, $"Cannot add more than {MaxSeatsPerTicket} seats per ticket");
        }

        return (true, string.Empty);
    }

    private static (bool isValid, string errorMessage) ValidateEvent(Event @event)
    {
        if (@event is null)
        {
            return (false, "Event cannot be null");
        }

        if (@event.Date < DateTime.Now)
        {
            return (false, $"Event '{@event.Name}' has already occurred");
        }

        if (@event.TicketPrice < 0)
        {
            return (false, "Event ticket price cannot be negative");
        }

        return (true, string.Empty);
    }
}

/// <summary>
/// Result object for basket operations.
/// </summary>
public record BasketResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }

    public static BasketResult Successful() => 
        new() { Success = true };

    public static BasketResult Failed(string errorMessage) => 
        new() { Success = false, ErrorMessage = errorMessage };
}