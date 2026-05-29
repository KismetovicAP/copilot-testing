# Globoticket Web - DDD & CQRS Architecture

This document describes the Domain-Driven Design (DDD) and Command Query Responsibility Segregation (CQRS) architecture implemented in the Globoticket Web application.

## Architecture Overview

The application follows a **clean architecture** approach with clear separation of concerns:

```
┌─────────────────────────────────────────────────────────┐
│              Presentation Layer (Razor Pages)            │
└─────────────────────┬───────────────────────────────────┘
					  │
┌─────────────────────▼───────────────────────────────────┐
│            Application Layer (CQRS)                      │
│  Commands, Queries, Handlers, DTOs, Event Handlers      │
└─────────────────────┬───────────────────────────────────┘
					  │
┌─────────────────────▼───────────────────────────────────┐
│              Domain Layer (Core)                         │
│  Entities, Value Objects, Domain Events, Repositories   │
└─────────────────────┬───────────────────────────────────┘
					  │
┌─────────────────────▼───────────────────────────────────┐
│         Infrastructure Layer (EF Core, External)         │
│    Repository Implementations, DbContext, Services       │
└─────────────────────────────────────────────────────────┘
```

## Project Structure

### Domain Layer (`Domain/`)

The **core business logic** with no dependencies on other layers.

#### Entities (`Domain/Entities/`)
- **Order** - Aggregate root for orders
  - Encapsulates all order business rules
  - Manages order lines, status transitions, payment
  - Raises domain events
- **OrderLine** - Entity representing a ticket purchase
- **Event** - Entity representing a ticketed event

#### Value Objects (`Domain/ValueObjects/`)
- **CustomerInfo** - Immutable customer information
- **PaymentInfo** - Payment details
- **Money** - Currency and amount with operations

#### Domain Events (`Domain/Events/`)
- **OrderCreatedEvent**
- **OrderConfirmedEvent**
- **OrderPaidEvent**
- **OrderFailedEvent**
- **OrderCancelledEvent**

#### Repositories (`Domain/Repositories/`)
- **IOrderRepository** - Interface for order persistence
- **IEventRepository** - Interface for event persistence

### Application Layer (`Application/`)

Implements **CQRS pattern** using MediatR.

#### Commands (`Application/Orders/Commands/`)

Commands represent **write operations** that change system state:

- **CreateOrderCommand** - Create a new order
  - Validates customer and payment information
  - Checks event availability
  - Reserves seats
  - Creates order aggregate

- **ProcessPaymentCommand** - Process payment for an order
  - Validates order status
  - Calls payment processor
  - Marks order as paid
  - Triggers confirmation email

#### Queries (`Application/Orders/Queries/`)

Queries represent **read operations** that don't change state:

- **GetOrderQuery** - Retrieve order by ID
  - Returns OrderDto with all details
  - Read-only operation

#### Event Handlers (`Application/Orders/EventHandlers/`)
- **OrderPaidEventHandler** - Sends confirmation email when order is paid

### Infrastructure Layer (`Infrastructure/`)

#### Persistence (`Infrastructure/Persistence/`)
- **GloboticketDbContext** - EF Core DbContext
  - Configures entities and value objects
  - Maps owned entities (value objects)
  - Handles domain model to database mapping

#### Repositories (`Infrastructure/Repositories/`)
- **OrderRepository** - EF Core implementation of IOrderRepository
- **EventRepository** - EF Core implementation of IEventRepository

## Key DDD Patterns

### 1. Aggregate Root

**Order** is an aggregate root that:
- Has a unique identity
- Enforces business invariants
- Controls access to child entities (OrderLines)
- Raises domain events
- Maintains consistency boundary

```csharp
var order = Order.Create(customerInfo, paymentInfo, discountCode);
order.AddTicket(eventId, eventName, numberOfSeats, pricePerSeat);
order.Confirm();
order.MarkAsPaid();
```

### 2. Value Objects

Immutable objects defined by their attributes:

```csharp
var customerInfo = CustomerInfo.Create("John", "Doe", "john@example.com");
var money = Money.Create(50.00m);
var total = money * 2; // $100.00
```

### 3. Domain Events

Events that represent something important that happened in the domain:

```csharp
public void MarkAsPaid()
{
	Status = OrderStatus.Paid;
	PaidAt = DateTime.UtcNow;
	AddDomainEvent(new OrderPaidEvent(this)); // Triggers email notification
}
```

### 4. Repository Pattern

Abstracts data access:

```csharp
var order = await _orderRepository.GetByIdAsync(orderId);
order.MarkAsPaid();
await _orderRepository.UpdateAsync(order);
await _orderRepository.SaveChangesAsync();
```

