# Migration Guide: From Anemic Model to DDD/CQRS

This guide helps developers transition from the legacy service-oriented code to the new DDD/CQRS architecture.

## Before and After Comparison

### Creating an Order

#### ❌ Legacy Approach (Anemic Model)

```csharp
// In OrderService.cs
public async Task<OrderResult> ProcessOrder(Order order)
{
	// Validation scattered across multiple private methods
	var validationResult = await ValidateOrderAsync(order);
	if (!validationResult.isValid)
		return OrderResult.Failed(validationResult.errorMessage);

	// Business logic in service layer
	var (ticketsValid, totalPrice, ticketError) = ValidateAndCalculateTickets(order.Tickets);

	// Anemic domain model - just a data holder
	order.TotalPrice = totalPrice;
	order.Status = OrderStatus.Confirmed;

	// Direct EF Core usage in service
	_dbContext.Add(order);
	await _dbContext.SaveChangesAsync();
}

// In Razor Page
var order = new Order
{
	CustomerDetails = new Customer { ... },
	PaymentInfo = new Payment { ... },
	Tickets = new List<Ticket> { ... }
};
var result = await _orderService.ProcessOrder(order);
```

**Problems:**
- Business logic in service layer, not domain
- Order is just a data container
- Hard to test
- Rules not enforced by the model
- Can create invalid orders

#### ✅ New DDD/CQRS Approach

```csharp
// In Domain/Entities/Order.cs
public sealed class Order : Entity
{
	public void AddTicket(int eventId, string eventName, int numberOfSeats, Money pricePerSeat)
	{
		// Business rules enforced by the domain
		if (Status != OrderStatus.Pending)
			throw new InvalidOperationException("Cannot add tickets to a non-pending order");

		if (numberOfSeats > MaxTicketsPerOrder)
			throw new ArgumentException($"Cannot order more than {MaxTicketsPerOrder} tickets");

		// Domain logic
		var orderLine = OrderLine.Create(eventId, eventName, numberOfSeats, pricePerSeat);
		_orderLines.Add(orderLine);
		RecalculateTotal();
	}

	public void Confirm()
	{
		if (Status != OrderStatus.Pending)
			throw new InvalidOperationException("Can only confirm pending orders");

		Status = OrderStatus.Confirmed;
		AddDomainEvent(new OrderConfirmedEvent(this));
	}
}

// In Application/Orders/Commands/CreateOrderCommandHandler.cs
public async Task<Result<int>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
{
	// Create rich domain objects
	var customerInfo = CustomerInfo.Create(request.FirstName, request.LastName, request.Email);
	var paymentInfo = PaymentInfo.CreateCreditCard(...);

	// Use aggregate root
	var order = Order.Create(customerInfo, paymentInfo);

	foreach (var ticketDto in request.Tickets)
	{
		var @event = await _eventRepository.GetByIdAsync(ticketDto.EventId);
		order.AddTicket(@event.Id, @event.Name, ticketDto.NumberOfSeats, Money.Create(@event.TicketPrice));
	}

	order.Confirm();

	// Repository pattern
	await _orderRepository.AddAsync(order);
	await _orderRepository.SaveChangesAsync();

	return Result<int>.Success(order.Id);
}

// In Razor Page
var command = new CreateOrderCommand
{
	FirstName = "John",
	LastName = "Doe",
	Email = "john@example.com",
	Tickets = tickets
};

var result = await _mediator.Send(command);
```

**Benefits:**
- Business logic in domain entities
- Rules enforced by the model
- Cannot create invalid orders
- Easy to test domain logic
- Clear separation of concerns

## Common Migration Patterns

### 1. Converting Services to Commands

#### Before
```csharp
public interface IOrderService
{
	Task<OrderResult> ProcessOrder(Order order);
	Task<Order?> GetOrder(int orderId);
}
```

#### After
```csharp
// Command for write operation
public record CreateOrderCommand : IRequest<Result<int>>
{
	public required string FirstName { get; init; }
	// ... other properties
}

// Query for read operation
public record GetOrderQuery : IRequest<Result<OrderDto?>>
{
	public required int OrderId { get; init; }
}
```

### 2. Converting Anemic Models to Rich Domain Models

#### Before (Anemic)
```csharp
public class Order
{
	public int Id { get; set; }
	public decimal TotalPrice { get; set; }
	public OrderStatus Status { get; set; }
	// Just getters and setters - no behavior
}
```

