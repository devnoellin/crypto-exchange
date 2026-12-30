# SignalR 即時事件規格（Single Source of Truth）

Hub 端點：`/hubs/market`（支援選填 JWT Query Token `access_token` 驗證，登入使用者自動加入個人群組 `account:{accountId}`）。

> **重要**：前端 Dev Mock 引擎 (`src/mocks/`) 必須發出與本規格 **100% 相同名稱與 Payload 結構** 的事件，確保 `VITE_USE_MOCK=true` 與真實後端無縫切換。

---

## 1. Client → Server 方法

| Method | Parameters | 說明 |
| :--- | :--- | :--- |
| `SubscribeSymbol` | `(symbol: string)` | 加入交易對群組 `symbol:{symbol}` 接收盤口、成交與 K 線推播 |
| `UnsubscribeSymbol` | `(symbol: string)` | 離開交易對群組 |

---

## 2. Server → Client 廣播事件

### 全站行情事件（All Clients）
- **`TickerUpdated`**
  - Payload：`TickerDto`（更新所有幣對清單與頂部 24h 行情列）

### 交易對專屬事件（Group: `symbol:{symbol}`）
- **`OrderBookUpdated`**
  - Payload：`{ symbol, asks: OrderBookLevelDto[], bids: OrderBookLevelDto[], lastPrice, updatedAt }`
- **`TradeExecuted`**
  - Payload：`MarketTradeDto`（`id`, `symbol`, `price`, `quantity`, `side`, `executedAt`）
- **`KlineUpdated`**
  - Payload：`{ symbol, interval, kline: KlineDto }`

### 個人專屬事件（Group: `account:{accountId}`，需於 DB Transaction Commit 後廣播）
- **`UserOrderUpdated`**
  - Payload：`OrderDto`（委託建立、待觸發啟動、部分成交、完全成交、撤單即時同步）
- **`BalanceUpdated`**
  - Payload：`WalletBalanceDto[]`（受影響幣別之最新 `available` / `locked` 餘額）
- **`PriceAlertTriggered`**
  - Payload：`PriceAlertDto`（目標價突破或跌破時推播至右上角鈴鐺通知中心）
