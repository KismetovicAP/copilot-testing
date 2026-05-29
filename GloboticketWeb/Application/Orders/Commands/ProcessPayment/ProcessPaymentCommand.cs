namespace GloboticketWeb.Application.Orders.Commands.ProcessPayment;

using MediatR;
using GloboticketWeb.Application.Common;

/// <summary>
/// Command to process payment for an order
/// </summary>
public sealed record ProcessPaymentCommand : IRequest<Result>
{
    public required int OrderId { get; init; }
}
