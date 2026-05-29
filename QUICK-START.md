# Quick Start Guide - New DDD/CQRS Architecture

## ⚡ 5-Minute Quick Start

### 1. Verify Everything Works

```powershell
# Navigate to solution directory
cd C:\Users\Adnan.Kismetovic\source\repos\copilot-testing

# Build solution
dotnet build

# Run all tests (should all pass ✅)
dotnet test

# Run the application
cd GloboticketWeb
dotnet run
```

**Expected Output**: ✅ All green, no errors

### 2. Understand What You Have

**Two Ways to Do Things:**

#### Option A: Legacy Way (Still Works)
```csharp
// Inject IOrderService
private readonly IOrderService _orderService;

// Use it
var result = await _orderService.ProcessOrder(order);
```

#### Option B: New CQRS Way (Recommended for New Code)
```csharp
// Inject IMediator
private readonly IMediator _mediator;

// Send a command
var command = new CreateOrderCommand { /* ... */ };
var result = await _mediator.Send(command);
```

### 3. Key Files to Know

| File | Purpose |
|------|---------|
| `FINAL-SUMMARY.md` | **Start here** - Complete overview |
| `DDD-CQRS-Architecture.md` | Deep dive into architecture |
| `MIGRATION-GUIDE.md` | How to migrate code |
| `BEFORE-AFTER-COMPARISON.md` | Visual comparisons |
| `CURRENT-STATE.md` | Current hybrid state |

## 📚 Learning Path

### Step 1: Understand the Domain (10 min)
Read these files to see the new domain model:
- `GloboticketWeb\Domain\Entities\Order.cs` - Order aggregate
- `GloboticketWeb\Domain\ValueObjects\Money.cs` - Money value object
- `GloboticketWeb\Domain\Events\OrderEvents.cs` - Domain events

### Step 2: See CQRS in Action (10 min)
Read these to understand commands and queries:
- `GloboticketWeb\Application\Orders\Commands\CreateOrder\CreateOrderCommand.cs`
- `GloboticketWeb\Application\Orders\Commands\CreateOrder\CreateOrderCommandHandler.cs`
- `GloboticketWeb\Application\Orders\Queries\GetOrder\GetOrderQuery.cs`

### Step 3: Try It Out (20 min)
Create a simple test to experiment with the domain model:

```csharp
[TestMethod]
public void ExperimentWithDomainModel()
{
	// Create value objects
	var customer = CustomerInfo.Create("Jane", "Smith", "jane@example.com");
	var payment = PaymentInfo.CreateCreditCard(
		"Jane Smith", 
		"4111111111111111", 
		"Visa", 
		new DateOnly(2026, 6, 30));

	// Create order aggregate
	var order = Order.Create(customer, payment);

	// Add tickets (business rules enforced!)
	order.AddTicket(1, "Rock Concert", 3, Money.Create(75m));

	// Confirm order
	order.Confirm();

	// Check results
	Assert.AreEqual(Money.Create(225m), order.TotalAmount); // 3 * 75
	Assert.AreEqual(OrderStatus.Confirmed, order.Status);
}
```

## 🎯 Common Tasks

### Task: Create a New Command

1. **Define the command** (what you want to do):
```csharp
// Application/Orders/Commands/CancelOrder/CancelOrderCommand.cs
public record CancelOrderCommand : IRequest<Result>
{
	public required int OrderId { get; init; }
	public required string Reason { get; init; }
}
```

2. **Create the handler** (how to do it):
```csharp
// Application/Orders/Commands/CancelOrder/CancelOrderCommandHandler.cs
public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand, Result>
{
	private readonly IOrderService _orderService; // Using legacy for now

	public async Task<Result> Handle(CancelOrderCommand request, CancellationToken ct)
	{
		// Implementation here
		return Result.Success();
	}
}
```

3. **Use it**:
```csharp
var command = new CancelOrderCommand 
{ 
	OrderId = 123, 
	Reason = "Customer requested" 
};
var result = await _mediator.Send(command);
```

### Task: Create a New Query

1. **Define the query**:
```csharp
// Application/Orders/Queries/GetOrdersByCustomer/GetOrdersByCustomerQuery.cs
public record GetOrdersByCustomerQuery : IRequest<Result<List<OrderDto>>>
{
	public required string Email { get; init; }
}
```

