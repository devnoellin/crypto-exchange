# Crypto Exchange（加密貨幣現貨交易所）— 產品規格書（SPEC）

## 1. 產品定位與目標
**Crypto Exchange（`crypto-exchange`）** 是一套全端加密貨幣現貨交易所，採用 **Vue 3 + TypeScript + Pinia** 與 **.NET 10 Clean Vertical DDD + PostgreSQL 16 + SignalR**，提供低延遲即時行情、雙鎖撮合引擎、資產帳本與多維度交易工具。

## 2. 視覺風格與語系
- **視覺配色**：深午夜黑藍底層（`#04070E` / `#0A162E`）搭配低飽和皇家藍（`#255EB8 → #3B74CC`）、霧綠（`#47A378`）、磚紅（`#CF6260`）與香檳金（`#CFA242`），詳見 [視覺樣式規範](./contracts/design-tokens.md)。
- **支援語系**：繁體中文（`zh-TW`）與英文（`en-US`）完整雙語對齊。
- **數字排版**：價格、數量、漲跌幅與深度統一套用 `font-mono tabular-nums`。

## 3. 功能能力清冊（Capability Map）

> 前端採能力導向模組結構：單一獨立能力置於 `src/modules/<capability>/`，同領域包含多項獨立能力時採兩層樹 `src/modules/<domain>/<capability>/`，並維持單一主視圖對應專屬 Store 與 Action。跨模組共用控制項依類型集中於 `src/components/<controlType>/`（直接匯入目標 `.vue` / `.ts` 且不依賴業務模組與路由），`src/core/` 僅保留與業務無關的基礎設施，測試集中於 `frontend/tests/`。

| 領域（Domain） | 獨立能力（Capability） | 前端模組路徑 | 專屬 Store / Action | 後端 Feature / Controller | API 路徑 |
| --- | --- | --- | --- | --- | --- |
| 帳戶認證 | 會員登入 | `src/modules/login/` | `useLoginStore` / `useLoginAction` | `Features/Accounts` / `AccountController` | `POST /api/v1/account/login` |
| 帳戶認證 | 會員註冊 | `src/modules/register/` | `useRegisterStore` / `useRegisterAction` | `Features/Accounts` / `AccountController` | `POST /api/v1/account/register` |
| 帳戶認證 | 個人總覽與 Session 續約 | `src/modules/account/` | `useAccountStore` / `useAccountAction` | `Features/Accounts` / `AccountController` | `GET /api/v1/account/me`, `GET /api/v1/account/session-status`, `POST /api/v1/account/refresh`, `POST /api/v1/account/logout` |
| 即時行情 | 交易對行情橫幅、側邊選單與逐筆成交 | `src/modules/market/ticker/` | `useMarketStore` / `useMarketAction` | `Features/Markets` / `MarketsController` + `MarketHub` | `GET /api/v1/markets/tickers`, `GET /api/v1/markets/{symbol}/trades` |
| 即時行情 | 行情總覽列表與自選篩選 | `src/modules/market/overview/` | `useMarketOverviewStore` / `useMarketOverviewAction` | `Features/Markets` / `MarketsController` | `GET /api/v1/markets/tickers` |
| 盤口深度 | 即時買賣盤口與價位聚合 | `src/modules/orderBook/ladder/` | `useOrderBookStore` / `useOrderBookAction` | `Features/Markets` / `MarketsController` + `MarketHub` | `GET /api/v1/markets/{symbol}/orderbook` |
| 盤口深度 | 累計深度曲線圖與準星互動 | `src/modules/orderBook/depthChart/` | `useDepthChartStore` / `useDepthChartAction` | `Features/Markets` / `MarketsController` | `GET /api/v1/markets/{symbol}/orderbook` |
| K 線圖表 | 多週期 K 線與技術指標（MA/EMA/BOLL） | `src/modules/klineChart/` | `useKlineChartStore` / `useKlineChartAction` | `Features/Markets` / `MarketsController` + `MarketHub` | `GET /api/v1/markets/{symbol}/klines` |
| 現貨交易 | 交易工作台、路由同步與快捷鍵 | `src/modules/trade/workspace/` | `useTradeWorkspaceStore` / `useTradeWorkspaceAction` | 聚合工作台（協調 `Markets` / `Orders` / `Wallets`） | `/trade/:symbol?` |
| 現貨交易 | 買賣雙邊下單委託與試算驗證 | `src/modules/trade/placement/` | `useTradeStore` / `useTradeAction` | `Features/Orders` / `OrdersController` | `POST /api/v1/orders` |
| 現貨交易 | 大額委託二次確認彈窗 | `src/modules/trade/confirm/` | `useLargeOrderConfirmStore` / `useLargeOrderConfirmAction` | `Features/Orders` / `OrdersController` | `POST /api/v1/orders`（大額下單確認流程） |
| 委託管理 | 當前委託、歷史委託、成交紀錄與撤單 | `src/modules/order/` | `useOrderStore` / `useOrderAction` | `Features/Orders` / `OrdersController` | `GET /api/v1/orders/open`, `GET /api/v1/orders/history`, `GET /api/v1/orders/trades`, `DELETE /api/v1/orders/{orderId}`, `DELETE /api/v1/orders/open` |
| 資產錢包 | 多幣種餘額總覽與流水帳本 | `src/modules/wallet/overview/` | `useWalletStore` / `useWalletAction` | `Features/Wallets` / `WalletsController` | `GET /api/v1/wallets/balances`, `GET /api/v1/wallets/ledgers` |
| 資產錢包 | 快捷儲值入金彈窗 | `src/modules/wallet/deposit/` | `useDepositStore` / `useDepositAction` | `Features/Wallets` / `WalletsController` | `POST /api/v1/wallets/deposit` |
| 資產分析 | 投資組合績效、盈虧與權益曲線 | `src/modules/analytics/` | `useAnalyticsStore` / `useAnalyticsAction` | `Features/Analytics` / `AnalyticsController` | `GET /api/v1/analytics/portfolio` |
| 量化策略 | 區間量化策略建立與啟停 | `src/modules/gridBot/` | `useGridBotStore` / `useGridBotAction` | `Features/GridBots` / `GridBotsController` | `GET /api/v1/grid-bots`, `POST /api/v1/grid-bots`, `POST /api/v1/grid-bots/{botId}/stop` |
| 價格提醒 | 到價提醒鈴鐺清單與推播通知 | `src/modules/alert/` | `useAlertStore` / `useAlertAction` | `Features/Alerts` / `PriceAlertsController` + `MarketHub` | `GET /api/v1/alerts`, `POST /api/v1/alerts`, `DELETE /api/v1/alerts/{alertId}` |
| 系統維運 | 服務與資料庫健康檢查 | —（維運探針） | — | `HealthController` | `GET /api/v1/health` |

