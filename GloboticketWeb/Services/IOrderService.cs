using GloboticketWeb.Models;

namespace GloboticketWeb.Services;

public interface IOrderService
{
    Task<OrderResult> ProcessOrder(Order order);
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