#### After (Rich Domain Model)
```csharp
public sealed class Order : Entity
{
	private readonly List<OrderLine> _orderLines = new();

	public Money TotalAmount { get; private set; } // Private setter
	public OrderStatus Status { get; private set; }

	// Behavior with business rules
	public void AddTicket(int eventId, string eventName, int numberOfSeats, Money pricePerSeat)
	{
		// Validation
		if (numberOfSeats <= 0)
			throw new ArgumentException("Number of seats must be positive");

		// Business logic
		var orderLine = OrderLine.Create(eventId, eventName, numberOfSeats, pricePerSeat);
		_orderLines.Add(orderLine);
		RecalculateTotal();
	}

	private void RecalculateTotal()
	{
		TotalAmount = _orderLines
			.Select(ol => ol.TotalPrice)
			.Aggregate(Money.Zero, (acc, price) => acc + price);
	}
}
```

### 3. Converting Data Classes to Value Objects

#### Before
```csharp
public class Customer
{
	public int Id { get; set; }
	public string FirstName { get; set; }
	public string LastName { get; set; }
	public string Email { get; set; }
}
```

#### After
```csharp
public sealed class CustomerInfo : ValueObject
{
	public string FirstName { get; private set; }
	public string LastName { get; private set; }
	public string Email { get; private set; }

	private CustomerInfo(string firstName, string lastName, string email)
	{
		FirstName = firstName;
		LastName = lastName;
		Email = email;
	}

	public static CustomerInfo Create(string firstName, string lastName, string email)
	{
		// Validation in factory method
		if (string.IsNullOrWhiteSpace(firstName))
			throw new ArgumentException("First name is required");

		if (!IsValidEmail(email))
			throw new ArgumentException("Invalid email format");

		return new CustomerInfo(firstName, lastName, email);
	}

	public string FullName => $"{FirstName} {LastName}";

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Email.ToLowerInvariant();
	}
}
```

### 4. Using Repository Pattern Instead of Direct DbContext

#### Before
```csharp
public class OrderService
{
	private readonly GloboticketDbContext _dbContext;

	public async Task<OrderResult> ProcessOrder(Order order)
	{
		_dbContext.Add(order);
		await _dbContext.SaveChangesAsync();
	}
}
```

#### After
```csharp
public class CreateOrderCommandHandler
{
	private readonly IOrderRepository _orderRepository;

	public async Task<Result<int>> Handle(CreateOrderCommand request, CancellationToken ct)
	{
		var order = Order.Create(...);
		await _orderRepository.AddAsync(order, ct);
		await _orderRepository.SaveChangesAsync(ct);
	}
}
```

### 5. Handling Domain Events

#### Before
```csharp
public async Task<OrderResult> ProcessOrder(Order order)
{
	// ...
	await _dbContext.SaveChangesAsync();

	// Fire and forget
	_ = SendConfirmationEmailAsync(order);
}
```

#### After
```csharp
// In Order.cs
public void MarkAsPaid()
{
	Status = OrderStatus.Paid;
	AddDomainEvent(new OrderPaidEvent(this)); // Raises event
}

// In OrderPaidEventHandler.cs
public class OrderPaidEventHandler : INotificationHandler<OrderPaidEventNotification>
{
	public async Task Handle(OrderPaidEventNotification notification, CancellationToken ct)
	{
		var order = notification.DomainEvent.Order;
		await _emailService.SendEmailAsync(order.CustomerInfo.Email, ...);
	}
}
```

## Step-by-Step Migration Process

### Phase 1: Add New Structure (Parallel Run)

1. ✅ Create Domain layer (Entities, Value Objects, Events)
2. ✅ Create Application layer (Commands, Queries, Handlers)
3. ✅ Create Infrastructure layer (Repositories, DbContext)
4. ✅ Register services in Program.cs
5. Keep legacy code running

### Phase 2: Migrate Features One by One

For each feature:

1. **Identify the use case**
   - Example: "Create Order"

2. **Create the command/query**
   ```csharp
   public record CreateOrderCommand : IRequest<Result<int>> { ... }
   ```

3. **Create the handler**
   ```csharp
   public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Result<int>> { ... }
   ```

4. **Update Razor Pages**
   ```csharp
   // Before
   var result = await _orderService.ProcessOrder(order);

   // After
   var result = await _mediator.Send(new CreateOrderCommand { ... });
   ```

