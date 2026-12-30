# REST API 規格（Single Source of Truth）

Base URL：`/api/v1`

## 1. 統一回應格式（`ApiResponse<T>`）

```json
{
  "success": true,
  "data": {},
  "error": null
}
```

失敗回應：
```json
{
  "success": false,
  "data": null,
  "error": {
    "code": "INSUFFICIENT_BALANCE",
    "message": "可用餘額不足"
  }
}
```

### 標準錯誤碼（前後端與 i18n 對齊）
| Error Code | HTTP Status | 說明 |
| :--- | :---: | :--- |
| `VALIDATION_ERROR` | 400 | 欄位格式或數值驗證失敗 |
| `INVALID_CREDENTIALS` | 401 | 帳號或密碼錯誤 |
| `UNAUTHORIZED` | 401 | 未登入或 JWT 已失效 |
| `ACCOUNT_EMAIL_EXISTS` | 409 | Email 已被註冊 |
| `SYMBOL_NOT_FOUND` | 404 | 交易對不存在 |
| `ORDER_NOT_FOUND` | 404 | 委託單不存在 |
| `ORDER_CANNOT_CANCEL` | 400 | 委託單狀態不可撤單 |
| `INSUFFICIENT_BALANCE` | 400 | 可用餘額不足 |
| `MIN_ORDER_QUANTITY` | 400 | 低於最小下單數量 |
| `NO_LIQUIDITY` | 400 | 市價單無可用對手盤流動性 |
| `CONCURRENCY_CONFLICT` | 409 | 併發衝突（樂觀鎖版本過期），請重試 |
| `RATE_LIMIT_EXCEEDED` | 429 | 請求過於頻繁（觸發 API 限流） |
| `INTERNAL_ERROR` | 500 | 系統內部錯誤 |

---

## 2. Account / Login / Register 端點

採用 **In-Memory AccessToken + HttpOnly Refresh Cookie (`vx_rt`)** 認證架構：
- `AccessToken` 僅存於前端記憶體並透過 `Authorization: Bearer <token>` 傳遞，不寫入 `localStorage` / `sessionStorage`。
- Refresh Token 採 32-byte 隨機 Base64Url 憑證，以 `HttpOnly`、`SameSite=Lax`、`Path=/api/v1/account`（HTTPS 環境啟用 `Secure`）寫入 `vx_rt` Cookie，有效期 7 天；資料庫僅儲存 SHA-256 雜湊（`refresh_tokens`）且絕不在 JSON 回應中暴露明文。

| Method | Path | Auth | Request / Response |
| :--- | :--- | :---: | :--- |
| `POST` | `/account/register` | No | Req: `{ email, password, nickname }` → 寫入 `vx_rt` Cookie，Res: `{ accessToken, expiresAt, account: { id, email, nickname, createdAt } }` |
| `POST` | `/account/login` | No | Req: `{ email, password }` → 寫入 `vx_rt` Cookie，Res: `{ accessToken, expiresAt, account }` |
| `GET` | `/account/session-status` | No | 檢查是否具備 `vx_rt` Refresh Cookie → Res: `{ hasSession: boolean }` |
| `POST` | `/account/refresh` | Cookie (`vx_rt`) | 驗證並輪換 `vx_rt` Cookie（舊 Token 立即撤銷，重放或逾期回 401 `UNAUTHORIZED` 並清除 Cookie）→ Res: `{ accessToken, expiresAt, account }` |
| `POST` | `/account/logout` | Optional Cookie | 若帶 `vx_rt` 則撤銷資料庫紀錄並清除 Cookie → Res: `true` |
| `GET` | `/account/me` | JWT | Res: `{ id, email, nickname, createdAt }` |

> 註冊成功時系統自動發放初始交易額度：`100,000 USDT`、`0.5 BTC`、`5 ETH`、`50 SOL`、`20 BNB`、`10,000 DOGE`。

---

## 3. Market 端點

| Method | Path | Auth | Response Data |
| :--- | :--- | :---: | :--- |
| `GET` | `/markets/tickers` | No | `TickerDto[]`（含 `symbol`, `baseAsset`, `quoteAsset`, `lastPrice`, `priceChange24h`, `priceChangePercent24h`, `high24h`, `low24h`, `volume24h`, `quoteVolume24h`, `pricePrecision`, `quantityPrecision`） |
| `GET` | `/markets/{symbol}/orderbook?depth=15` | No | `{ symbol, asks: OrderBookLevelDto[], bids: OrderBookLevelDto[], lastPrice, updatedAt }` |
| `GET` | `/markets/{symbol}/trades?limit=40` | No | `MarketTradeDto[]`（`id`, `symbol`, `price`, `quantity`, `side`, `executedAt`） |
| `GET` | `/markets/{symbol}/klines?interval=1m&limit=200` | No | `KlineDto[]`（`time`, `open`, `high`, `low`, `close`, `volume`） |

