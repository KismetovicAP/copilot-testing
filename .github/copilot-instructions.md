# GitHub Copilot Instructions

## Project Context
- **Framework**: .NET 10 (LTS)
- **Project Type**: ASP.NET Core Razor Pages
- **Testing Framework**: MSTest with Moq
- **Database**: Entity Framework Core with SQLite

## Coding Style Preferences

### Naming Conventions

#### Fields and Properties
- **Private fields**: Use underscore prefix (`_fieldName`)
- **Properties**: PascalCase, no prefix
- **Constants**: PascalCase with descriptive names (e.g., `MaxTicketsPerOrder`)
- **Method parameters**: camelCase

**Example:**
```csharp
private readonly IEmailService _emailService;
private readonly ILogger<OrderService> _logger;
private const int MaxItemsPerPage = 50;

public string CustomerName { get; set; }

public async Task ProcessAsync(string orderId)
{
	// implementation
}
```

#### No Magic Numbers
Always extract magic numbers to named constants:
```csharp
// ❌ Bad
if (tickets.Count > 10)

// ✅ Good
private const int MaxTicketsPerOrder = 10;
if (tickets.Count > MaxTicketsPerOrder)
```

### Dependency Injection

#### Constructor Injection
Always use constructor injection for dependencies. Never instantiate services directly with `new`.

```csharp
// ❌ Bad
var emailService = new EmailService();
await emailService.SendAsync(...);

// ✅ Good
private readonly IEmailService _emailService;

public OrderService(IEmailService emailService)
{
	_emailService = emailService;
}
```

#### Service Registration
Register all services in `Program.cs`:
```csharp
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IEmailService, EmailService>();
```

### Error Handling

#### Use Try-Catch with Specific Exceptions
```csharp
try
{
	await _paymentProcessor.ProcessPayment(amount);
	return Result.Success();
}
catch (PaymentException ex)
{
	_logger.LogError(ex, "Payment failed for order {OrderId}", orderId);
	return Result.Failed($"Payment failed: {ex.Message}");
}
catch (DbUpdateException ex)
{
	_logger.LogError(ex, "Database error");
	return Result.Failed("Database error occurred");
}
```

#### Always Log Errors
Include structured logging with context:
```csharp
_logger.LogError(ex, "Failed to process order {OrderId} for customer {Email}", 
	order.Id, order.CustomerDetails.Email);
```

#### Custom Exceptions
Create custom exceptions for domain-specific errors:
```csharp
public class PaymentException : Exception
{
	public PaymentException(string message) : base(message) { }
	public PaymentException(string message, Exception innerException) 
		: base(message, innerException) { }
}
```

### Return Types

#### Use Result Objects Instead of Bool
```csharp
// ❌ Bad
public async Task<bool> ProcessOrder(Order order)
{
	if (!IsValid(order))
		return false;
	// ...
	return true;
}

// ✅ Good
public async Task<OrderResult> ProcessOrder(Order order)
{
	if (!IsValid(order))
		return OrderResult.Failed("Validation failed");
	// ...
	return OrderResult.Successful(order);
}

public record OrderResult
{
	public bool Success { get; init; }
	public string? ErrorMessage { get; init; }
	public Order? Order { get; init; }

	public static OrderResult Successful(Order order) => 
		new() { Success = true, Order = order };

	public static OrderResult Failed(string errorMessage) => 
		new() { Success = false, ErrorMessage = errorMessage };
}
```

### Async/Await

#### Always Use Async for I/O Operations
```csharp
// Database operations
var order = await _dbContext.Orders.FindAsync(orderId);
await _dbContext.SaveChangesAsync();

// HTTP calls
var response = await _httpClient.GetAsync(url);

// Email/External services
await _emailService.SendEmailAsync(recipient, subject, body);
```

#### Async Method Naming
Always suffix async methods with `Async`:
```csharp
public async Task<Order?> GetOrderAsync(int orderId)
public async Task<bool> ValidateAsync(Order order)
```

