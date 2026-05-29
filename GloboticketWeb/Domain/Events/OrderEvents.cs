namespace GloboticketWeb.Domain.Events;

using GloboticketWeb.Domain.Common;
using GloboticketWeb.Domain.Entities;

public sealed class OrderCreatedEvent : IDomainEvent
{
    public Order Order { get; }
    public DateTime OccurredOn { get; }

    public OrderCreatedEvent(Order order)
    {
        Order = order;
        OccurredOn = DateTime.UtcNow;
    }
}

public sealed class OrderConfirmedEvent : IDomainEvent
{
    public Order Order { get; }
    public DateTime OccurredOn { get; }

    public OrderConfirmedEvent(Order order)
    {
        Order = order;
        OccurredOn = DateTime.UtcNow;
    }
}

public sealed class OrderPaidEvent : IDomainEvent
{
    public Order Order { get; }
    public DateTime OccurredOn { get; }

    public OrderPaidEvent(Order order)
    {
        Order = order;
        OccurredOn = DateTime.UtcNow;
    }
}

public sealed class OrderFailedEvent : IDomainEvent
{
    public Order Order { get; }
    public string Reason { get; }
    public DateTime OccurredOn { get; }

    public OrderFailedEvent(Order order, string reason)
    {
        Order = order;
        Reason = reason;
        OccurredOn = DateTime.UtcNow;
    }
}

public sealed class OrderCancelledEvent : IDomainEvent
{
    public Order Order { get; }
    public DateTime OccurredOn { get; }

    public OrderCancelledEvent(Order order)
    {
        Order = order;
        OccurredOn = DateTime.UtcNow;
    }
}
