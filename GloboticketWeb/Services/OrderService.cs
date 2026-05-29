using GloboticketWeb.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GloboticketWeb.Services;

public class OrderService : IOrderService
{
    private const int MaxTicketsPerOrder = 10;

    private readonly IDiscountService _discountService;
    private readonly IEventService _eventService;
    private readonly GloboticketDbContext _dbContext;
    private readonly IPaymentProcessor _paymentProcessor;
    private readonly IEmailService _emailService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IDiscountService discountService, 
        IEventService eventService,
        IPaymentProcessor paymentProcessor,
        GloboticketDbContext dbContext,
        IEmailService emailService,
        ILogger<OrderService> logger)
    {
        _discountService = discountService;
        _eventService = eventService;
        _dbContext = dbContext;
        _paymentProcessor = paymentProcessor;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<OrderResult> ProcessOrder(Order order)
    {
        try
        {
            // Step 1: Validate order
            var validationResult = await ValidateOrderAsync(order);
            if (!validationResult.isValid)
            {
                return OrderResult.Failed(validationResult.errorMessage);
            }

            // Step 2: Calculate total with tickets validation
            var (ticketsValid, totalPrice, ticketError) = ValidateAndCalculateTickets(order.Tickets);
            if (!ticketsValid)
            {
                return OrderResult.Failed(ticketError);
            }

            // Step 3: Apply discount if available
            if (!string.IsNullOrEmpty(order.DiscountCode) && 
                _discountService.IsValidDiscountCode(order.DiscountCode))
            {
                totalPrice = _discountService.ApplyDiscount(totalPrice, order.DiscountCode);
            }

            order.TotalPrice = totalPrice;
            order.Status = OrderStatus.Confirmed;

            // Step 4: Process payment
            await _paymentProcessor.ProcessPayment(order.TotalPrice, order.PaymentInfo);
            order.Status = OrderStatus.Paid;

            // Step 5: Prepare tickets for database save
            // Set EventId from Event navigation property and clear Event to avoid tracking conflicts
            foreach (var ticket in order.Tickets)
            {
                if (ticket.Event is not null)
                {
                    ticket.EventId = ticket.Event.Id;
                    ticket.Event = null!;
                }
            }

            // Step 6: Save to database
            _dbContext.Add(order);
            await _dbContext.SaveChangesAsync();

            // Step 7: Send confirmation email (fire and forget - don't block on email failures)
            _ = SendConfirmationEmailAsync(order);

            _logger.LogInformation("Order {OrderId} processed successfully for {Email}", 
                order.Id, order.CustomerDetails.Email);

            return OrderResult.Successful(order);
        }
        catch (PaymentException ex)
        {
            _logger.LogError(ex, "Payment failed for order with customer {Email}", 
                order.CustomerDetails?.Email);

            order.Status = OrderStatus.Failed;

            // Try to save failed status
            try
            {
                _dbContext.Update(order);
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception saveEx)
            {
                _logger.LogError(saveEx, "Failed to save order failure status");
            }

            return OrderResult.Failed($"Payment processing failed: {ex.Message}");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while processing order for {Email}", 
                order.CustomerDetails?.Email);
            return OrderResult.Failed("Failed to save order to database. Please try again.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error processing order for {Email}", 
                order.CustomerDetails?.Email);
            return OrderResult.Failed("An unexpected error occurred. Please try again later.");
        }
    }

    private async Task<(bool isValid, string errorMessage)> ValidateOrderAsync(Order order)
    {
        if (order is null)
        {
            return (false, "Order cannot be null");
        }

        var customerValidation = ValidateCustomerDetails(order.CustomerDetails);
        if (!customerValidation.isValid)
        {
            return customerValidation;
        }

        var paymentValidation = ValidatePaymentInfo(order.PaymentInfo);
        if (!paymentValidation.isValid)
        {
            return paymentValidation;
        }

        if (order.Tickets is null || order.Tickets.Count == 0)
        {
            return (false, "Order must contain at least one ticket");
        }

        var ticketsValidation = await ValidateTicketsAsync(order.Tickets);
        if (!ticketsValidation.isValid)
        {
            return ticketsValidation;
        }

        return (true, string.Empty);
    }

    private static (bool isValid, string errorMessage) ValidateCustomerDetails(Customer? customer)
    {
        if (customer is null)
        {
            return (false, "Customer details are required");
        }

        if (string.IsNullOrWhiteSpace(customer.Email))
        {
            return (false, "Customer email is required");
        }

        if (string.IsNullOrWhiteSpace(customer.FirstName))
        {
            return (false, "Customer first name is required");
        }

        if (string.IsNullOrWhiteSpace(customer.LastName))
        {
            return (false, "Customer last name is required");
        }

        return (true, string.Empty);
    }

    private static (bool isValid, string errorMessage) ValidatePaymentInfo(Payment? payment)
    {
        if (payment is null)
        {
            return (false, "Payment information is required");
        }

        if (string.IsNullOrWhiteSpace(payment.PaymentMethod))
        {
            return (false, "Payment method is required");
        }

        if (string.IsNullOrWhiteSpace(payment.CreditCardName))
        {
            return (false, "Cardholder name is required");
        }

        return (true, string.Empty);
    }

    private async Task<(bool isValid, string errorMessage)> ValidateTicketsAsync(List<Ticket> tickets)
    {
        foreach (var ticket in tickets)
        {
            if (ticket.Event is null)
            {
                return (false, "Ticket event information is missing");
            }

            var eventDetails = await _eventService.GetEventAsync(ticket.Event.Id);
            if (eventDetails is null)
            {
                return (false, $"Event {ticket.Event.Id} not found");
            }

            if (eventDetails.Date < DateTime.Now)
            {
                return (false, $"Event '{eventDetails.Name}' has already occurred");
            }

            if (!await _eventService.AreSeatsAvailableAsync(ticket.Event.Id, ticket.NumberOfSeats))
            {
                return (false, $"Not enough seats available for event '{eventDetails.Name}'");
            }
        }

        return (true, string.Empty);
    }

    private static (bool isValid, decimal total, string errorMessage) ValidateAndCalculateTickets(List<Ticket> tickets)
    {
        decimal total = 0;

        foreach (var ticket in tickets)
        {
            if (ticket.NumberOfSeats < 0)
            {
                return (false, 0, "Number of seats cannot be negative");
            }

            if (ticket.NumberOfSeats > MaxTicketsPerOrder)
            {
                return (false, 0, $"Cannot order more than {MaxTicketsPerOrder} tickets per order");
            }

            total += ticket.NumberOfSeats * ticket.Price;
        }

        return (true, total, string.Empty);
    }

    private async Task SendConfirmationEmailAsync(Order order)
    {
        try
        {
            await _emailService.SendEmailAsync(
                order.CustomerDetails.Email,
                "Order Confirmation",
                $"Thank you for your order {order.Id}. Your order total is ${order.TotalPrice:F2}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send confirmation email for order {OrderId}", order.Id);
            // Don't throw - email failure shouldn't fail the order
        }
    }
}

/// <summary>
/// Custom exception for payment processing failures.
/// </summary>
public class PaymentException : Exception
{
    public PaymentException(string message) : base(message) { }
    public PaymentException(string message, Exception innerException) : base(message, innerException) { }
}

