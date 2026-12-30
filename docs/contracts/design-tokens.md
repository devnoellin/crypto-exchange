# 視覺樣式規範（Crypto Exchange 深午夜黑藍配色）

本系統採用深邃午夜黑藍背景與低飽和金融科技語意色票，禁止在元件內直接寫死未定義的 hex 色碼。

---

## 1. 語意色票對應表（Tailwind Config 對齊）

| 語意名稱 | Hex | 用途 |
| :--- | :---: | :--- |
| `surface-base` | `#04070E` | 最底層深邃墨黑背景（搭配頂部柔和皇家藍放射微光） |
| `surface-card` | `#0A162E` | 盤面主卡片（深午夜藍） |
| `surface-elevated` | `#102145` | 表頭、輸入框背景、彈窗卡片、下拉選單 |
| `surface-hover` | `#162C59` | 表格列 Hover、按鈕 Hover、選中背景 |
| `line` | `#1D3A72` | 卡片 1px 細邊框與分隔線 |
| `line-bright` | `#2E5BB3` | 輸入框 Focus 邊框、強調框線 |
| `brand` | `#255EB8` | 低飽和皇家藍（Primary 按鈕漸層起點 `#255EB8 → #3B74CC`） |
| `brand-blue` | `#3B74CC` | 低飽和霧藍（Primary 按鈕與 Logo 漸層終點） |
| `brand-hover` | `#1F509E` | 主按鈕 Hover |
| `brand-light` (`brand-cyan`) | `#7BA4E0` | 柔霧鋼藍（Active Tab 底條/文字、拉桿漸層終點、圖表主線） |
| `trade-buy` | `#47A378` | 低飽和霧翠綠（買盤文字、K 線漲幅、深度曲線） |
| `trade-buy-solid` / `trade-buy-deep` | `#2F8A61` / `#246E4D` | 買入按鈕同色系漸層（`#246E4D → #2F8A61`） |
| `trade-buy-light` | `#7CC4A2` | 買入標籤 / 徽章高對比文字 |
| `trade-buy-soft` | `rgba(47, 138, 97, 0.15)` | 買盤深度視覺進度條 / 買入標籤底色 |
| `trade-sell` | `#CF6260` | 低飽和磚紅（賣盤文字、K 線跌幅、深度曲線） |
| `trade-sell-solid` / `trade-sell-deep` | `#BF4B49` / `#A33B39` | 賣出按鈕同色系漸層（`#A33B39 → #BF4B49`） |
| `trade-sell-light` | `#E08B89` | 賣出 / 撤單標籤高對比文字 |
| `trade-sell-soft` | `rgba(191, 75, 73, 0.16)` | 賣盤深度視覺進度條 / 賣出標籤底色 |
| `status-warning` | `#CFA242` | 低飽和香檳金（警告圖示、自選星號、EMA26） |
| `status-warning-light` | `#DEC078` | 警告徽章（部分成交）與大額下單提醒文字 |
| `status-warning-soft` | `rgba(207, 162, 66, 0.15)` | 警告徽章與大額提示底色 |
| `text-primary` | `#F1F5F9` | 主文字（冷白） |
| `text-secondary` | `#9FB3D1` | 次要數值與標籤（霧藍灰） |
| `text-muted` | `#6B82A8` | 表頭、弱提示、時間戳 |

---

## 2. 字體與數值顯示規範

- **UI 字體**：`Inter, 'Noto Sans TC', system-ui, sans-serif`
- **數據/價格字體**：`'JetBrains Mono', ui-monospace, SFMono-Regular, monospace`
- **等寬對齊**：所有價格、數量、漲跌幅、餘額、時間戳一律套用 `font-mono tabular-nums`。
