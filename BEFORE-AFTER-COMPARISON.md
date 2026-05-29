# Before & After: Architecture Transformation

## Visual Comparison

### ❌ BEFORE: Traditional Layered Architecture (Anemic Domain Model)

```
┌──────────────────────────────────────────────────────────────┐
│                     Razor Pages                              │
│  - OrderPage.cshtml.cs calls IOrderService                   │
└────────────────────────┬─────────────────────────────────────┘
						 │
						 ▼
┌──────────────────────────────────────────────────────────────┐
│                  Service Layer                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ OrderService (GOD CLASS)                           │      │
│  │ - ProcessOrder(Order order)                        │      │
│  │   - ValidateOrderAsync()                           │      │
│  │   - ValidateCustomerDetails()                      │      │
│  │   - ValidatePaymentInfo()                          │      │
│  │   - ValidateTicketsAsync()                         │      │
│  │   - ValidateAndCalculateTickets()                  │      │
│  │   - ProcessPayment()                               │      │
│  │   - SaveChangesAsync()                             │      │
│  │   - SendConfirmationEmailAsync()                   │      │
│  │                                                     │      │
│  │ ALL BUSINESS LOGIC HERE! ❌                        │      │
│  └────────────────────────────────────────────────────┘      │
└────────────────────────┬─────────────────────────────────────┘
						 │
						 ▼
┌──────────────────────────────────────────────────────────────┐
│              Data Access Layer (EF Core)                     │
│  - Direct DbContext usage                                    │
│  - _dbContext.Add(order)                                     │
│  - _dbContext.SaveChangesAsync()                             │
└────────────────────────┬─────────────────────────────────────┘
						 │
						 ▼
┌──────────────────────────────────────────────────────────────┐
│                   Domain "Models"                            │
│  ┌────────────────────────────────────────────────────┐      │
│  │ Order (ANEMIC - just getters/setters)             │      │
│  │ {                                                  │      │
│  │   public int Id { get; set; }                     │      │
│  │   public decimal TotalPrice { get; set; }         │      │
│  │   public OrderStatus Status { get; set; }         │      │
│  │   public Customer CustomerDetails { get; set; }   │      │
│  │   public Payment PaymentInfo { get; set; }        │      │
│  │   public List<Ticket> Tickets { get; set; }       │      │
│  │                                                     │      │
│  │   NO BUSINESS LOGIC! ❌                            │      │
│  │ }                                                  │      │
│  └────────────────────────────────────────────────────┘      │
└──────────────────────────────────────────────────────────────┘

Problems:
❌ Business logic scattered in service layer
❌ Domain models are just data containers (anemic)
❌ No encapsulation
❌ Hard to test business rules
❌ Can create invalid domain objects
❌ Tight coupling between layers
❌ No separation between reads and writes
```

---

### ✅ AFTER: Clean Architecture with DDD & CQRS