5. **Write tests**
   - Domain logic tests
   - Handler tests
   - Integration tests

6. **Deploy and monitor**

### Phase 3: Remove Legacy Code

1. Mark legacy services as obsolete
2. Update all references
3. Remove unused code
4. Clean up database migrations if needed

## Testing Strategy

### Domain Logic Tests

```csharp
[TestMethod]
public void Order_AddTicket_WithValidData_AddsTicketSuccessfully()
{
	// Arrange
	var customerInfo = CustomerInfo.Create("John", "Doe", "john@example.com");
	var paymentInfo = PaymentInfo.CreateCreditCard("John Doe", "4111111111111111", "Visa", new DateOnly(2025, 12, 31));
	var order = Order.Create(customerInfo, paymentInfo);
	var price = Money.Create(50m);

	// Act
	order.AddTicket(1, "Concert", 2, price);

	// Assert
	Assert.AreEqual(1, order.OrderLines.Count);
	Assert.AreEqual(Money.Create(100m), order.TotalAmount);
}

[TestMethod]
public void Order_AddTicket_WhenNotPending_ThrowsException()
{
	// Arrange
	var order = CreateValidOrder();
	order.Confirm();

	// Act & Assert
	Assert.ThrowsException<InvalidOperationException>(() =>
		order.AddTicket(1, "Concert", 2, Money.Create(50m)));
}
```

### Command Handler Tests

```csharp
[TestMethod]
public async Task CreateOrderCommandHandler_WithValidCommand_CreatesOrder()
{
	// Arrange
	var mockOrderRepo = new Mock<IOrderRepository>();
	var mockEventRepo = new Mock<IEventRepository>();
	mockEventRepo.Setup(r => r.GetByIdAsync(1, default))
		.ReturnsAsync(CreateTestEvent());

	var handler = new CreateOrderCommandHandler(mockOrderRepo.Object, mockEventRepo.Object, _logger);
	var command = new CreateOrderCommand { ... };

	// Act
	var result = await handler.Handle(command, default);

	// Assert
	Assert.IsTrue(result.IsSuccess);
	mockOrderRepo.Verify(r => r.AddAsync(It.IsAny<Order>(), default), Times.Once);
}
```

## Common Pitfalls to Avoid

### ❌ Don't expose domain entities to the UI
```csharp
// Bad
public async Task<Order> GetOrder(int id) // Exposes domain entity
```

### ✅ Do use DTOs
```csharp
// Good
public async Task<OrderDto> GetOrder(int id) // Returns DTO
```

### ❌ Don't put business logic in handlers
```csharp
// Bad
public async Task<Result<int>> Handle(CreateOrderCommand request, CancellationToken ct)
{
	if (request.NumberOfSeats > 10) // Business rule in handler
		return Result<int>.Failure("Too many seats");
}
```

### ✅ Do put business logic in domain
```csharp
// Good
public void AddTicket(int eventId, string eventName, int numberOfSeats, Money price)
{
	if (numberOfSeats > MaxTicketsPerOrder) // Business rule in domain
		throw new ArgumentException($"Cannot order more than {MaxTicketsPerOrder} tickets");
}
```

### ❌ Don't make value objects mutable
```csharp
// Bad
public class Money
{
	public decimal Amount { get; set; } // Public setter
}
```

### ✅ Do make value objects immutable
```csharp
// Good
public sealed class Money : ValueObject
{
	public decimal Amount { get; private set; } // Private setter

	private Money(decimal amount) => Amount = amount;

	public static Money Create(decimal amount) => new(amount);
}
```

## Checklist for Complete Migration

- [ ] All domain entities have business logic
- [ ] All value objects are immutable
- [ ] All commands have handlers
- [ ] All queries have handlers
- [ ] Repository pattern used consistently
- [ ] Domain events published for important state changes
- [ ] DTOs used for data transfer
- [ ] Validation in domain layer
- [ ] Tests cover domain logic
- [ ] Tests cover command/query handlers
- [ ] Legacy services removed or marked obsolete
- [ ] Documentation updated

## Resources

- [DDD-CQRS-Architecture.md](./DDD-CQRS-Architecture.md) - Complete architecture documentation
- Domain-Driven Design by Eric Evans
- Implementing Domain-Driven Design by Vaughn Vernon
- Microsoft CQRS Journey
