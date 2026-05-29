namespace GloboticketWeb.Application.Orders.Queries.GetOrder;

using GloboticketWeb.Domain.Enums;

/// <summary>
/// DTO for Order
/// </summary>
public sealed record OrderDto
{
    public required int Id { get; init; }
    public required string CustomerName { get; init; }
    public required string CustomerEmail { get; init; }
    public required decimal TotalAmount { get; init; }
    public required string Currency { get; init; }
    public string? DiscountCode { get; init; }
    public required OrderStatus Status { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? PaidAt { get; init; }
    public required List<OrderLineDto> OrderLines { get; init; }
}

public sealed record OrderLineDto
{
    public required int Id { get; init; }
    public required int EventId { get; init; }
    public required string EventName { get; init; }
    public required int NumberOfSeats { get; init; }
    public required decimal PricePerSeat { get; init; }
    public required decimal TotalPrice { get; init; }
}
