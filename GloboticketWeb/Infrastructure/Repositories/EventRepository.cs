namespace GloboticketWeb.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using GloboticketWeb.Domain.Entities;
using GloboticketWeb.Domain.Repositories;
using GloboticketWeb.Infrastructure.Adapters;

/// <summary>
/// EF Core implementation of IEventRepository
/// TEMPORARY: Uses legacy DbContext until full migration is complete
/// </summary>
public sealed class EventRepository : IEventRepository
{
    private readonly GloboticketDbContext _legacyContext;

    public EventRepository(GloboticketDbContext legacyContext)
    {
        _legacyContext = legacyContext;
    }

    public async Task<Event?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var legacyEvent = await _legacyContext.Events.FindAsync(new object[] { id }, cancellationToken);
        return legacyEvent is null ? null : LegacyModelAdapter.ToDomainEvent(legacyEvent);
    }

    public async Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var legacyEvents = await _legacyContext.Events.ToListAsync(cancellationToken);
        return legacyEvents.Select(LegacyModelAdapter.ToDomainEvent).ToList();
    }

    public async Task<IReadOnlyList<Event>> GetUpcomingEventsAsync(CancellationToken cancellationToken = default)
    {
        var legacyEvents = await _legacyContext.Events
            .Where(e => e.Date >= DateTime.UtcNow)
            .OrderBy(e => e.Date)
            .ToListAsync(cancellationToken);

        return legacyEvents.Select(LegacyModelAdapter.ToDomainEvent).ToList();
    }

    public async Task AddAsync(Event @event, CancellationToken cancellationToken = default)
    {
        var legacyEvent = LegacyModelAdapter.ToLegacyEvent(@event);
        await _legacyContext.Events.AddAsync(legacyEvent, cancellationToken);
    }

    public Task UpdateAsync(Event @event, CancellationToken cancellationToken = default)
    {
        var legacyEvent = LegacyModelAdapter.ToLegacyEvent(@event);
        _legacyContext.Events.Update(legacyEvent);
        return Task.CompletedTask;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _legacyContext.SaveChangesAsync(cancellationToken);
    }
}
