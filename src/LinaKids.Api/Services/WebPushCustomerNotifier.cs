using System.Text.Json;
using LinaKids.Api.Data;
using LinaKids.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using WebPush;

namespace LinaKids.Api.Services;

public interface ICustomerPushNotifier
{
    Task<bool> NotifyStatusAsync(Order order, CancellationToken cancellationToken);
}

public sealed class WebPushCustomerNotifier(
    AppDbContext db,
    IConfiguration configuration,
    ILogger<WebPushCustomerNotifier> logger,
    IDataProtectionProvider protectionProvider) : ICustomerPushNotifier
{
    public async Task<bool> NotifyStatusAsync(Order order, CancellationToken cancellationToken)
    {
        var publicKey = configuration["WebPush:PublicKey"];
        var privateKey = configuration["WebPush:PrivateKey"];
        var subject = configuration["WebPush:Subject"] ?? "mailto:admin@linakids.example";
        if (string.IsNullOrWhiteSpace(publicKey) || string.IsNullOrWhiteSpace(privateKey))
        {
            logger.LogWarning("Web Push VAPID keys are not configured; customer push cannot be sent.");
            return false;
        }

        var subscriptions = await db.WebPushSubscriptions
            .Where(x => x.OrderId == order.Id)
            .ToListAsync(cancellationToken);
        if (subscriptions.Count == 0) return true;

        var client = new WebPushClient();
        var vapid = new VapidDetails(subject, publicKey, privateKey);
        var status = order.Status switch
        {
            OrderStatus.PaymentApproved => "پرداخت تأیید شد",
            OrderStatus.PaymentRejected => "پرداخت تأیید نشد",
            OrderStatus.Processing => "در حال آماده‌سازی",
            OrderStatus.Shipped => "سفارش ارسال شد",
            OrderStatus.Completed => "سفارش تکمیل شد",
            _ => "وضعیت سفارش به‌روزرسانی شد"
        };
        var protector = protectionProvider.CreateProtector("LinaKids.TrackingToken.v1");
        var payload = JsonSerializer.Serialize(new
        {
            title = $"لیناکیدز · {order.OrderNumber}",
            body = string.IsNullOrWhiteSpace(order.SellerMessage) ? status : $"{status} — {order.SellerMessage[..Math.Min(order.SellerMessage.Length, 180)]}",
            url = $"/track/{Uri.EscapeDataString(protector.Unprotect(subscriptions[0].ProtectedTrackingToken))}"
        });

        var allAccepted = true;
        foreach (var subscription in subscriptions)
        {
            try
            {
                await client.SendNotificationAsync(
                    new WebPush.PushSubscription(subscription.Endpoint, subscription.P256dh, subscription.Auth),
                    payload, vapid);
                subscription.LastUsedAt = DateTimeOffset.UtcNow;
            }
            catch (WebPushException ex) when ((int)ex.StatusCode is 404 or 410)
            {
                db.WebPushSubscriptions.Remove(subscription);
                logger.LogInformation("Removed expired Web Push subscription {SubscriptionId}.", subscription.Id);
            }
            catch (Exception ex) when (ex is WebPushException or HttpRequestException or TaskCanceledException)
            {
                allAccepted = false;
                logger.LogWarning(ex, "Web Push notification failed for order {OrderNumber}.", order.OrderNumber);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return allAccepted;
    }
}
