using GloboticketWeb.Models;
using GloboticketWeb.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace GloboticketWeb.UnitTests.Services;

[TestClass]
public class OrderServiceTests
{
    private Mock<IDiscountService> _mockDiscountService = null!;
    private Mock<IEventService> _mockEventService = null!;
    private Mock<IPaymentProcessor> _mockPaymentProcessor = null!;
    private Mock<IEmailService> _mockEmailService = null!;
    private Mock<ILogger<OrderService>> _mockLogger = null!;
    private GloboticketDbContext _dbContext = null!;
    private OrderService _orderService = null!;

    [TestInitialize]
    public void Setup()
    {
        // Use in-memory database for testing
        var options = new DbContextOptionsBuilder<GloboticketDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new GloboticketDbContext(options);

        _mockDiscountService = new Mock<IDiscountService>();
        _mockEventService = new Mock<IEventService>();
        _mockPaymentProcessor = new Mock<IPaymentProcessor>();
        _mockEmailService = new Mock<IEmailService>();
        _mockLogger = new Mock<ILogger<OrderService>>();

        _orderService = new OrderService(
            _mockDiscountService.Object,
            _mockEventService.Object,
            _mockPaymentProcessor.Object,
            _dbContext,
            _mockEmailService.Object,
            _mockLogger.Object);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _dbContext?.Dispose();
    }

    [TestMethod]
    public void Constructor_WithValidDependencies_InitializesService()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<GloboticketDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var dbContext = new GloboticketDbContext(options);

        var mockDiscountService = new Mock<IDiscountService>();
        var mockEventService = new Mock<IEventService>();
        var mockPaymentProcessor = new Mock<IPaymentProcessor>();
        var mockEmailService = new Mock<IEmailService>();
        var mockLogger = new Mock<ILogger<OrderService>>();

        // Act
        var service = new OrderService(
            mockDiscountService.Object,
            mockEventService.Object,
            mockPaymentProcessor.Object,
            dbContext,
            mockEmailService.Object,
            mockLogger.Object);

        // Assert
        Assert.IsNotNull(service);

