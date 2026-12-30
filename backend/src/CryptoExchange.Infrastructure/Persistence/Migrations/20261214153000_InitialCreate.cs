using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using CryptoExchange.Infrastructure.Persistence;

#nullable disable

namespace CryptoExchange.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ExchangeDbContext))]
[Migration("20261214153000_InitialCreate")]
public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "user_accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                password_hash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                nickname = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                is_system_account = table.Column<bool>(type: "boolean", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_accounts", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "trading_pairs",
            columns: table => new
            {
                symbol = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                base_asset = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                quote_asset = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                initial_price = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                price_precision = table.Column<int>(type: "integer", nullable: false),
                quantity_precision = table.Column<int>(type: "integer", nullable: false),
                min_order_quantity = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_trading_pairs", x => x.symbol);
            });

        migrationBuilder.CreateTable(
            name: "wallet_balances",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                asset = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                available = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                locked = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                version = table.Column<long>(type: "bigint", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_wallet_balances", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "wallet_ledgers",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                asset = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                transaction_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                amount = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                available_after = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                locked_after = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                reference_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_wallet_ledgers", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "orders",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                client_order_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                symbol = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                side = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                price = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                quantity = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                filled_quantity = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                cumulative_quote_quantity = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                remaining_locked_amount = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                version = table.Column<long>(type: "bigint", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_orders", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "trades",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                symbol = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                buy_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                sell_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                buyer_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                seller_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                price = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                quantity = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                buyer_fee = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                seller_fee = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                fee_rate = table.Column<decimal>(type: "numeric(10,6)", precision: 10, scale: 6, nullable: false),
                taker_side = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                executed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_trades", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "klines",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                symbol = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                interval = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                open_time_unix = table.Column<long>(type: "bigint", nullable: false),
                open = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                high = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                low = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                close = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                volume = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_klines", x => x.id);
            });

        migrationBuilder.CreateIndex(name: "IX_user_accounts_email", table: "user_accounts", column: "email", unique: true);
        migrationBuilder.CreateIndex(name: "IX_wallet_balances_account_id_asset", table: "wallet_balances", columns: new[] { "account_id", "asset" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_wallet_ledgers_account_id_created_at", table: "wallet_ledgers", columns: new[] { "account_id", "created_at" });
        migrationBuilder.CreateIndex(name: "IX_orders_account_id_client_order_id", table: "orders", columns: new[] { "account_id", "client_order_id" }, unique: true, filter: "client_order_id IS NOT NULL");
        migrationBuilder.CreateIndex(name: "IX_orders_account_id_status_created_at", table: "orders", columns: new[] { "account_id", "status", "created_at" });
        migrationBuilder.CreateIndex(name: "IX_orders_symbol_status", table: "orders", columns: new[] { "symbol", "status" });
        migrationBuilder.CreateIndex(name: "IX_trades_symbol_executed_at", table: "trades", columns: new[] { "symbol", "executed_at" });
        migrationBuilder.CreateIndex(name: "IX_trades_buyer_account_id", table: "trades", column: "buyer_account_id");
        migrationBuilder.CreateIndex(name: "IX_trades_seller_account_id", table: "trades", column: "seller_account_id");
        migrationBuilder.CreateIndex(name: "IX_klines_symbol_interval_open_time_unix", table: "klines", columns: new[] { "symbol", "interval", "open_time_unix" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "klines");
        migrationBuilder.DropTable(name: "trades");
        migrationBuilder.DropTable(name: "orders");
        migrationBuilder.DropTable(name: "wallet_ledgers");
        migrationBuilder.DropTable(name: "wallet_balances");
        migrationBuilder.DropTable(name: "trading_pairs");
        migrationBuilder.DropTable(name: "user_accounts");
    }
}
