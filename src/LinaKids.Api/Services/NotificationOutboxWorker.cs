using LinaKids.Api.Data;
using LinaKids.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LinaKids.Api.Services;

public sealed class NotificationOutboxWorker(
    IServiceScopeFactory scopeFactory,
    IOrderNotifier notifier,
    ILogger<NotificationOutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private const int BatchSize = 10;
    private const int MaxAttempts = 10;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Notification outbox processing failed.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var pushNotifier = scope.ServiceProvider.GetRequiredService<ICustomerPushNotifier>();
        var pending = await db.NotificationOutbox
            .Include(x => x.Order)
            .Where(x => x.SentAt == null && x.FailedAt == null && x.NextAttemptAt <= DateTimeOffset.UtcNow)
            .OrderBy(x => x.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var item in pending)
        {
            bool accepted;
            try
            {
                accepted = item.NotificationType switch
                {
                    "SellerNewOrder" => await notifier.NotifySellerNewOrderAsync(item.Order, ct),
                    "CustomerStatus" => await notifier.NotifyCustomerStatusAsync(item.Order, ct),
                    "CustomerPush" => await pushNotifier.NotifyStatusAsync(item.Order, ct),
                    _ => throw new InvalidOperationException($"Unknown notification type: {item.NotificationType}")
                };
            }
            catch (Exception ex)
            {
                accepted = false;
                item.LastError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
            }

            if (accepted)
            {
                item.SentAt = DateTimeOffset.UtcNow;
                item.LastError = null;
                logger.LogInformation("Outbox notification {NotificationId} accepted by provider.", item.Id);
            }
            else
            {
                item.Attempts++;
                if (item.Attempts >= MaxAttempts)
                {
                    item.FailedAt = DateTimeOffset.UtcNow;
                    item.LastError ??= "Provider did not accept the notification after maximum attempts.";
                    logger.LogError("Outbox notification {NotificationId} exhausted retries.", item.Id);
                }
                else
                {
                    var delayMinutes = Math.Min(60, Math.Pow(2, item.Attempts));
                    item.NextAttemptAt = DateTimeOffset.UtcNow.AddMinutes(delayMinutes);
                    item.LastError ??= "Provider did not accept the notification.";
                    logger.LogWarning("Outbox notification {NotificationId} will retry after {DelayMinutes} minutes.", item.Id, delayMinutes);
                }
            }
        }

        if (pending.Count > 0) await db.SaveChangesAsync(ct);
    }
}