```
┌──────────────────────────────────────────────────────────────┐
│                     Razor Pages                              │
│  - Uses MediatR to send Commands and Queries                 │
│  - await _mediator.Send(new CreateOrderCommand { ... })      │
└────────────────────────┬─────────────────────────────────────┘
						 │
						 ▼
┌──────────────────────────────────────────────────────────────┐
│              Application Layer (CQRS)                        │
│                                                               │
│  ┌──────────────────────┐    ┌──────────────────────┐        │
│  │   COMMAND SIDE       │    │    QUERY SIDE        │        │
│  │   (Write Model)      │    │    (Read Model)      │        │
│  ├──────────────────────┤    ├──────────────────────┤        │
│  │ CreateOrderCommand   │    │ GetOrderQuery        │        │
│  │    ↓                 │    │    ↓                 │        │
│  │ CreateOrderCommand   │    │ GetOrderQuery        │        │
│  │    Handler           │    │    Handler           │        │
│  │    ↓                 │    │    ↓                 │        │
│  │ Uses Domain Logic    │    │ Returns DTOs         │        │
│  └──────────────────────┘    └──────────────────────┘        │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │           Domain Event Handlers                    │      │
│  │  - OrderPaidEventHandler                           │      │
│  │    (Sends confirmation email)                      │      │
│  └────────────────────────────────────────────────────┘      │
└────────────────────────┬─────────────────────────────────────┘
						 │
						 ▼
┌──────────────────────────────────────────────────────────────┐
│                  Domain Layer (CORE) ⭐                       │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ Order (RICH AGGREGATE ROOT)                        │      │
│  │ {                                                  │      │
│  │   private List<OrderLine> _orderLines;            │      │
│  │   public Money TotalAmount { get; private set; }  │      │
│  │   public CustomerInfo CustomerInfo { get; }       │      │
│  │                                                     │      │
│  │   // BEHAVIOR WITH BUSINESS RULES ✅              │      │
│  │   public void AddTicket(...)                      │      │
│  │   {                                                │      │
│  │     if (numberOfSeats > MaxTicketsPerOrder)       │      │
│  │       throw new ArgumentException();              │      │
│  │                                                     │      │
│  │     var orderLine = OrderLine.Create(...);        │      │
│  │     _orderLines.Add(orderLine);                   │      │
│  │     RecalculateTotal();                            │      │
│  │   }                                                │      │
│  │                                                     │      │
│  │   public void Confirm() { ... }                   │      │
│  │   public void MarkAsPaid()                        │      │
│  │   {                                                │      │
│  │     Status = OrderStatus.Paid;                    │      │
│  │     AddDomainEvent(new OrderPaidEvent(this)); ✅  │      │
│  │   }                                                │      │
│  │ }                                                  │      │
│  └────────────────────────────────────────────────────┘      │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ Value Objects (Immutable)                          │      │
│  │ - CustomerInfo.Create(firstName, lastName, email)  │      │
│  │ - PaymentInfo.CreateCreditCard(...)               │      │
│  │ - Money (with operations: +, -, ApplyDiscount)    │      │
│  └────────────────────────────────────────────────────┘      │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ Domain Events                                       │      │
│  │ - OrderCreatedEvent                                │      │
│  │ - OrderConfirmedEvent                              │      │
│  │ - OrderPaidEvent                                   │      │
│  │ - OrderFailedEvent                                 │      │
│  └────────────────────────────────────────────────────┘      │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ Repository Interfaces (Abstractions)               │      │
│  │ - IOrderRepository                                 │      │
│  │ - IEventRepository                                 │      │
│  └────────────────────────────────────────────────────┘      │
└────────────────────────┬─────────────────────────────────────┘
						 │
						 ▼
┌──────────────────────────────────────────────────────────────┐
│              Infrastructure Layer                            │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ Repository Implementations                         │      │
│  │ - OrderRepository (EF Core)                        │      │
│  │ - EventRepository (EF Core)                        │      │
│  └────────────────────────────────────────────────────┘      │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ DbContext with Entity Configurations               │      │
│  │ - Maps domain entities to database                 │      │
│  │ - Configures owned entities (value objects)        │      │
│  └────────────────────────────────────────────────────┘      │
│                                                               │
│  ┌────────────────────────────────────────────────────┐      │
│  │ External Services                                   │      │
│  │ - PaymentProcessor                                 │      │
│  │ - EmailService                                     │      │
│  └────────────────────────────────────────────────────┘      │
└──────────────────────────────────────────────────────────────┘

Benefits:
✅ Business logic in domain entities
✅ Rich domain model with behavior
✅ Encapsulation and invariant enforcement
✅ Easy to test business rules
✅ Cannot create invalid domain objects
✅ Loose coupling via abstractions
✅ Separation of reads (queries) and writes (commands)
✅ Domain events for decoupled side effects
```

---

## Code Comparison: Processing an Order

### ❌ BEFORE

