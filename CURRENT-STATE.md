# Current State: Hybrid Architecture

## What's Working Now

The application is currently in a **hybrid state** that supports both legacy and new architectures:

### ✅ Fully Functional
1. **Legacy OrderService** - All existing tests pass
2. **CQRS Infrastructure** - MediatR is configured and ready
3. **Domain Model** - Complete DDD entities, value objects, and events created
4. **Application Layer** - Commands and queries defined

### 🔄 Transitional
1. **CQRS Handlers** - Currently delegate to legacy services
   - `CreateOrderCommandHandler` → uses `IOrderService.ProcessOrder()`
   - `GetOrderQueryHandler` → queries legacy `DbContext` directly
   - This ensures immediate functionality while preserving new architecture

### 📦 Ready But Not Active
1. **Domain Entities** (Order, Event, OrderLine)
2. **Value Objects** (CustomerInfo, PaymentInfo, Money)
3. **Domain Events** (OrderPaid, OrderConfirmed, etc.)
4. **New DbContext** (`Infrastructure.Persistence.GloboticketDbContext`)
5. **Repositories** (OrderRepository, EventRepository)

## Architecture Flow

### Current (Hybrid) Flow
```
Razor Page
	↓
IOrderService (legacy)
	↓
Legacy DbContext
	↓
SQLite Database
```

### CQRS Flow (works but uses legacy underneath)
```
Razor Page
	↓
MediatR.Send(CreateOrderCommand)
	↓
CreateOrderCommandHandler
	↓
IOrderService (legacy) ← Temporary delegation
	↓
Legacy DbContext
	↓
SQLite Database
```

### Target Flow (after migration)
```
Razor Page
	↓
MediatR.Send(CreateOrderCommand)
	↓
CreateOrderCommandHandler
	↓
Domain.Entities.Order (business logic)
	↓
IOrderRepository
	↓
New DbContext
	↓
SQLite Database
```

## How to Run

### 1. Build the Solution
```powershell
dotnet build
```

### 2. Run Existing Tests (Should All Pass)
```powershell
dotnet test
```

### 3. Run the Application
```powershell
cd GloboticketWeb
dotnet run
```

## Testing the New CQRS Architecture

While the new domain entities aren't yet persisted, you can test them:

```csharp
// Example: Testing domain logic
[TestMethod]
public void Order_AddTicket_CalculatesCorrectly()
{
	// Arrange
	var customerInfo = CustomerInfo.Create("John", "Doe", "john@example.com");
	var paymentInfo = PaymentInfo.CreateCreditCard("John Doe", "4111", "Visa", new DateOnly(2025, 12, 31));
	var order = Order.Create(customerInfo, paymentInfo);

	// Act
	order.AddTicket(1, "Concert", 2, Money.Create(50m));
	order.AddTicket(1, "Concert", 3, Money.Create(30m));

	// Assert
	Assert.AreEqual(Money.Create(190m), order.TotalAmount);
}
```

## Migration Path

### Phase 1: ✅ DONE - Structure Created
- Domain layer complete
- Application layer (CQRS) complete
- Infrastructure layer complete
- Documentation complete

### Phase 2: 🔄 CURRENT - Hybrid Operation
- CQRS handlers use legacy services
- Both architectures work side-by-side
- All existing tests pass
- Zero breaking changes

### Phase 3: 📋 TODO - Database Migration
To fully activate the new architecture:

1. **Create new database schema**
   ```powershell
   cd GloboticketWeb
   dotnet ef migrations add InitialDomainModel --context GloboticketWeb.Infrastructure.Persistence.GloboticketDbContext
   ```

2. **Migrate data** from old schema to new
   - Write a data migration script
   - Convert legacy Orders to new Order aggregates
   - Convert legacy Events to new Event entities

3. **Update handlers** to use repositories instead of legacy services
   ```csharp
   // In CreateOrderCommandHandler.cs
   // Replace: IOrderService _orderService
   // With: IOrderRepository _orderRepository
   ```

4. **Switch DbContext** in Program.cs
   ```csharp
   // Remove: Legacy DbContext registration
   // Keep: New Infrastructure.Persistence.GloboticketDbContext
   ```

5. **Update Razor Pages** to use MediatR commands
   ```csharp
   // Instead of: _orderService.ProcessOrder(order)
   // Use: await _mediator.Send(new CreateOrderCommand { ... })
   ```

## Key Files

### Domain Layer
- `Domain/Entities/Order.cs` - Order aggregate root
- `Domain/ValueObjects/CustomerInfo.cs` - Customer value object
- `Domain/ValueObjects/Money.cs` - Money value object
- `Domain/Events/OrderEvents.cs` - Domain events

### Application Layer  
- `Application/Orders/Commands/CreateOrder/` - Create order command
- `Application/Orders/Queries/GetOrder/` - Get order query

### Infrastructure Layer
- `Infrastructure/Persistence/GloboticketDbContext.cs` - New DbContext
- `Infrastructure/Repositories/OrderRepository.cs` - Repository implementation
- `Infrastructure/Adapters/LegacyModelAdapter.cs` - Adapters for conversion

### Documentation
- `DDD-CQRS-Architecture.md` - Complete architecture guide
- `MIGRATION-GUIDE.md` - Step-by-step migration instructions
- `BEFORE-AFTER-COMPARISON.md` - Visual comparisons

## Benefits of Current State

1. **No Breaking Changes** - Everything works as before
2. **Gradual Migration** - Can migrate feature by feature
3. **Risk Mitigation** - Can roll back easily if needed
4. **Learning Opportunity** - Team can learn new patterns gradually
5. **Both Patterns Available** - Can use whichever fits the task

## Common Questions

### Q: Can I use the new CQRS commands now?
**A:** Yes! The commands work by delegating to legacy services, so they're fully functional.

### Q: When will the new domain entities be used?
**A:** After Phase 3 (database migration) is complete. Until then, they exist as a blueprint.

### Q: Will my existing tests break?
**A:** No. All existing tests use the legacy OrderService and will continue to work.

### Q: Can I write new tests using the domain model?
**A:** Yes! Domain entities can be tested independently without any database.

### Q: How long to complete the migration?
**A:** Phase 3 can be done incrementally:
- Database migration: 1-2 days
- Update handlers: 1 day
- Update Razor Pages: 2-3 days (one page at a time)
- Total: ~1 week with testing

## Verifying Everything Works

Run these commands to verify:

```powershell
# Build solution
dotnet build

# Run all tests
dotnet test

# Run specific test we fixed
dotnet test --filter "ProcessOrder_WithMultipleTickets_CalculatesTotalCorrectly"

# Run the application
cd GloboticketWeb
dotnet run
```

All should succeed! ✅
