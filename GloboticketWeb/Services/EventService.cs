using GloboticketWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace GloboticketWeb.Services;

public class EventService : IEventService
{
    private readonly GloboticketDbContext _context;

    public EventService(GloboticketDbContext context)
    {
        _context = context;
    }

    public async Task<bool> AreSeatsAvailableAsync(int eventId, int numberOfSeats)
    {
        var eventEntity = await _context.Events.FindAsync(eventId);
        if (eventEntity is null)
        {
            return false;
        }

        // TODO: Implement actual seat availability logic
        // This is a placeholder - you'll need to add seat tracking to your domain model
        return true;
    }

    public async Task<Event?> GetEventAsync(int eventId)
    {
        return await _context.Events.FindAsync(eventId);
    }

    public async Task<List<Event>> GetTopEventsAsync(int count = 10)
    {
        return await _context.Events
            .OrderBy(e => e.Date)
            .Take(count)
            .ToListAsync();
    }

    // Legacy sync methods - kept for backward compatibility
    [Obsolete("Use AreSeatsAvailableAsync instead")]
    public bool AreSeatsAvailable(int eventId, int numberOfSeats)
    {
        return AreSeatsAvailableAsync(eventId, numberOfSeats).GetAwaiter().GetResult();
    }

    [Obsolete("Use GetEventAsync instead")]
    public Event GetEvent(int eventId)
    {
        return GetEventAsync(eventId).GetAwaiter().GetResult() 
            ?? throw new KeyNotFoundException($"Event {eventId} not found");
    }
}
