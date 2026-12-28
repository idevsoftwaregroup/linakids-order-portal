using LinaKids.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace LinaKids.Api.Migrations;

[DbContext(typeof(AppDbContext))]
public sealed class AppDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder.HasAnnotation("ProductVersion", "10.0.16")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);


        modelBuilder.Entity("LinaKids.Api.Models.NotificationOutbox", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            b.Property<int>("Attempts").HasColumnType("integer");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone");
            b.Property<DateTimeOffset?>("FailedAt").HasColumnType("timestamp with time zone");
            b.Property<string>("LastError").HasMaxLength(1000).HasColumnType("character varying(1000)");
            b.Property<DateTimeOffset>("NextAttemptAt").HasColumnType("timestamp with time zone");
            b.Property<Guid>("OrderId").HasColumnType("uuid");
            b.Property<string>("NotificationType").IsRequired().HasMaxLength(40).HasColumnType("character varying(40)");
            b.Property<DateTimeOffset?>("SentAt").HasColumnType("timestamp with time zone");
            b.HasKey("Id");
            b.HasIndex("OrderId");
            b.HasIndex("SentAt", "FailedAt", "NextAttemptAt");
            b.ToTable("NotificationOutbox");
            b.HasOne("LinaKids.Api.Models.Order", "Order").WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Order");
        });

        modelBuilder.Entity("LinaKids.Api.Models.WebPushSubscription", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            b.Property<string>("Auth").IsRequired().HasMaxLength(128).HasColumnType("character varying(128)");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone");
            b.Property<string>("Endpoint").IsRequired().HasMaxLength(2048).HasColumnType("character varying(2048)");
            b.Property<DateTimeOffset?>("LastUsedAt").HasColumnType("timestamp with time zone");
            b.Property<string>("P256dh").IsRequired().HasMaxLength(256).HasColumnType("character varying(256)");
            b.Property<string>("ProtectedTrackingToken").IsRequired().HasColumnType("text");
            b.Property<Guid>("OrderId").HasColumnType("uuid");
            b.HasKey("Id");
            b.HasIndex("Endpoint").IsUnique();
            b.HasIndex("OrderId");
            b.ToTable("WebPushSubscriptions");
            b.HasOne("LinaKids.Api.Models.Order", "Order").WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            b.Navigation("Order");
        });

        modelBuilder.Entity("LinaKids.Api.Models.WhatsAppDeliveryStatus", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            b.Property<string>("ProviderMessageId").IsRequired().HasMaxLength(256).HasColumnType("character varying(256)");
            b.Property<string>("Status").IsRequired().HasMaxLength(32).HasColumnType("character varying(32)");
            b.Property<string>("RecipientLastFour").HasMaxLength(4).HasColumnType("character varying(4)");
            b.Property<DateTimeOffset?>("ProviderTimestamp").HasColumnType("timestamp with time zone");
            b.Property<string>("ErrorCode").HasMaxLength(64).HasColumnType("character varying(64)");
            b.Property<string>("ErrorTitle").HasMaxLength(500).HasColumnType("character varying(500)");
            b.Property<DateTimeOffset>("ReceivedAt").HasColumnType("timestamp with time zone");
            b.HasKey("Id");
            b.HasIndex("ProviderMessageId", "Status").IsUnique();
            b.HasIndex("ReceivedAt");
            b.ToTable("WhatsAppDeliveryStatuses");
        });

        modelBuilder.Entity("LinaKids.Api.Models.Order", b =>
        {
            b.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            b.Property<long>("ClaimedAmountRial").HasColumnType("bigint");
            b.Property<string>("Address").IsRequired().HasMaxLength(1000).HasColumnType("character varying(1000)");
            b.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone");
            b.Property<string>("CustomerFirstName").IsRequired().HasMaxLength(80).HasColumnType("character varying(80)");
            b.Property<string>("CustomerLastName").IsRequired().HasMaxLength(100).HasColumnType("character varying(100)");
            b.Property<string>("OrderNumber").IsRequired().HasMaxLength(32).HasColumnType("character varying(32)");
            b.Property<string>("PaymentReceiptPath").IsRequired().HasMaxLength(500).HasColumnType("character varying(500)");
            b.Property<string>("Phone").IsRequired().HasMaxLength(24).HasColumnType("character varying(24)");
            b.Property<string>("PostalCode").IsRequired().HasMaxLength(20).HasColumnType("character varying(20)");
            b.Property<DateTimeOffset?>("ReviewedAt").HasColumnType("timestamp with time zone");
            b.Property<string>("SellerMessage").HasMaxLength(2000).HasColumnType("character varying(2000)");
            b.Property<string>("ProductImagePath").IsRequired().HasMaxLength(500).HasColumnType("character varying(500)");
            b.Property<string>("TrackingTokenHash").IsRequired().HasMaxLength(64).HasColumnType("character varying(64)");
            b.Property<int>("Status").HasColumnType("integer");
            b.Property<DateTimeOffset>("UpdatedAt").HasColumnType("timestamp with time zone");
            b.HasKey("Id");
            b.HasIndex("CreatedAt");
            b.HasIndex("OrderNumber").IsUnique();
            b.HasIndex("TrackingTokenHash").IsUnique();
            b.ToTable("Orders");
        });
#pragma warning restore 612, 618
    }
}
