using GloboticketWeb.Models;

namespace GloboticketWeb.Services;

public interface IBasketService
{
    Task<List<Ticket>> GetBasketItems(string sessionId);
    Task<BasketResult> AddToBasket(string sessionId, int eventId, int numberOfSeats);
    Task<BasketResult> RemoveFromBasket(string sessionId, int ticketId);
    Task<BasketResult> ClearBasket(string sessionId);
    Task<decimal> GetBasketTotal(string sessionId);
    Task<int> GetBasketItemCount(string sessionId);
}