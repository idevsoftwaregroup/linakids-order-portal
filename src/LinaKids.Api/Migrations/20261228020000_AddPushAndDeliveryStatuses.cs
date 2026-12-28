using LinaKids.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinaKids.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261228020000_AddPushAndDeliveryStatuses")]
public sealed class AddPushAndDeliveryStatuses : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WebPushSubscriptions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                Endpoint = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                P256dh = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Auth = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ProtectedTrackingToken = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastUsedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WebPushSubscriptions", x => x.Id);
                table.ForeignKey("FK_WebPushSubscriptions_Orders_OrderId", x => x.OrderId, "Orders", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "WhatsAppDeliveryStatuses",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ProviderMessageId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                RecipientLastFour = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                ProviderTimestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ErrorCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                ErrorTitle = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_WhatsAppDeliveryStatuses", x => x.Id));

        migrationBuilder.CreateIndex("IX_WebPushSubscriptions_Endpoint", "WebPushSubscriptions", "Endpoint", unique: true);
        migrationBuilder.CreateIndex("IX_WebPushSubscriptions_OrderId", "WebPushSubscriptions", "OrderId");
        migrationBuilder.CreateIndex("IX_WhatsAppDeliveryStatuses_ProviderMessageId_Status", "WhatsAppDeliveryStatuses", new[] { "ProviderMessageId", "Status" }, unique: true);
        migrationBuilder.CreateIndex("IX_WhatsAppDeliveryStatuses_ReceivedAt", "WhatsAppDeliveryStatuses", "ReceivedAt");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("WebPushSubscriptions");
        migrationBuilder.DropTable("WhatsAppDeliveryStatuses");
    }
}
