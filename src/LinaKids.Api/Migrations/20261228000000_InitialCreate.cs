using LinaKids.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinaKids.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261228000000_InitialCreate")]
public sealed class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Orders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OrderNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                TrackingTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CustomerFirstName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                CustomerLastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Phone = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                Address = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                PostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ClaimedAmountRial = table.Column<long>(type: "bigint", nullable: false),
                ProductImagePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                PaymentReceiptPath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                SellerMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_Orders", x => x.Id));

        migrationBuilder.CreateIndex(name: "IX_Orders_CreatedAt", table: "Orders", column: "CreatedAt");
        migrationBuilder.CreateIndex(name: "IX_Orders_OrderNumber", table: "Orders", column: "OrderNumber", unique: true);
        migrationBuilder.CreateIndex(name: "IX_Orders_TrackingTokenHash", table: "Orders", column: "TrackingTokenHash", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Orders");
    }
}
