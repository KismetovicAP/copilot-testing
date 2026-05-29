namespace GloboticketWeb.Application.Orders.Queries.GetOrder;

using MediatR;
using GloboticketWeb.Application.Common;

/// <summary>
/// Query to get order by ID
/// </summary>
public sealed record GetOrderQuery : IRequest<Result<OrderDto?>>
{
    public required int OrderId { get; init; }
}