        dbContext.Dispose();
    }

    [TestMethod]
    public async Task ProcessOrder_WithInvalidOrder_ReturnsFailed()
    {
        // Arrange
        var order = CreateValidOrder();
        order.CustomerDetails.Email = "";

        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
        Assert.IsTrue(result.ErrorMessage.Contains("email"));
    }

    [TestMethod]
    public async Task ProcessOrder_WithNegativeSeats_ReturnsFailed()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = -1;

        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsTrue(result.ErrorMessage!.Contains("negative"));
    }

    [TestMethod]
    public async Task ProcessOrder_WithMoreThan10Seats_ReturnsFalse()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 11;
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsFalse(result.Success);
    }

    [TestMethod]
    public async Task ProcessOrder_WithValidOrderNoDiscount_ProcessesSuccessfully()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 2;
        order.Tickets[0].Price = 50m;
        order.DiscountCode = null;
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(100m, order.TotalPrice);
        Assert.AreEqual(OrderStatus.Paid, order.Status);
        _mockPaymentProcessor.Verify(p => p.ProcessPayment(100m, order.PaymentInfo), Times.Once);
        
        // Verify order was saved to database
        var savedOrder = await _dbContext.Orders.FindAsync(order.Id);
        Assert.IsNotNull(savedOrder);
        Assert.AreEqual(OrderStatus.Paid, savedOrder.Status);
    }

    [TestMethod]
    public async Task ProcessOrder_WithValidDiscountCode_AppliesDiscount()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 2;
        order.Tickets[0].Price = 50m;
        order.DiscountCode = "SAVE10";
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockDiscountService.Setup(d => d.IsValidDiscountCode("SAVE10")).Returns(true);
        _mockDiscountService.Setup(d => d.ApplyDiscount(100m, "SAVE10")).Returns(90m);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(90m, order.TotalPrice);
        _mockDiscountService.Verify(d => d.IsValidDiscountCode("SAVE10"), Times.Once);
        _mockDiscountService.Verify(d => d.ApplyDiscount(100m, "SAVE10"), Times.Once);
    }

    [TestMethod]
    public async Task ProcessOrder_WithInvalidDiscountCode_DoesNotApplyDiscount()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 2;
        order.Tickets[0].Price = 50m;
        order.DiscountCode = "INVALID";
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockDiscountService.Setup(d => d.IsValidDiscountCode("INVALID")).Returns(false);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(100m, order.TotalPrice);
        _mockDiscountService.Verify(d => d.IsValidDiscountCode("INVALID"), Times.Once);
        _mockDiscountService.Verify(d => d.ApplyDiscount(It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task ProcessOrder_WithEmptyDiscountCode_DoesNotApplyDiscount()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 2;
        order.Tickets[0].Price = 50m;
        order.DiscountCode = "";
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(100m, order.TotalPrice);
        _mockDiscountService.Verify(d => d.IsValidDiscountCode(It.IsAny<string>()), Times.Never);
        _mockDiscountService.Verify(d => d.ApplyDiscount(It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    public async Task ProcessOrder_WithMultipleTickets_CalculatesTotalCorrectly()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 2;
        order.Tickets[0].Price = 50m;
        order.Tickets.Add(new Ticket
        {
            Id = 2,
            NumberOfSeats = 3,
            Price = 30m,
            Event = CreateValidEvent()
        });
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(190m, order.TotalPrice); // (2*50) + (3*30) = 190
    }

    [TestMethod]
    public async Task ProcessOrder_WithValidOrder_SetsStatusToConfirmedThenPaid()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 1;
        order.Tickets[0].Price = 50m;
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(OrderStatus.Paid, order.Status);
    }

    [TestMethod]
    public async Task ProcessOrder_WithZeroSeats_ProcessesSuccessfully()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 0;
        order.Tickets[0].Price = 50m;
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(0m, order.TotalPrice);
    }

    [TestMethod]
    public async Task ProcessOrder_WithExactly10Seats_ProcessesSuccessfully()
    {
        // Arrange
        var order = CreateValidOrder();
        order.Tickets[0].NumberOfSeats = 10;
        order.Tickets[0].Price = 50m;
        
        _mockEventService.Setup(e => e.GetEventAsync(It.IsAny<int>())).ReturnsAsync(CreateValidEvent());
        _mockEventService.Setup(e => e.AreSeatsAvailableAsync(It.IsAny<int>(), It.IsAny<int>())).ReturnsAsync(true);
        _mockPaymentProcessor.Setup(p => p.ProcessPayment(It.IsAny<decimal>(), It.IsAny<Payment>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _orderService.ProcessOrder(order);

        // Assert
        Assert.IsTrue(result.Success, $"Order processing failed: {result.ErrorMessage}");
        Assert.AreEqual(500m, order.TotalPrice);
    }

    private Order CreateValidOrder()
    {
        return new Order
        {
            Id = 1,
            CustomerDetails = new Customer
            {
                Id = 1,
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@example.com"
            },
            PaymentInfo = new Payment
            {
                Id = 1,
                PaymentMethod = "CreditCard",
                CreditCardName = "John Doe",
                CreditCardNumber = "4111111111111111"
            },
            Tickets = new List<Ticket>
            {
                new Ticket
                {
                    Id = 1,
                    NumberOfSeats = 1,
                    Price = 50m,
                    Event = CreateValidEvent()
                }
            },
            DiscountCode = null,
            Status = OrderStatus.Pending
        };
    }

    private Event CreateValidEvent()
    {
        return new Event
        {
            Id = 1,
            Name = "Concert",
            Description = "A great concert",
            TicketPrice = 50m,
            Artist = "Artist Name",
            Date = DateTime.Now.AddDays(30),
            Venue = "Concert Hall",
            ImageUrl = "https://example.com/image.jpg"
        };
    }
}
