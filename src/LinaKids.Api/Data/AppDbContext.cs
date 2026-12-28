using LinaKids.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LinaKids.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<NotificationOutbox> NotificationOutbox => Set<NotificationOutbox>();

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
    }
}
