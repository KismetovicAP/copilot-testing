namespace GloboticketWeb.Infrastructure.Repositories;

using Microsoft.EntityFrameworkCore;
using GloboticketWeb.Domain.Entities;
using GloboticketWeb.Domain.Repositories;
using GloboticketWeb.Infrastructure.Adapters;

/// <summary>
/// EF Core implementation of IOrderRepository
/// TEMPORARY: Uses legacy DbContext until full migration is complete
/// </summary>
public sealed class OrderRepository : IOrderRepository
{
    private readonly GloboticketDbContext _legacyContext;

    public OrderRepository(GloboticketDbContext legacyContext)
    {
        _legacyContext = legacyContext;
    }

    public async Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var legacyOrder = await _legacyContext.Orders
            .Include(o => o.Tickets)
                .ThenInclude(t => t.Event)
            .Include(o => o.CustomerDetails)
            .Include(o => o.PaymentInfo)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (legacyOrder is null)
            return null;

        return LegacyModelAdapter.ToDomainOrder(legacyOrder);
    }

    public async Task<IReadOnlyList<Order>> GetByCustomerEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var legacyOrders = await _legacyContext.Orders
            .Include(o => o.Tickets)
                .ThenInclude(t => t.Event)
            .Include(o => o.CustomerDetails)
            .Include(o => o.PaymentInfo)
            .Where(o => o.CustomerDetails.Email == email)
            .ToListAsync(cancellationToken);

        return legacyOrders.Select(LegacyModelAdapter.ToDomainOrder).ToList();
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        var legacyOrder = LegacyModelAdapter.ToLegacyOrder(order);
        await _legacyContext.Orders.AddAsync(legacyOrder, cancellationToken);
    }

    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        var legacyOrder = LegacyModelAdapter.ToLegacyOrder(order);
        _legacyContext.Orders.Update(legacyOrder);
        return Task.CompletedTask;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _legacyContext.SaveChangesAsync(cancellationToken);
    }
}