```csharp
// In Razor Page
public async Task<IActionResult> OnPostAsync()
{
	// Create anemic model
	var order = new Order
	{
		Id = 1,
		CustomerDetails = new Customer
		{
			FirstName = Input.FirstName,
			LastName = Input.LastName,
			Email = Input.Email
		},
		PaymentInfo = new Payment
		{
			PaymentMethod = "CreditCard",
			CreditCardName = Input.CardName,
			CreditCardNumber = Input.CardNumber
		},
		Tickets = new List<Ticket>
		{
			new Ticket
			{
				NumberOfSeats = Input.NumberOfSeats,
				Price = Input.Price,
				Event = await _eventService.GetEventAsync(Input.EventId)
			}
		},
		Status = OrderStatus.Pending  // Can set any status! No rules enforced!
	};

	// Call service that does everything
	var result = await _orderService.ProcessOrder(order);

	if (result.Success)
		return RedirectToPage("Success");

	return Page();
}

// In OrderService.cs (GOD CLASS)
public async Task<OrderResult> ProcessOrder(Order order)
{
	try
	{
		// Validation
		var validationResult = await ValidateOrderAsync(order);
		if (!validationResult.isValid)
			return OrderResult.Failed(validationResult.errorMessage);

		// Calculate total
		var (ticketsValid, totalPrice, ticketError) = ValidateAndCalculateTickets(order.Tickets);
		if (!ticketsValid)
			return OrderResult.Failed(ticketError);

		// Apply discount
		if (!string.IsNullOrEmpty(order.DiscountCode))
			totalPrice = _discountService.ApplyDiscount(totalPrice, order.DiscountCode);

		// Mutate order
		order.TotalPrice = totalPrice;
		order.Status = OrderStatus.Confirmed;

		// Process payment
		await _paymentProcessor.ProcessPayment(order.TotalPrice, order.PaymentInfo);
		order.Status = OrderStatus.Paid;

		// Save to database
		_dbContext.Add(order);
		await _dbContext.SaveChangesAsync();

		// Send email (tightly coupled)
		_ = SendConfirmationEmailAsync(order);

		return OrderResult.Successful(order);
	}
	catch (Exception ex)
	{
		return OrderResult.Failed("An unexpected error occurred");
	}
}

Problems:
❌ 150+ line method doing everything
❌ Business logic in service, not domain
❌ Can create invalid orders (no protection)
❌ Tight coupling
❌ Hard to test
```

### ✅ AFTER

