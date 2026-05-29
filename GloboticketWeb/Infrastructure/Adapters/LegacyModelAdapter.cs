namespace GloboticketWeb.Infrastructure.Adapters;

using GloboticketWeb.Domain.Entities;
using GloboticketWeb.Domain.ValueObjects;
using GloboticketWeb.Domain.Enums;
using GloboticketWeb.Models;

/// <summary>
/// Temporary adapter to map between legacy models and new domain entities
/// This allows gradual migration without breaking existing functionality
/// </summary>
public static class LegacyModelAdapter
{
    /// <summary>
    /// Convert legacy Order model to domain Order entity
    /// </summary>
    public static Domain.Entities.Order ToDomainOrder(Models.Order legacyOrder)
    {
        var customerInfo = CustomerInfo.Create(
            legacyOrder.CustomerDetails.FirstName,
            legacyOrder.CustomerDetails.LastName,
            legacyOrder.CustomerDetails.Email);

        PaymentInfo paymentInfo;
        if (legacyOrder.PaymentInfo.PaymentMethod == "CreditCard")
        {
            paymentInfo = PaymentInfo.CreateCreditCard(
                legacyOrder.PaymentInfo.CreditCardName ?? "Unknown",
                legacyOrder.PaymentInfo.CreditCardNumber ?? "0000",
                legacyOrder.PaymentInfo.CreditCardType ?? "Unknown",
                legacyOrder.PaymentInfo.CreditCardExpiry ?? DateOnly.FromDateTime(DateTime.Now.AddYears(1)));
        }
        else if (legacyOrder.PaymentInfo.PaymentMethod == "PayPal")
        {
            paymentInfo = PaymentInfo.CreatePayPal(legacyOrder.PaymentInfo.PaypalAddress ?? legacyOrder.CustomerDetails.Email);
        }
        else
        {
            paymentInfo = PaymentInfo.CreateGooglePay(legacyOrder.PaymentInfo.GooglePayEmail ?? legacyOrder.CustomerDetails.Email);
        }

        var order = Domain.Entities.Order.Create(customerInfo, paymentInfo, legacyOrder.DiscountCode);

        foreach (var ticket in legacyOrder.Tickets)
        {
            var price = Money.Create(ticket.Price);
            order.AddTicket(ticket.EventId, ticket.Event.Name, ticket.NumberOfSeats, price);
        }

        // Map status
        switch (legacyOrder.Status)
        {
            case Models.OrderStatus.Confirmed:
                order.Confirm();
                break;
            case Models.OrderStatus.Paid:
                order.Confirm();
                order.MarkAsPaid();
                break;
            case Models.OrderStatus.Failed:
                order.MarkAsFailed("Imported from legacy system");
                break;
            case Models.OrderStatus.Cancelled:
                order.Cancel();
                break;
        }

        return order;
    }

    /// <summary>
    /// Convert domain Order entity to legacy Order model
    /// </summary>
    public static Models.Order ToLegacyOrder(Domain.Entities.Order domainOrder)
    {
        var legacyOrder = new Models.Order
        {
            Id = domainOrder.Id,
            TotalPrice = domainOrder.TotalAmount.Amount,
            DiscountCode = domainOrder.DiscountCode,
            Status = MapOrderStatus(domainOrder.Status),
            CustomerDetailsId = 0,
            CustomerDetails = new Models.Customer
            {
                Id = 0,
                FirstName = domainOrder.CustomerInfo.FirstName,
                LastName = domainOrder.CustomerInfo.LastName,
                Email = domainOrder.CustomerInfo.Email
            },
            PaymentInfoId = 0,
            PaymentInfo = new Models.Payment
            {
                Id = 0,
                PaymentMethod = domainOrder.PaymentInfo.PaymentMethod,
                CreditCardNumber = domainOrder.PaymentInfo.CreditCardNumber,
                CreditCardType = domainOrder.PaymentInfo.CreditCardType,
                CreditCardExpiry = domainOrder.PaymentInfo.CreditCardExpiry,
                CreditCardName = domainOrder.PaymentInfo.CreditCardName,
                PaypalAddress = domainOrder.PaymentInfo.PaypalAddress,
                GooglePayEmail = domainOrder.PaymentInfo.GooglePayEmail
            },
            Tickets = domainOrder.OrderLines.Select(ol => new Models.Ticket
            {
                Id = ol.Id,
                NumberOfSeats = ol.NumberOfSeats,
                Price = ol.PricePerSeat.Amount,
                EventId = ol.EventId,
                Event = new Models.Event
                {
                    Id = ol.EventId,
                    Name = ol.EventName,
                    Description = string.Empty,
                    TicketPrice = ol.PricePerSeat.Amount,
                    Artist = string.Empty,
                    Date = DateTime.UtcNow,
                    Venue = string.Empty,
                    ImageUrl = string.Empty
                }
            }).ToList()
        };

        return legacyOrder;
    }

    /// <summary>
    /// Convert domain Event entity to legacy Event model
    /// </summary>
    public static Models.Event ToLegacyEvent(Domain.Entities.Event domainEvent)
    {
        return new Models.Event
        {
            Id = domainEvent.Id,
            Name = domainEvent.Name,
            Description = domainEvent.Description,
            TicketPrice = domainEvent.TicketPrice,
            Artist = domainEvent.Artist,
            Date = domainEvent.Date,
            Venue = domainEvent.Venue,
            ImageUrl = domainEvent.ImageUrl
        };
    }

    /// <summary>
    /// Convert legacy Event model to domain Event entity
    /// </summary>
    public static Domain.Entities.Event ToDomainEvent(Models.Event legacyEvent)
    {
        return Domain.Entities.Event.Create(
            legacyEvent.Name,
            legacyEvent.Description,
            legacyEvent.TicketPrice,
            legacyEvent.Artist,
            legacyEvent.Date,
            legacyEvent.Venue,
            legacyEvent.ImageUrl,
            1000); // Default total seats
    }

    private static Models.OrderStatus MapOrderStatus(Domain.Enums.OrderStatus domainStatus)
    {
        return domainStatus switch
        {
            Domain.Enums.OrderStatus.Pending => Models.OrderStatus.Pending,
            Domain.Enums.OrderStatus.Confirmed => Models.OrderStatus.Confirmed,
            Domain.Enums.OrderStatus.Paid => Models.OrderStatus.Paid,
            Domain.Enums.OrderStatus.Failed => Models.OrderStatus.Failed,
            Domain.Enums.OrderStatus.Shipped => Models.OrderStatus.Shipped,
            Domain.Enums.OrderStatus.Delivered => Models.OrderStatus.Delivered,
            Domain.Enums.OrderStatus.Cancelled => Models.OrderStatus.Cancelled,
            _ => Models.OrderStatus.Pending
        };
    }
}