#### Provide Both Sync and Async (When Needed)
```csharp
// New async method (preferred)
public async Task<Event?> GetEventAsync(int eventId)
{
	return await _context.Events.FindAsync(eventId);
}

// Legacy sync method (marked obsolete)
[Obsolete("Use GetEventAsync instead")]
public Event GetEvent(int eventId)
{
	return GetEventAsync(eventId).GetAwaiter().GetResult();
}
```

### Validation Patterns

#### Split Complex Validation
Break down validation into focused methods:
```csharp
private async Task<(bool isValid, string errorMessage)> ValidateOrderAsync(Order order)
{
	var customerValidation = ValidateCustomerDetails(order.CustomerDetails);
	if (!customerValidation.isValid)
		return customerValidation;

	var paymentValidation = ValidatePaymentInfo(order.PaymentInfo);
	if (!paymentValidation.isValid)
		return paymentValidation;

	return (true, string.Empty);
}

private static (bool isValid, string errorMessage) ValidateCustomerDetails(Customer? customer)
{
	if (customer is null)
		return (false, "Customer details are required");

	if (string.IsNullOrWhiteSpace(customer.Email))
		return (false, "Customer email is required");

	return (true, string.Empty);
}
```

#### Use Tuple Returns for Validation
```csharp
private static (bool isValid, decimal total, string errorMessage) ValidateAndCalculate(List<Item> items)
{
	if (items.Count == 0)
		return (false, 0, "At least one item required");

	decimal total = items.Sum(i => i.Price);
	return (true, total, string.Empty);
}
```

### Modern C# Features

#### Use Pattern Matching
```csharp
// Null checks
if (customer is null)
	return false;

if (order is not null && order.Status == OrderStatus.Paid)
	// ...

// Type patterns
if (exception is PaymentException paymentEx)
	_logger.LogError(paymentEx, "Payment failed");
```

#### Use Records for DTOs and Results
```csharp
public record OrderResult
{
	public bool Success { get; init; }
	public string? ErrorMessage { get; init; }
}

public record CustomerDto(string FirstName, string LastName, string Email);
```

#### Use String Interpolation with Format Specifiers
```csharp
// Currency
$"Total: ${order.TotalPrice:F2}"

// Dates
$"Order date: {order.Date:yyyy-MM-dd}"
```

### Code Organization

#### Single Responsibility Principle
Each method should do one thing:
```csharp
public async Task<OrderResult> ProcessOrder(Order order)
{
	// Step 1: Validate
	var validation = await ValidateOrderAsync(order);
	if (!validation.isValid)
		return OrderResult.Failed(validation.errorMessage);

	// Step 2: Calculate
	var (isValid, total, error) = CalculateTotal(order.Items);
	if (!isValid)
		return OrderResult.Failed(error);

	// Step 3: Process payment
	await ProcessPaymentAsync(order);

	// Step 4: Save
	await SaveOrderAsync(order);

	// Step 5: Notify
	await SendNotificationAsync(order);

	return OrderResult.Successful(order);
}
```

#### Fire-and-Forget for Non-Critical Operations
```csharp
// Don't block on email failures
_ = SendConfirmationEmailAsync(order);

private async Task SendConfirmationEmailAsync(Order order)
{
	try
	{
		await _emailService.SendEmailAsync(...);
	}
	catch (Exception ex)
	{
		_logger.LogError(ex, "Failed to send email for order {OrderId}", order.Id);
		// Don't throw - email failure shouldn't fail the order
	}
}
```

### Testing Practices

#### Use In-Memory Database for EF Core Tests
```csharp
[TestInitialize]
public void Setup()
{
	var options = new DbContextOptionsBuilder<MyDbContext>()
		.UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
		.Options;

	_dbContext = new MyDbContext(options);
	// ... setup mocks
}

[TestCleanup]
public void Cleanup()
{
	_dbContext?.Dispose();
}
```

