using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using CryptoExchange.Infrastructure.Persistence;

#nullable disable

namespace CryptoExchange.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ExchangeDbContext))]
[Migration("20261215001500_AddStopLimitAndGridBots")]
public partial class AddStopLimitAndGridBots : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "stop_price",
            table: "orders",
            type: "numeric(28,8)",
            precision: 28,
            scale: 8,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "trigger_direction",
            table: "orders",
            type: "character varying(16)",
            maxLength: 16,
            nullable: false,
            defaultValue: "None");

        migrationBuilder.CreateTable(
            name: "grid_bots",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                symbol = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                lower_price = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                upper_price = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                grid_count = table.Column<int>(type: "integer", nullable: false),
                investment_usdt = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                last_grid_index = table.Column<int>(type: "integer", nullable: false),
                completed_arbitrages = table.Column<int>(type: "integer", nullable: false),
                realized_profit_usdt = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                version = table.Column<long>(type: "bigint", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                stopped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_grid_bots", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_grid_bots_account_id_status",
            table: "grid_bots",
            columns: new[] { "account_id", "status" });

        migrationBuilder.CreateIndex(
            name: "IX_grid_bots_symbol_status",
            table: "grid_bots",
            columns: new[] { "symbol", "status" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "grid_bots");
        migrationBuilder.DropColumn(name: "stop_price", table: "orders");
        migrationBuilder.DropColumn(name: "trigger_direction", table: "orders");
    }
}