## 4. 核心功能模組說明
1. **即時現貨交易工作台（`trade/*` / `market/*` / `orderBook/*` / `klineChart`）**
   - 支援 5 組主流現貨交易對（`BTC_USDT`、`ETH_USDT`、`SOL_USDT`、`BNB_USDT`、`DOGE_USDT`）。
   - 多週期 K 線（`1m` / `5m` / `15m` / `1h` / `4h` / `1d`）搭配 MA7/25/99、EMA12/26、BOLL 指標與深度圖（`orderBook/depthChart/`）切換。
   - 雙邊即時盤口（`orderBook/ladder/`，柔霧漸層深度條）與逐筆成交紀錄（`market/ticker/`），透過 SignalR WebSocket 低延遲推送。
   - 交易工作台採三能力分離：`trade/workspace/` 負責路由同步、快捷鍵與行動抽屜，`trade/placement/` 負責下單委託與計算，`trade/confirm/` 負責大額委託二次確認彈窗。
2. **併發安全撮合與委託管理（`order/`）**
   - 支援限價單（Limit）、市價單（Market）與止盈止損條件單（Stop-Limit）。
   - 併發防污染採用「`ClientOrderId` 冪等鍵 + Symbol 級撮合鎖 + 固定排序悲觀鎖 `FOR UPDATE` + 聚合根 `Version` 樂觀鎖重試 + Commit 後廣播」。
3. **多幣種錢包與流水帳本（`wallet/overview/` / `wallet/deposit/` / `analytics/`）**
   - `wallet/overview/` 呈現可用餘額、凍結餘額與完整帳本明細（儲值入金、凍結、解凍、成交結算、手續費）。
   - `wallet/deposit/` 獨立管理儲值入金彈窗狀態與預設額度提交，成功後同步刷新錢包餘額。
4. **策略與輔助工具（`gridBot/` / `alert/`）**
   - 支援區間量化策略與價格到價提醒。
5. **帳號安全與身分驗證（`login/` / `register/` / `account/`）**
   - In-Memory AccessToken + HttpOnly Refresh Cookie (`vx_rt`)、密碼雜湊、.NET 10 原生 API 限流（`account` / `order` 策略）與 Production 環境啟動密鑰驗證。

## 5. 介面規格與驗證
- REST API 規格：[api-contract.md](./contracts/api-contract.md)
- SignalR 即時事件規格：[realtime-events.md](./contracts/realtime-events.md)
- 視覺樣式規範：[design-tokens.md](./contracts/design-tokens.md)
- 技術決策紀錄：[DECISIONS.md](./DECISIONS.md)
- 全量驗證指令：`npm run verify`（i18n 同步、架構與公開版控安全靜態掃描、檔案行數上限、ESLint 分層規則、TypeScript、Vitest、零 Mock 正式打包、.NET 10 建置與 xUnit 反射架構測試）。