支援 K 線週期：`1m`、`5m`、`15m`、`1h`、`4h`、`1d`。

---

## 4. Order / Trade 端點

| Method | Path | Auth | Request / Response |
| :--- | :--- | :---: | :--- |
| `POST` | `/orders` | JWT | Req: `{ symbol, side: "Buy"\|"Sell", type: "Limit"\|"Market"\|"StopLimit", price?: number, stopPrice?: number, quantity: number, clientOrderId?: string }` → Res: `OrderDto` |
| `DELETE` | `/orders/{orderId}` | JWT | Res: `OrderDto`（已撤單狀態） |
| `DELETE` | `/orders/open?symbol=` | JWT | Res: `OrderDto[]`（一鍵撤銷全部未成交掛單並退回凍結資金） |
| `GET` | `/orders/open?symbol=` | JWT | `OrderDto[]` |
| `GET` | `/orders/history?symbol=&limit=50` | JWT | `OrderDto[]` |
| `GET` | `/orders/trades?symbol=&limit=50` | JWT | `UserTradeDto[]` |

`OrderDto` 欄位：
`{ id, clientOrderId, symbol, side, type, price, stopPrice, triggerDirection: "None"|"Above"|"Below", quantity, filledQuantity, remainingQuantity, averagePrice, status: "Open"|"PartiallyFilled"|"Filled"|"Cancelled"|"PendingTrigger", createdAt, updatedAt }`

---

## 5. Wallet 端點

| Method | Path | Auth | Request / Response |
| :--- | :--- | :---: | :--- |
| `GET` | `/wallets/balances` | JWT | `WalletBalanceDto[]`（`asset`, `available`, `locked`, `total`, `estimatedUsdtValue`） |
| `GET` | `/wallets/ledgers?asset=&limit=50` | JWT | `WalletLedgerDto[]`（`id`, `asset`, `transactionType`, `amount`, `availableAfter`, `lockedAfter`, `referenceId`, `createdAt`） |
| `POST` | `/wallets/deposit` | JWT | Req: `{ asset: "USDT"\|"BTC"\|"ETH"\|"SOL"\|"BNB"\|"DOGE", amount?: number }` → Res: `WalletBalanceDto` |

> **手續費規則**：每筆成交採 0.1% Maker/Taker 手續費（買方扣除 BaseAsset、賣方扣除 QuoteAsset），記錄於 `UserTradeDto.fee` 與 `WalletLedger` (`TradeFee`)。

---

## 6. Portfolio Analytics & Grid Bot 端點

| Method | Path | Auth | Request / Response |
| :--- | :--- | :---: | :--- |
| `GET` | `/analytics/portfolio` | JWT | `PortfolioAnalyticsDto`（總淨值、未實現/已實現盈虧、勝率、累計手續費、各幣種持倉成本與權益曲線） |
| `GET` | `/grid-bots` | JWT | `GridBotDto[]` |
| `POST` | `/grid-bots` | JWT | Req: `{ symbol, lowerPrice, upperPrice, gridCount, investmentUsdt }` → Res: `GridBotDto` |
| `POST` | `/grid-bots/{botId}/stop` | JWT | Res: `GridBotDto`（停止並全額解凍投入 USDT） |

---

## 7. Price Alerts & System Health 端點

| Method | Path | Auth | Request / Response |
| :--- | :--- | :---: | :--- |
| `GET` | `/alerts` | JWT | `PriceAlertDto[]`（`id`, `symbol`, `condition: "Above"\|"Below"`, `targetPrice`, `note`, `isTriggered`, `triggeredPrice`, `createdAt`, `triggeredAt`） |
| `POST` | `/alerts` | JWT | Req: `{ symbol, condition: "Above"\|"Below", targetPrice, note? }` → Res: `PriceAlertDto`（每人上限 20 組啟用警報） |
| `DELETE` | `/alerts/{alertId}` | JWT | Res: `{ deleted: true }` |
| `GET` | `/health` | No | Res: `{ status: "Healthy", database: "Connected", timestamp }`（真實驗證 PostgreSQL 連線，失敗回 503） |
