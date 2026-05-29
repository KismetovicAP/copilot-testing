using GloboticketWeb.Models;
using GloboticketWeb.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace GloboticketWeb.UnitTests.Services;

[TestClass]
public class BasketServiceTests
{
    private GloboticketDbContext _dbContext = null!;
    private BasketService _basketService = null!;
    private Mock<ILogger<BasketService>> _mockLogger = null!;

    [TestInitialize]
    public void Setup()
    {
        // Use in-memory database for testing
        var options = new DbContextOptionsBuilder<GloboticketDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new GloboticketDbContext(options);
        _mockLogger = new Mock<ILogger<BasketService>>();
        _basketService = new BasketService(_dbContext, _mockLogger.Object);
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
        var mockLogger = new Mock<ILogger<BasketService>>();

        // Act
        var service = new BasketService(dbContext, mockLogger.Object);

        // Assert
        Assert.IsNotNull(service);

        dbContext.Dispose();
    }

    [TestMethod]
    public async Task GetBasketItems_WithEmptyBasket_ReturnsEmptyList()
    {
        // Arrange
        var sessionId = "session123";

        // Act
        var result = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task AddToBasket_WithValidEvent_AddsTicketToBasket()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _basketService.AddToBasket(sessionId, testEvent.Id, 2);
        var basketItems = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(1, basketItems.Count);
        Assert.AreEqual(testEvent.Id, basketItems[0].EventId);
        Assert.AreEqual(2, basketItems[0].NumberOfSeats);
    }

    [TestMethod]
    public async Task AddToBasket_WithMultipleItems_AddsAllToBasket()
    {
        // Arrange
        var sessionId = "session123";
        var event1 = CreateValidEvent();
        var event2 = CreateValidEvent();
        event2.Id = 2;
        event2.Name = "Concert 2";

        await _dbContext.Events.AddAsync(event1);
        await _dbContext.Events.AddAsync(event2);
        await _dbContext.SaveChangesAsync();

        // Act
        var result1 = await _basketService.AddToBasket(sessionId, event1.Id, 2);
        var result2 = await _basketService.AddToBasket(sessionId, event2.Id, 3);
        var basketItems = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsTrue(result1.Success);
        Assert.IsTrue(result2.Success);
        Assert.AreEqual(2, basketItems.Count);
        Assert.AreEqual(event1.Id, basketItems[0].EventId);
        Assert.AreEqual(2, basketItems[0].NumberOfSeats);
        Assert.AreEqual(event2.Id, basketItems[1].EventId);
        Assert.AreEqual(3, basketItems[1].NumberOfSeats);
    }

    [TestMethod]
    public async Task AddToBasket_WithDifferentSessions_KeepsBasketsSeparate()
    {
        // Arrange
        var sessionId1 = "session123";
        var sessionId2 = "session456";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        await _basketService.AddToBasket(sessionId1, testEvent.Id, 2);
        await _basketService.AddToBasket(sessionId2, testEvent.Id, 3);
        var basket1 = await _basketService.GetBasketItems(sessionId1);
        var basket2 = await _basketService.GetBasketItems(sessionId2);

        // Assert
        Assert.AreEqual(1, basket1.Count);
        Assert.AreEqual(2, basket1[0].NumberOfSeats);
        Assert.AreEqual(1, basket2.Count);
        Assert.AreEqual(3, basket2[0].NumberOfSeats);
    }

    [TestMethod]
    public async Task RemoveFromBasket_WithExistingItem_RemovesItem()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        await _basketService.AddToBasket(sessionId, testEvent.Id, 2);
        var basketItems = await _basketService.GetBasketItems(sessionId);
        var ticketId = basketItems[0].Id;