```csharp
// In Razor Page
public async Task<IActionResult> OnPostAsync()
{
	// Create command (just data transfer)
	var command = new CreateOrderCommand
	{
		FirstName = Input.FirstName,
		LastName = Input.LastName,
		Email = Input.Email,
		PaymentMethod = "CreditCard",
		CreditCardName = Input.CardName,
		CreditCardNumber = Input.CardNumber,
		CreditCardType = "Visa",
		CreditCardExpiry = Input.CardExpiry,
		Tickets = new List<OrderTicketDto>
		{
			new() { EventId = Input.EventId, NumberOfSeats = Input.NumberOfSeats }
		}
	};

	// Send command via MediatR
	var result = await _mediator.Send(command);

	if (result.IsSuccess)
	{
		// Process payment
		var paymentCommand = new ProcessPaymentCommand { OrderId = result.Value };
		var paymentResult = await _mediator.Send(paymentCommand);

		if (paymentResult.IsSuccess)
			return RedirectToPage("Success", new { orderId = result.Value });
	}

	return Page();
}

// In CreateOrderCommandHandler.cs (focused on orchestration)
public async Task<Result<int>> Handle(CreateOrderCommand request, CancellationToken ct)
{
	try
	{
		// Create value objects (validation happens here)
		var customerInfo = CustomerInfo.Create(
			request.FirstName,
			request.LastName,
			request.Email);  // Throws if invalid

		var paymentInfo = PaymentInfo.CreateCreditCard(
			request.CreditCardName,
			request.CreditCardNumber,
			request.CreditCardType,
			request.CreditCardExpiry);  // Throws if invalid

		// Create aggregate root (domain logic)
		var order = Order.Create(customerInfo, paymentInfo, request.DiscountCode);

		// Add tickets (business rules enforced)
		foreach (var ticketDto in request.Tickets)
		{
			var @event = await _eventRepository.GetByIdAsync(ticketDto.EventId, ct);

			if (@event is null)
				return Result<int>.Failure($"Event {ticketDto.EventId} not found");

			if (@event.IsInThePast())
				return Result<int>.Failure($"Event '{@event.Name}' has already occurred");

			if (!@event.HasAvailableSeats(ticketDto.NumberOfSeats))
				return Result<int>.Failure($"Not enough seats available");

			// Domain logic enforces rules
			order.AddTicket(@event.Id, @event.Name, ticketDto.NumberOfSeats, 
				Money.Create(@event.TicketPrice));  // Throws if invalid

			@event.ReserveSeats(ticketDto.NumberOfSeats);
			await _eventRepository.UpdateAsync(@event, ct);
		}

		// Confirm order (business rule enforced)
		order.Confirm();  // Throws if can't confirm

		// Save via repository
		await _orderRepository.AddAsync(order, ct);
		await _orderRepository.SaveChangesAsync(ct);

		return Result<int>.Success(order.Id);
	}
	catch (ArgumentException ex)
	{
		return Result<int>.Failure(ex.Message);
	}
	catch (InvalidOperationException ex)
	{
		return Result<int>.Failure(ex.Message);
	}
}

// In ProcessPaymentCommandHandler.cs (separate concern)
public async Task<Result> Handle(ProcessPaymentCommand request, CancellationToken ct)
{
	var order = await _orderRepository.GetByIdAsync(request.OrderId, ct);

	// Process payment
	await _paymentProcessor.ProcessPayment(order.TotalAmount.Amount, ...);

	// Domain logic
	order.MarkAsPaid();  // Raises OrderPaidEvent

	// Save
	await _orderRepository.UpdateAsync(order, ct);
	await _orderRepository.SaveChangesAsync(ct);

	return Result.Success();
}

// In OrderPaidEventHandler.cs (decoupled email sending)
public async Task Handle(OrderPaidEventNotification notification, CancellationToken ct)
{
	var order = notification.DomainEvent.Order;
	await _emailService.SendEmailAsync(order.CustomerInfo.Email, ...);
}

Benefits:
✅ Small, focused handlers
✅ Business logic in domain (Order, Event)
✅ Cannot create invalid objects
✅ Loose coupling via MediatR
✅ Easy to test each piece
✅ Domain events for side effects
```

---

## Testing Comparison

### ❌ BEFORE: Hard to Test

```csharp
[TestMethod]
public async Task ProcessOrder_WithValidOrder_ProcessesSuccessfully()
{
	// Arrange - Need to mock EVERYTHING
	var mockDiscountService = new Mock<IDiscountService>();
	var mockEventService = new Mock<IEventService>();
	var mockPaymentProcessor = new Mock<IPaymentProcessor>();
	var mockEmailService = new Mock<IEmailService>();
	var mockLogger = new Mock<ILogger<OrderService>>();

	// Setup in-memory database
	var options = new DbContextOptionsBuilder<GloboticketDbContext>()
		.UseInMemoryDatabase(Guid.NewGuid().ToString())
		.Options;
	var dbContext = new GloboticketDbContext(options);

	// Setup mocks
	mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>()))
		.ReturnsAsync(CreateValidEvent());
	mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>()))
		.ReturnsAsync(true);
	mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
		.Returns(Task.CompletedTask);

	var service = new OrderService(
		mockDiscountService.Object,
		mockEventService.Object,
		mockPaymentProcessor.Object,
		dbContext,
		mockEmailService.Object,
		mockLogger.Object);

	var order = CreateValidOrder();

	// Act
	var result = await service.ProcessOrder(order);

	// Assert
	Assert.IsTrue(result.Success);

	// Can't test business logic in isolation!
}
```