#### Mock All External Dependencies
```csharp
private Mock<IEmailService> _mockEmailService = null!;
private Mock<IPaymentProcessor> _mockPaymentProcessor = null!;
private Mock<ILogger<OrderService>> _mockLogger = null!;

[TestInitialize]
public void Setup()
{
	_mockEmailService = new Mock<IEmailService>();
	_mockPaymentProcessor = new Mock<IPaymentProcessor>();
	_mockLogger = new Mock<ILogger<OrderService>>();

	_service = new OrderService(
		_mockEmailService.Object,
		_mockPaymentProcessor.Object,
		_mockLogger.Object);
}
```

#### Test Method Naming
Use descriptive names that explain the scenario:
```csharp
[TestMethod]
public async Task ProcessOrder_WithInvalidEmail_ReturnsFailed()

[TestMethod]
public async Task ProcessOrder_WithValidOrder_ReturnsSuccess()

[TestMethod]
public async Task ProcessOrder_WhenPaymentFails_RollsBackChanges()
```

#### Assert with Context
```csharp
// ❌ Bad
Assert.IsFalse(result);

// ✅ Good
Assert.IsFalse(result.Success);
Assert.IsNotNull(result.ErrorMessage);
Assert.IsTrue(result.ErrorMessage.Contains("email"));
```

### Documentation

#### XML Comments for Public APIs
```csharp
/// <summary>
/// Processes an order including payment, inventory, and notifications.
/// </summary>
/// <param name="order">The order to process.</param>
/// <returns>A result indicating success or failure with details.</returns>
public async Task<OrderResult> ProcessOrder(Order order)
```

#### Inline Comments for Complex Logic Only
```csharp
// Don't over-comment obvious code
// ❌ Bad
// Loop through tickets
foreach (var ticket in order.Tickets)

// ✅ Good - comment explains WHY, not WHAT
// Validate seats before payment to avoid refunds
foreach (var ticket in order.Tickets)
{
	if (!await _eventService.AreSeatsAvailableAsync(ticket.EventId))
		return OrderResult.Failed("Seats no longer available");
}
```

## ASP.NET Core Razor Pages Specific

### Page Model Structure
```csharp
public class OrderModel : PageModel
{
	private readonly IOrderService _orderService;
	private readonly ILogger<OrderModel> _logger;

	[BindProperty]
	public OrderInputModel Input { get; set; } = null!;

	public OrderModel(IOrderService orderService, ILogger<OrderModel> logger)
	{
		_orderService = orderService;
		_logger = logger;
	}

	public async Task<IActionResult> OnPostAsync()
	{
		if (!ModelState.IsValid)
			return Page();

		var result = await _orderService.ProcessOrder(Input.ToOrder());

		if (!result.Success)
		{
			ModelState.AddModelError(string.Empty, result.ErrorMessage!);
			return Page();
		}

		return RedirectToPage("./Success");
	}
}
```

## What to Avoid

### Anti-Patterns
- ❌ Service Locator pattern (use constructor injection)
- ❌ Swallowing exceptions without logging
- ❌ Blocking async code with `.Result` or `.Wait()`
- ❌ Returning `null` (use nullable types and check explicitly)
- ❌ Long methods (>30 lines suggests refactoring needed)
- ❌ Deep nesting (>3 levels suggests extraction needed)

### Performance
- ✅ Use `async`/`await` for I/O operations
- ✅ Use `StringBuilder` for string concatenation in loops
- ✅ Use `LINQ` appropriately (avoid multiple enumerations)
- ✅ Dispose resources properly (use `using` statements)

## Summary

**Core Principles:**
1. **Dependency Injection** - Never use `new` for services
2. **Async/Await** - Always use for I/O operations
3. **Result Objects** - Better than bool returns
4. **Error Handling** - Log everything, handle gracefully
5. **Validation** - Split into focused methods
6. **Modern C#** - Use pattern matching, records, tuples
7. **Testing** - Mock external dependencies, use in-memory DB
8. **Naming** - Consistent, descriptive, following conventions
