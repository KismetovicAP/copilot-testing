namespace GloboticketWeb.Application.Orders.Commands.CreateOrder;

using MediatR;
using GloboticketWeb.Application.Common;

/// <summary>
/// Command to create a new order
/// </summary>
public sealed record CreateOrderCommand : IRequest<Result<int>>
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required string PaymentMethod { get; init; }
    public string? CreditCardNumber { get; init; }
    public string? CreditCardType { get; init; }
    public DateOnly? CreditCardExpiry { get; init; }
    public string? CreditCardName { get; init; }
    public string? DiscountCode { get; init; }
    public required List<OrderTicketDto> Tickets { get; init; }
}

public sealed record OrderTicketDto
{
    public required int EventId { get; init; }
    public required int NumberOfSeats { get; init; }
}
