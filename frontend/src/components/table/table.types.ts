import type { Component } from 'vue'

export type TableAlign = 'left' | 'center' | 'right'
export type SortDirection = 'asc' | 'desc' | null

export interface TableColumn<TRow> {
  key: string
  label: string
  align?: TableAlign
  width?: string
  isNumeric?: boolean
  /** 開啟該欄點擊排序（▲/▼） */
  isSortable?: boolean
  /** 自訂排序取值器（預設讀取 row[column.key]） */
  sortBy?: (row: TRow) => number | string
  /** 宣告式客製 Cell 元件，讓 UiTable 自動掛載專屬業務顯示組件 */
  cellComponent?: Component
  /** 計算傳入客製 Cell 元件的 Props */
  getCellProps?: (row: TRow) => Record<string, unknown>
  /** 純文字格式化備援（同時作為 CSV 匯出值） */
  formatter?: (row: TRow) => string
}
