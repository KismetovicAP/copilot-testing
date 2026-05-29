namespace GloboticketWeb.Application.Orders.EventHandlers;

using MediatR;
using Microsoft.Extensions.Logging;
using GloboticketWeb.Domain.Events;
using GloboticketWeb.Services;

/// <summary>
/// Handler for OrderPaidEvent - sends confirmation email
/// </summary>
public sealed class OrderPaidEventHandler : INotificationHandler<OrderPaidEventNotification>
{
    private readonly IEmailService _emailService;
    private readonly ILogger<OrderPaidEventHandler> _logger;

    public OrderPaidEventHandler(
        IEmailService emailService,
        ILogger<OrderPaidEventHandler> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    public async Task Handle(OrderPaidEventNotification notification, CancellationToken cancellationToken)
    {
        try
        {
            var order = notification.DomainEvent.Order;

            var subject = $"Order #{order.Id} Confirmation";
            var body = $@"
                <html>
                <body>
                    <h2>Thank you for your order!</h2>
                    <p>Dear {order.CustomerInfo.FullName},</p>
                    <p>Your order #{order.Id} has been confirmed and paid.</p>
                    <p>Total Amount: {order.TotalAmount}</p>
                    <h3>Order Details:</h3>
                    <ul>
                    {string.Join("", order.OrderLines.Select(ol => 
                        $"<li>{ol.EventName} - {ol.NumberOfSeats} seat(s) @ {ol.PricePerSeat} = {ol.TotalPrice}</li>"))}
                    </ul>
                    <p>Thank you for choosing Globoticket!</p>
                </body>
                </html>";

            await _emailService.SendEmailAsync(order.CustomerInfo.Email, subject, body);

            _logger.LogInformation("Confirmation email sent for order {OrderId} to {Email}",
                order.Id, order.CustomerInfo.Email);
        }
        catch (Exception ex)
        {
            // Don't throw - email failures shouldn't fail the order process
            _logger.LogError(ex, "Failed to send confirmation email for order {OrderId}",
                notification.DomainEvent.Order.Id);
        }
    }
}

/// <summary>
/// Wrapper for domain event to work with MediatR
/// </summary>
public sealed record OrderPaidEventNotification(OrderPaidEvent DomainEvent) : INotification;