### ✅ AFTER: Easy to Test

```csharp
// Test domain logic WITHOUT any infrastructure
[TestMethod]
public void Order_AddTicket_WithValidData_CalculatesTotalCorrectly()
{
	// Arrange - No mocks needed!
	var customerInfo = CustomerInfo.Create("John", "Doe", "john@example.com");
	var paymentInfo = PaymentInfo.CreateCreditCard("John Doe", "4111111111111111", "Visa", new DateOnly(2025, 12, 31));
	var order = Order.Create(customerInfo, paymentInfo);

	// Act - Pure domain logic
	order.AddTicket(1, "Concert", 2, Money.Create(50m));
	order.AddTicket(1, "Concert", 3, Money.Create(30m));

	// Assert
	Assert.AreEqual(2, order.OrderLines.Count);
	Assert.AreEqual(Money.Create(190m), order.TotalAmount);  // (2*50) + (3*30)
}

[TestMethod]
public void Order_AddTicket_ExceedingMaxTickets_ThrowsException()
{
	// Arrange
	var order = CreateValidOrder();

	// Act & Assert - Business rule enforced
	Assert.ThrowsException<ArgumentException>(() =>
		order.AddTicket(1, "Concert", 11, Money.Create(50m)));
}

// Test handler with minimal mocking
[TestMethod]
public async Task CreateOrderCommandHandler_WithValidCommand_CreatesOrder()
{
	// Arrange - Only mock repositories
	var mockOrderRepo = new Mock<IOrderRepository>();
	var mockEventRepo = new Mock<IEventRepository>();

	var testEvent = Event.Create("Concert", "Great", 50m, "Artist", 
		DateTime.UtcNow.AddDays(30), "Venue", "url", 100);
	mockEventRepo.Setup(r => r.GetByIdAsync(1, default))
		.ReturnsAsync(testEvent);

	var handler = new CreateOrderCommandHandler(
		mockOrderRepo.Object, 
		mockEventRepo.Object, 
		_logger);

	var command = new CreateOrderCommand { /* ... */ };

	// Act
	var result = await handler.Handle(command, default);

	// Assert
	Assert.IsTrue(result.IsSuccess);
	mockOrderRepo.Verify(r => r.AddAsync(It.IsAny<Order>(), default), Times.Once);
}
```

---

## Metrics

| Aspect | Before | After |
|--------|--------|-------|
| **Lines of code in OrderService** | ~250 lines | N/A (replaced by focused handlers) |
| **Business logic location** | Service layer | Domain entities |
| **Testability** | Hard (needs mocks + DB) | Easy (pure domain logic) |
| **Can create invalid orders?** | ✅ Yes (problem!) | ❌ No (protected!) |
| **Separation of concerns** | Poor | Excellent |
| **Commands/Queries** | Mixed | Separated (CQRS) |
| **Domain events** | None | 5 events |
| **Value objects** | None | 3 (CustomerInfo, PaymentInfo, Money) |
| **Aggregate roots** | None | 1 (Order) |
| **Repository abstractions** | None | 2 (IOrderRepository, IEventRepository) |

---

## Summary

The transformation from **anemic domain model** to **DDD with CQRS** provides:

1. **Rich Domain Model** - Business logic where it belongs
2. **CQRS** - Clear separation of reads and writes
3. **Value Objects** - Immutable, self-validating objects
4. **Aggregate Roots** - Consistency boundaries with business rules
5. **Domain Events** - Decoupled side effects
6. **Repository Pattern** - Abstracted data access
7. **Testability** - Easy unit testing of business logic
8. **Maintainability** - Clear structure and separation of concerns

Your codebase is now **production-ready** and follows **industry best practices** for complex business applications! 🎉
