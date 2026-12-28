using LinaKids.Api.Models;

namespace LinaKids.Api.Services;

public interface IOrderNotifier
{
    Task NotifySellerNewOrderAsync(Order order, CancellationToken cancellationToken);
    Task NotifyCustomerStatusAsync(Order order, CancellationToken cancellationToken);
}

public sealed class LoggingOrderNotifier(ILogger<LoggingOrderNotifier> logger) : IOrderNotifier
{
    public Task NotifySellerNewOrderAsync(Order order, CancellationToken cancellationToken)
    {
        logger.LogInformation("New LinaKids order {OrderNumber} received. Configure WhatsApp Cloud API to deliver this notification.", order.OrderNumber);
        return Task.CompletedTask;
    }

    public Task NotifyCustomerStatusAsync(Order order, CancellationToken cancellationToken)
    {
        logger.LogInformation("Order {OrderNumber} status changed to {Status}. Configure WhatsApp Cloud API to notify the customer.", order.OrderNumber, order.Status);
        return Task.CompletedTask;
    }
}