## CQRS Pattern

### Command Flow

```
Razor Page
	→ CreateOrderCommand
		→ CreateOrderCommandHandler
			→ Domain Logic (Order.Create, AddTicket, Confirm)
			→ IOrderRepository.AddAsync
			→ Result<int> (OrderId)
```

### Query Flow

```
Razor Page
	→ GetOrderQuery
		→ GetOrderQueryHandler
			→ IOrderRepository.GetByIdAsync
			→ Map to OrderDto
			→ Result<OrderDto>
```

### Benefits

1. **Separation of Concerns** - Read and write models are separate
2. **Performance Optimization** - Can optimize queries independently
3. **Scalability** - Can scale reads and writes independently
4. **Clarity** - Clear intent (command vs query)

## Usage Examples

### Creating an Order (Command)

```csharp
var command = new CreateOrderCommand
{
	FirstName = "John",
	LastName = "Doe",
	Email = "john@example.com",
	PaymentMethod = "CreditCard",
	CreditCardName = "John Doe",
	CreditCardNumber = "4111111111111111",
	CreditCardType = "Visa",
	CreditCardExpiry = new DateOnly(2025, 12, 31),
	Tickets = new List<OrderTicketDto>
	{
		new() { EventId = 1, NumberOfSeats = 2 }
	}
};

var result = await _mediator.Send(command);

if (result.IsSuccess)
{
	var orderId = result.Value;
	// Process payment
	var paymentResult = await _mediator.Send(new ProcessPaymentCommand { OrderId = orderId });
}
```

### Retrieving an Order (Query)

```csharp
var query = new GetOrderQuery { OrderId = 123 };
var result = await _mediator.Send(query);

if (result.IsSuccess && result.Value is not null)
{
	var order = result.Value;
	Console.WriteLine($"Order {order.Id} for {order.CustomerName}");
	Console.WriteLine($"Total: {order.TotalAmount} {order.Currency}");
}
```

## Business Rules Enforcement

All business rules are enforced in the domain layer:

```csharp
// Cannot add tickets to non-pending order
order.AddTicket(...); // throws InvalidOperationException if status != Pending

// Cannot exceed maximum tickets
order.AddTicket(eventId, eventName, 15, price); // throws ArgumentException

// Cannot mark as paid from wrong status
order.MarkAsPaid(); // throws InvalidOperationException if status != Confirmed
```

## Migration from Legacy Code

The legacy services are kept for backward compatibility:
- **IOrderService** - Old service implementation (kept for existing tests)
- **IEventService** - Event-related operations
- **IPaymentProcessor** - Payment processing
- **IEmailService** - Email sending

New features should use:
- **Commands** for write operations
- **Queries** for read operations
- **Domain entities** for business logic

## Testing Strategy

### Unit Tests
- Test domain entities and value objects in isolation
- Test command/query handlers with mocked repositories
- No database required

### Integration Tests
- Test with real database (in-memory or SQLite)
- Test repository implementations
- Test end-to-end command/query flows

### Example Domain Test

```csharp
[TestMethod]
public void AddTicket_WithValidData_AddsTicketToOrder()
{
	// Arrange
	var customerInfo = CustomerInfo.Create("John", "Doe", "john@example.com");
	var paymentInfo = PaymentInfo.CreateCreditCard(...);
	var order = Order.Create(customerInfo, paymentInfo);
	var price = Money.Create(50m);

	// Act
	order.AddTicket(1, "Concert", 2, price);

	// Assert
	Assert.AreEqual(1, order.OrderLines.Count);
	Assert.AreEqual(Money.Create(100m), order.TotalAmount);
}
```

## Benefits of This Architecture

1. **Maintainability** - Clear separation of concerns, easy to locate code
2. **Testability** - Domain logic is isolated and easy to test
3. **Flexibility** - Can change infrastructure without affecting domain
4. **Scalability** - CQRS allows independent scaling of reads/writes
5. **Business Focus** - Domain model reflects business language
6. **Protection** - Business rules are enforced by the domain
7. **Extensibility** - Easy to add new commands, queries, or domain events

## Next Steps

To fully leverage this architecture:

1. **Migrate Razor Pages** to use MediatR commands/queries
2. **Add more domain events** for better observability
3. **Implement event sourcing** for audit trail (optional)
4. **Add validation** using FluentValidation
5. **Implement specification pattern** for complex queries
6. **Add integration events** for inter-service communication
7. **Implement CQRS read models** for optimized queries

## References

- **Domain-Driven Design** by Eric Evans
- **Implementing Domain-Driven Design** by Vaughn Vernon
- **CQRS Journey** by Microsoft patterns & practices
- **Clean Architecture** by Robert C. Martin
