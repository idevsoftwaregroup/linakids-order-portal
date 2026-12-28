using LinaKids.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LinaKids.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<NotificationOutbox> NotificationOutbox => Set<NotificationOutbox>();
    public DbSet<WebPushSubscription> WebPushSubscriptions => Set<WebPushSubscription>();
    public DbSet<WhatsAppDeliveryStatus> WhatsAppDeliveryStatuses => Set<WhatsAppDeliveryStatus>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();
        order.HasKey(x => x.Id);
        order.HasIndex(x => x.OrderNumber).IsUnique();
        order.HasIndex(x => x.TrackingTokenHash).IsUnique();
        order.HasIndex(x => x.CreatedAt);
        order.Property(x => x.OrderNumber).HasMaxLength(32).IsRequired();
        order.Property(x => x.TrackingTokenHash).HasMaxLength(64).IsRequired();
        order.Property(x => x.CustomerFirstName).HasMaxLength(80).IsRequired();
        order.Property(x => x.CustomerLastName).HasMaxLength(100).IsRequired();
        order.Property(x => x.Phone).HasMaxLength(24).IsRequired();
        order.Property(x => x.Address).HasMaxLength(1000).IsRequired();
        order.Property(x => x.PostalCode).HasMaxLength(20).IsRequired();
        order.Property(x => x.SellerMessage).HasMaxLength(2000);
        order.Property(x => x.ProductImagePath).HasMaxLength(500).IsRequired();
        order.Property(x => x.PaymentReceiptPath).HasMaxLength(500).IsRequired();

        var notification = modelBuilder.Entity<NotificationOutbox>();
        notification.HasKey(x => x.Id);
        notification.Property(x => x.NotificationType).HasMaxLength(40).IsRequired();
        notification.Property(x => x.LastError).HasMaxLength(1000);
        notification.HasIndex(x => new { x.SentAt, x.FailedAt, x.NextAttemptAt });
        notification.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);

        var push = modelBuilder.Entity<WebPushSubscription>();
        push.HasKey(x => x.Id);
        push.Property(x => x.Endpoint).HasMaxLength(2048).IsRequired();
        push.Property(x => x.P256dh).HasMaxLength(256).IsRequired();
        push.Property(x => x.Auth).HasMaxLength(128).IsRequired();
        push.HasIndex(x => x.Endpoint).IsUnique();
        push.HasIndex(x => x.OrderId);
        push.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);

        var delivery = modelBuilder.Entity<WhatsAppDeliveryStatus>();
        delivery.HasKey(x => x.Id);
        delivery.Property(x => x.ProviderMessageId).HasMaxLength(256).IsRequired();
        delivery.Property(x => x.Status).HasMaxLength(32).IsRequired();
        delivery.Property(x => x.RecipientLastFour).HasMaxLength(4);
        delivery.Property(x => x.ErrorCode).HasMaxLength(64);
        delivery.Property(x => x.ErrorTitle).HasMaxLength(500);
        delivery.HasIndex(x => new { x.ProviderMessageId, x.Status }).IsUnique();
        delivery.HasIndex(x => x.ReceivedAt);
    }
}
