using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using CryptoExchange.Infrastructure.Persistence;

#nullable disable

namespace CryptoExchange.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ExchangeDbContext))]
[Migration("20261215072000_AddPriceAlerts")]
public partial class AddPriceAlerts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "price_alerts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                symbol = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                condition = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                target_price = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                is_triggered = table.Column<bool>(type: "boolean", nullable: false),
                triggered_price = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                triggered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_price_alerts", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_price_alerts_symbol_is_triggered",
            table: "price_alerts",
            columns: new[] { "symbol", "is_triggered" });

        migrationBuilder.CreateIndex(
            name: "IX_price_alerts_account_id_created_at",
            table: "price_alerts",
            columns: new[] { "account_id", "created_at" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "price_alerts");
    }
}
