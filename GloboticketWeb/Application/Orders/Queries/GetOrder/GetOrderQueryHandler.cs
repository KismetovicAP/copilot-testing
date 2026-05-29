namespace GloboticketWeb.Application.Orders.Queries.GetOrder;

using MediatR;
using Microsoft.EntityFrameworkCore;
using GloboticketWeb.Application.Common;

/// <summary>
/// Handler for GetOrderQuery
/// TEMPORARY: Uses legacy DbContext until full migration is complete
/// </summary>
public sealed class GetOrderQueryHandler : IRequestHandler<GetOrderQuery, Result<OrderDto?>>
{
    private readonly GloboticketDbContext _dbContext;

    public GetOrderQueryHandler(GloboticketDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<OrderDto?>> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Tickets)
                .ThenInclude(t => t.Event)
            .Include(o => o.CustomerDetails)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null)
        {
            return Result<OrderDto?>.Success(null);
        }

        var orderDto = new OrderDto
        {
            Id = order.Id,
            CustomerName = $"{order.CustomerDetails.FirstName} {order.CustomerDetails.LastName}",
            CustomerEmail = order.CustomerDetails.Email,
            TotalAmount = order.TotalPrice,
            Currency = "USD",
            DiscountCode = order.DiscountCode,
            Status = (Domain.Enums.OrderStatus)order.Status,
            CreatedAt = DateTime.UtcNow, // Not stored in legacy model
            PaidAt = order.Status == Models.OrderStatus.Paid ? DateTime.UtcNow : null,
            OrderLines = order.Tickets.Select(t => new OrderLineDto
            {
                Id = t.Id,
                EventId = t.EventId,
                EventName = t.Event.Name,
                NumberOfSeats = t.NumberOfSeats,
                PricePerSeat = t.Price,
                TotalPrice = t.Price * t.NumberOfSeats
            }).ToList()
        };

        return Result<OrderDto?>.Success(orderDto);
    }
}
