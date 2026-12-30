# 架構決策紀錄（ADR）

## ADR-001：前端採業務能力導向模組結構
- **決策**：前端依業務能力劃分為兩層能力樹（`market/ticker`、`market/overview`、`orderBook/ladder`、`orderBook/depthChart`、`trade/workspace`、`trade/placement`、`trade/confirm`、`wallet/overview`、`wallet/deposit`）與高內聚單一能力目錄（`login`、`register`、`account`、`klineChart`、`order`、`analytics`、`gridBot`、`alert`），並透過 `scripts/verify-guardrails.mjs` 自動檢查目錄邊界與單一 Store 原則。
- **原因**：維持單一能力對應專屬 Store 的清晰責任邊界，由 `account` 統一管理登入後工作階段，避免跨能力耦合與冗餘命名。

## ADR-002：前端 `store / action / view` 單向分層與 ESLint 邊界檢查
- **決策**：`store` 僅負責狀態、`action` 負責 API/SignalR/Toast/跨模組協作、`view` 僅負責宣告式渲染。透過 ESLint `no-restricted-imports` 防止跨層越界引用。

## ADR-003：阻絕開發期 `VITE_USE_MOCK` 流入正式打包
- **決策**：`vite.config.ts` 於 `command === 'build'` 偵測 `VITE_USE_MOCK=true` 直接中斷建置，並搭配 `import.meta.env.DEV && __APP_ENABLE_MOCK__` 動態載入，確保 Rollup Tree-Shake 完整剔除 `src/mocks/`。

## ADR-004：後端交易併發採用「悲觀鎖 + 樂觀鎖 + 固定排序防死鎖 + 冪等鍵」
- **決策**：
  1. 資料庫 Transaction 內對受影響的 `wallet_balances` 依 `(AccountId, Asset)` 升冪排序執行 `SELECT ... FOR UPDATE`。
  2. `WalletBalance` 與 `Order` 配置 EF Core 樂觀鎖 `Version` Concurrency Token。
  3. 每個交易對使用獨立 `SemaphoreSlim(1, 1)` 序列化撮合。
  4. 先 DB Commit 再廣播 SignalR；下單支援 `ClientOrderId` 唯一索引防止連點重複下單。

## ADR-005：可插拔客製 Cell 的 `UiTable` 共用系統
- **決策**：將所有表格收斂至 `src/components/table/UiTable.vue`，內建 8 個交易所專用客製 Cell 元件，支援宣告式 `cellComponent` 與 Scoped Slots，杜絕各頁面重複刻表。

## ADR-006：後端採垂直功能模組（`Features/*`）+ CQRS 拆解 + 一檔一類別
- **決策**：
  1. `Domain` 明確劃分 5 個 Bounded Context：`Accounts`、`Markets`、`Orders`（含 `Matching`）、`Wallets`、`Automation`。
  2. `Application` 改以業務模組垂直組織於 `Features/{Accounts,Markets,Orders,Wallets,Analytics,GridBots,Alerts}/`，每個資料夾內聚 `I*Repository`、`*Dtos.cs`、`*Service.cs`；下單拆分為 `OrderCommandService`、`OrderSettlementCoordinator`、`OrderQueryService`；跨模組 Port 獨立於 `Ports/`，並由 `Application/DependencyInjection.cs` 專屬註冊。
  3. `Infrastructure` 嚴守單檔單一職責：EF Core 設定拆為獨立 `Configurations/*Configuration.cs`，Repository 拆為 `Repositories/*Repository.cs`，測試統一置於 `backend/tests/`。
- **原因**：與前端業務能力結構對齊，能快速定位單一功能的前後端完整程式碼，避免大型單一服務與跨檔跳轉成本。

## ADR-007：正式環境介面隔離與低飽和金融色票
- **決策**：
  1. 導覽列與正式畫面不外露任何開發期標籤或 UI 展示入口，維持一致的交易終端體驗。
  2. 全面採用低飽和深邃午夜黑藍與語意色票（`brand*`、`trade.buy-*`、`trade.sell-*`、`status.warning-*`），降低長時間盯盤的視覺疲勞。