2. **Create the handler**:
```csharp
// Application/Orders/Queries/GetOrdersByCustomer/GetOrdersByCustomerQueryHandler.cs
public class GetOrdersByCustomerQueryHandler : IRequestHandler<GetOrdersByCustomerQuery, Result<List<OrderDto>>>
{
	private readonly GloboticketDbContext _dbContext;

	public async Task<Result<List<OrderDto>>> Handle(GetOrdersByCustomerQuery request, CancellationToken ct)
	{
		var orders = await _dbContext.Orders
			.Where(o => o.CustomerDetails.Email == request.Email)
			.ToListAsync(ct);

		var dtos = orders.Select(o => /* map to DTO */).ToList();
		return Result<List<OrderDto>>.Success(dtos);
	}
}
```

### Task: Test Domain Logic

```csharp
[TestMethod]
public void Order_CannotAddTicketsAfterConfirmation()
{
	// Arrange
	var order = CreateTestOrder();
	order.AddTicket(1, "Event", 2, Money.Create(50m));
	order.Confirm();

	// Act & Assert
	Assert.ThrowsException<InvalidOperationException>(() =>
		order.AddTicket(2, "Another Event", 1, Money.Create(25m)));
}
```

## 🔍 Debugging Tips

### See What's Happening with Logging

All handlers log their actions. Check the output:
```csharp
_logger.LogInformation("Order {OrderId} created successfully", order.Id);
```

### Use Domain Events to Track Flow

```csharp
// After an order is paid, you'll see:
// 1. OrderConfirmedEvent raised
// 2. OrderPaidEvent raised
// 3. OrderPaidEventHandler sends email
```

### Check Test Output

When tests fail, the error message shows the business rule that was violated:
```
ArgumentException: Cannot order more than 10 tickets per order
```

## 💡 Best Practices

### ✅ DO
- Use commands for write operations
- Use queries for read operations
- Put business logic in domain entities
- Use value objects for complex types (Money, Email, etc.)
- Test domain logic without database
- Use Result<T> for operation outcomes

### ❌ DON'T
- Don't put business logic in handlers
- Don't expose domain entities to UI
- Don't skip validation in value objects
- Don't make value objects mutable
- Don't use magic numbers (use constants)

## 🚀 Going Further

### Want to Add a New Feature?

Use CQRS:
1. Create command/query
2. Create handler
3. Test it
4. Use from Razor Page

### Want to Enforce a New Business Rule?

Add to domain entity:
```csharp
public void SetMaxTickets(int max)
{
	if (max <= 0)
		throw new ArgumentException("Max must be positive");

	if (_orderLines.Sum(ol => ol.NumberOfSeats) > max)
		throw new InvalidOperationException($"Order already has more than {max} tickets");
}
```

### Want Better Observability?

Add domain events:
```csharp
AddDomainEvent(new OrderMaxTicketsChangedEvent(this, max));
```

## 📞 Need Help?

1. **Architecture Questions**: Read `DDD-CQRS-Architecture.md`
2. **Migration Questions**: Read `MIGRATION-GUIDE.md`
3. **Code Examples**: Read `BEFORE-AFTER-COMPARISON.md`
4. **Current State**: Read `CURRENT-STATE.md`

## ✅ Checklist: Am I Ready?

- [ ] I can build the solution
- [ ] All tests pass
- [ ] I understand the domain model
- [ ] I know what a command is
- [ ] I know what a query is
- [ ] I've read FINAL-SUMMARY.md
- [ ] I know both legacy and new ways work

If all checked, you're ready to go! 🎉

## Quick Reference Card

```
LEGACY WAY:
-----------
Services → DbContext → Database

NEW WAY:
--------
Command/Query → Handler → Domain → Repository → DbContext → Database

DOMAIN CONCEPTS:
----------------
Entity          = Has identity, mutable
Value Object    = No identity, immutable
Aggregate Root  = Entity that controls access to others
Domain Event    = Something important that happened
Repository      = Abstraction for data access

CQRS CONCEPTS:
--------------
Command         = Write operation (changes state)
Query           = Read operation (no side effects)
Handler         = Processes command/query
Result<T>       = Outcome of operation
```

---

**Ready to build better software? You have all the tools!** 🛠️✨