        // Act
        var result = await _basketService.RemoveFromBasket(sessionId, ticketId);
        var updatedBasket = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(0, updatedBasket.Count);
    }

    [TestMethod]
    public async Task RemoveFromBasket_WithNonExistentItem_ReturnsFailed()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        await _basketService.AddToBasket(sessionId, testEvent.Id, 2);

        // Act
        var result = await _basketService.RemoveFromBasket(sessionId, 999);
        var basketItems = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
        Assert.AreEqual(1, basketItems.Count);
    }

    [TestMethod]
    public async Task RemoveFromBasket_WithNonExistentSession_ReturnsFailed()
    {
        // Arrange
        var sessionId = "nonexistent";

        // Act
        var result = await _basketService.RemoveFromBasket(sessionId, 1);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
    }

    [TestMethod]
    public async Task ClearBasket_WithItems_RemovesAllItems()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        await _basketService.AddToBasket(sessionId, testEvent.Id, 2);
        await _basketService.AddToBasket(sessionId, testEvent.Id, 3);

        // Act
        var result = await _basketService.ClearBasket(sessionId);
        var basketItems = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(0, basketItems.Count);
    }

    [TestMethod]
    public async Task ClearBasket_WithEmptyBasket_ReturnsSuccess()
    {
        // Arrange
        var sessionId = "session123";

        // Act
        var result = await _basketService.ClearBasket(sessionId);
        var basketItems = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(0, basketItems.Count);
    }

    [TestMethod]
    public async Task GetBasketTotal_WithEmptyBasket_ReturnsZero()
    {
        // Arrange
        var sessionId = "session123";

        // Act
        var total = await _basketService.GetBasketTotal(sessionId);

        // Assert
        Assert.AreEqual(0m, total);
    }

    [TestMethod]
    public async Task GetBasketTotal_WithSingleItem_ReturnsCorrectTotal()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        await _basketService.AddToBasket(sessionId, testEvent.Id, 2);

        // Act
        var total = await _basketService.GetBasketTotal(sessionId);

        // Assert
        Assert.AreEqual(100m, total); // 2 seats * 50
    }

    [TestMethod]
    public async Task GetBasketTotal_WithMultipleItems_ReturnsCorrectTotal()
    {
        // Arrange
        var sessionId = "session123";
        var event1 = CreateValidEvent();
        var event2 = CreateValidEvent();
        event2.Id = 2;
        event2.Name = "Concert 2";
        event2.TicketPrice = 30m;

        await _dbContext.Events.AddAsync(event1);
        await _dbContext.Events.AddAsync(event2);
        await _dbContext.SaveChangesAsync();

        await _basketService.AddToBasket(sessionId, event1.Id, 2);
        await _basketService.AddToBasket(sessionId, event2.Id, 3);

        // Act
        var total = await _basketService.GetBasketTotal(sessionId);

        // Assert
        Assert.AreEqual(190m, total); // (2*50) + (3*30) = 190
    }

    [TestMethod]
    public async Task GetBasketItemCount_WithEmptyBasket_ReturnsZero()
    {
        // Arrange
        var sessionId = "session123";

        // Act
        var count = await _basketService.GetBasketItemCount(sessionId);

        // Assert
        Assert.AreEqual(0, count);
    }

    [TestMethod]
    public async Task GetBasketItemCount_WithSingleItem_ReturnsCorrectCount()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        await _basketService.AddToBasket(sessionId, testEvent.Id, 3);
        var count = await _basketService.GetBasketItemCount(sessionId);

        // Assert
        Assert.AreEqual(3, count);
    }

    [TestMethod]
    public async Task GetBasketItemCount_WithMultipleItems_ReturnsSumOfSeats()
    {
        // Arrange
        var sessionId = "session123";
        var event1 = CreateValidEvent();
        var event2 = CreateValidEvent();
        event2.Id = 2;
        event2.Name = "Concert 2";

        await _dbContext.Events.AddAsync(event1);
        await _dbContext.Events.AddAsync(event2);
        await _dbContext.SaveChangesAsync();

        // Act
        await _basketService.AddToBasket(sessionId, event1.Id, 2);
        await _basketService.AddToBasket(sessionId, event2.Id, 5);
        var count = await _basketService.GetBasketItemCount(sessionId);

        // Assert
        Assert.AreEqual(7, count); // 2 + 5 = 7
    }

    [TestMethod]
    public async Task GetBasketItemCount_AfterRemovingItem_ReturnsUpdatedCount()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        await _basketService.AddToBasket(sessionId, testEvent.Id, 2);
        await _basketService.AddToBasket(sessionId, testEvent.Id, 3);
        var basketItems = await _basketService.GetBasketItems(sessionId);
        var ticketId = basketItems[0].Id;

        // Act
        await _basketService.RemoveFromBasket(sessionId, ticketId);
        var count = await _basketService.GetBasketItemCount(sessionId);

        // Assert
        Assert.AreEqual(3, count); // Only second item remains
    }

    [TestMethod]
    public async Task AddToBasket_WithZeroSeats_AddsTicketWithZeroSeats()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _basketService.AddToBasket(sessionId, testEvent.Id, 0);
        var basketItems = await _basketService.GetBasketItems(sessionId);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(1, basketItems.Count);
        Assert.AreEqual(0, basketItems[0].NumberOfSeats);
    }

    [TestMethod]
    public async Task AddToBasket_WithNullSessionId_ReturnsFailed()
    {
        // Arrange
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _basketService.AddToBasket(null!, testEvent.Id, 2);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
        Assert.IsTrue(result.ErrorMessage.Contains("Session ID"));
    }

    [TestMethod]
    public async Task AddToBasket_WithNegativeSeats_ReturnsFailed()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _basketService.AddToBasket(sessionId, testEvent.Id, -1);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
        Assert.IsTrue(result.ErrorMessage.Contains("negative"));
    }

    [TestMethod]
    public async Task AddToBasket_WithMoreThan10Seats_ReturnsFailed()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _basketService.AddToBasket(sessionId, testEvent.Id, 11);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
        Assert.IsTrue(result.ErrorMessage.Contains("10"));
    }

    [TestMethod]
    public async Task AddToBasket_WithNonExistentEvent_ReturnsFailed()
    {
        // Arrange
        var sessionId = "session123";

        // Act
        var result = await _basketService.AddToBasket(sessionId, 999, 2);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
        Assert.IsTrue(result.ErrorMessage.Contains("not found"));
    }

    [TestMethod]
    public async Task AddToBasket_WithPastEvent_ReturnsFailed()
    {
        // Arrange
        var sessionId = "session123";
        var testEvent = CreateValidEvent();
        testEvent.Date = DateTime.Now.AddDays(-1);
        await _dbContext.Events.AddAsync(testEvent);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _basketService.AddToBasket(sessionId, testEvent.Id, 2);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.IsNotNull(result.ErrorMessage);
        Assert.IsTrue(result.ErrorMessage.Contains("already occurred"));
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