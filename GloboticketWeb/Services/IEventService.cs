using GloboticketWeb.Models;
namespace GloboticketWeb.Services;

public interface IEventService
{
    Task<List<Event>> GetTopEventsAsync(int count = 10);

    // New async methods
    Task<bool> AreSeatsAvailableAsync(int eventId, int numberOfSeats);
    Task<Event?> GetEventAsync(int eventId);

    // Legacy sync methods - kept for backward compatibility
    bool AreSeatsAvailable(int eventId, int numberOfSeats);
    Event GetEvent(int eventId);
}
