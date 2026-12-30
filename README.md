# Crypto Exchange

以 **Vue 3 + TypeScript + Pinia + Lightweight Charts + SignalR** 與 **.NET 10 Clean Vertical DDD + PostgreSQL 16 + Docker** 打造的全端加密貨幣現貨交易所。

---

## 畫面預覽

![現貨交易終端](./docs/screenshots/spot-trade.png)

---

## 核心功能

- **即時行情與盤口深度**：多交易對即時報價、買賣盤口聚合階梯與互動式市場深度圖，透過 SignalR 即時推播。
- **專業 K 線圖表**：整合 TradingView Lightweight Charts，支援多週期切換與 MA / EMA / BOLL 技術指標。
- **現貨撮合交易**：支援限價單、市價單、止盈止損單與大額下單確認；後端以固定順序 `SELECT ... FOR UPDATE` 悲觀鎖、樂觀鎖 `Version` 與 `ClientOrderId` 冪等鍵確保高併發帳務一致。
- **委託與歷史查詢**：即時委託列表、單筆撤單、一鍵全撤與成交紀錄查詢。
- **資產錢包與儲值入金**：各幣種可用／凍結餘額總覽、資產流水帳本與儲值入金流程。
- **量化工具與提醒**：自動化區間量化策略、即時價格警報通知與投資組合損益分析圖表。
- **帳號認證與多語系**：記憶體 `AccessToken` + `HttpOnly` Refresh Cookie 輪換機制，完整支援 `zh-TW` / `en-US`。

---

## 專案架構

```text
crypto-exchange/
├── backend/
│   ├── src/
│   │   ├── CryptoExchange.Domain/          # 撮合、訂單、錢包、策略與警報領域模型
│   │   ├── CryptoExchange.Application/     # 垂直功能切片（Features / Ports）
│   │   ├── CryptoExchange.Infrastructure/  # EF Core Migrations、PostgreSQL Repository 與安全元件
│   │   └── CryptoExchange.Api/             # REST API、SignalR Hub 與 Scalar 文件
│   └── tests/                              # 撮合併發、反射架構與 API 整合測試
├── frontend/
│   ├── src/
│   │   ├── api/                            # HTTP API 封裝
│   │   ├── components/                     # 共用 UI 控制項（badge/button/dialog/input/select/tab/table/toast）
│   │   ├── core/                           # 基礎設施（config/http/i18n/realtime/router/toast/types/utils）
│   │   ├── layouts/                        # 交易終端主外框
│   │   └── modules/                        # 業務能力模組
│   │       ├── market/                     # 市場總覽與即時報價（overview / ticker）
│   │       ├── klineChart/                 # K 線圖與技術指標
│   │       ├── orderBook/                  # 盤口階梯與深度圖（ladder / depthChart）
│   │       ├── trade/                      # 交易工作區、下單與確認（workspace / placement / confirm）
│   │       ├── order/                      # 委託單與歷史紀錄
│   │       ├── wallet/                     # 資產總覽與儲值入金（overview / deposit）
│   │       ├── analytics/                  # 投資組合損益分析
│   │       ├── gridBot/                    # 區間量化策略
│   │       ├── alert/                      # 即時價格提醒
│   │       └── login/ / register/ / account/ # 帳號登入、註冊與設定
│   └── tests/                              # 前端 Vitest 單元測試
└── docs/                                   # 規格書、架構決策與 API／即時事件規格
```

---

## 快速啟動

### 環境需求

- Node.js `>= 22`
- .NET SDK `10.0`（本機建置後端時使用）
- Docker & Docker Compose（使用 Docker Compose 啟動時）

### 1. Docker Compose 一鍵啟動（PostgreSQL 16 + .NET 10 API + Nginx 前端）

```bash
cp .env.example .env
docker compose up -d --build
```

- 交易前端：`http://localhost:8088`
- 後端 API 文件：`http://localhost:5080/scalar/v1`
- 健康檢查：`http://localhost:5080/api/v1/health`

啟動後可透過頁面註冊功能建立帳號。

### 2. 純前端本機預覽（免啟動資料庫，內建開發期 Mock）

```bash
npm run dev:frontend:mock
```

開啟 `http://localhost:5173`。正式打包會自動剔除所有開發期 Mock 程式碼。

---

## 測試與驗證

```bash
npm run verify             # 全專案整合檢查（i18n、靜態檢查、Lint、型別、前後端測試與正式建置）
npm run verify:frontend    # 前端完整驗證
npm run test:frontend:unit # 前端 Vitest 單元測試
npm run test:frontend:e2e  # Playwright 端對端測試
npm run test:backend       # 後端 xUnit 單元、架構與整合測試
```

---

## 相關文件

- [產品規格書](./docs/SPEC.md)
- [架構決策紀錄](./docs/DECISIONS.md)
- [REST API 規格](./docs/contracts/api-contract.md)
- [即時事件規格](./docs/contracts/realtime-events.md)
- [視覺樣式規範](./docs/contracts/design-tokens.md)
