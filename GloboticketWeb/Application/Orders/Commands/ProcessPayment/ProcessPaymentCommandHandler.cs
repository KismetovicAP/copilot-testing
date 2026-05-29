namespace GloboticketWeb.Application.Orders.Commands.ProcessPayment;

using MediatR;
using Microsoft.Extensions.Logging;
using GloboticketWeb.Application.Common;

/// <summary>
/// Handler for ProcessPaymentCommand
/// NOTE: Payment processing is currently handled within the OrderService.ProcessOrder method
/// This is a placeholder for future separation of concerns
/// </summary>
public sealed class ProcessPaymentCommandHandler : IRequestHandler<ProcessPaymentCommand, Result>
{
    private readonly ILogger<ProcessPaymentCommandHandler> _logger;

    public ProcessPaymentCommandHandler(ILogger<ProcessPaymentCommandHandler> logger)
    {
        _logger = logger;
    }

    public Task<Result> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
    {
        // Payment is currently processed as part of OrderService.ProcessOrder
        // In the future, this could be separated into its own command
        _logger.LogInformation("Payment command received for order {OrderId} (currently handled by OrderService)", request.OrderId);

        return Task.FromResult(Result.Success());
    }
}
