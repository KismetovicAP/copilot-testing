namespace GloboticketWeb.Application.Orders.Commands.CreateOrder;

using MediatR;
using Microsoft.Extensions.Logging;
using GloboticketWeb.Application.Common;
using GloboticketWeb.Services;
using GloboticketWeb.Models;

/// <summary>
/// Handler for CreateOrderCommand
/// TEMPORARY: Uses legacy services until full migration is complete
/// </summary>
public sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Result<int>>
{
    private readonly IOrderService _orderService;
    private readonly IEventService _eventService;
    private readonly ILogger<CreateOrderCommandHandler> _logger;

    public CreateOrderCommandHandler(
        IOrderService orderService,
        IEventService eventService,
        ILogger<CreateOrderCommandHandler> logger)
    {
        _orderService = orderService;
        _eventService = eventService;
        _logger = logger;
    }

    public async Task<Result<int>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Create legacy order model
            var order = new Order
            {
                CustomerDetails = new Customer
                {
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    Email = request.Email
                },
                PaymentInfo = new Payment
                {
                    PaymentMethod = request.PaymentMethod,
                    CreditCardNumber = request.CreditCardNumber,
                    CreditCardType = request.CreditCardType,
                    CreditCardExpiry = request.CreditCardExpiry,
                    CreditCardName = request.CreditCardName
                },
                DiscountCode = request.DiscountCode,
                Tickets = new List<Ticket>()
            };

            // Add tickets
            foreach (var ticketDto in request.Tickets)
            {
                var @event = await _eventService.GetEventAsync(ticketDto.EventId);
                if (@event is null)
                {
                    return Result<int>.Failure($"Event {ticketDto.EventId} not found");
                }

                if (@event.Date < DateTime.Now)
                {
                    return Result<int>.Failure($"Event '{@event.Name}' has already occurred");
                }

                if (!await _eventService.AreSeatsAvailableAsync(ticketDto.EventId, ticketDto.NumberOfSeats))
                {
                    return Result<int>.Failure($"Not enough seats available for event '{@event.Name}'");
                }

                order.Tickets.Add(new Ticket
                {
                    NumberOfSeats = ticketDto.NumberOfSeats,
                    Price = @event.TicketPrice,
                    EventId = @event.Id,
                    Event = @event
                });
            }

            // Process order using legacy service
            var result = await _orderService.ProcessOrder(order);

            if (result.Success)
            {
                _logger.LogInformation("Order {OrderId} created successfully via CQRS command for {Email}",
                    order.Id, request.Email);
                return Result<int>.Success(order.Id);
            }
            else
            {
                return Result<int>.Failure(result.ErrorMessage ?? "Unknown error");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating order for {Email}", request.Email);
            return Result<int>.Failure("An unexpected error occurred. Please try again later.");
        }
    }
}
