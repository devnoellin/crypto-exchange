export const DEFAULT_LOCALE = 'zh-TW'
export const LOCALE_STORAGE_KEY = 'vertex_locale'

export const DEFAULT_SYMBOL = 'BTC_USDT'
export const ORDERBOOK_DEPTH = 26
export const KLINE_INTERVALS = ['1m', '5m', '15m', '1h', '4h', '1d'] as const

export type KlineInterval = (typeof KLINE_INTERVALS)[number]

/**
 * 編譯期與執行期雙重判定：正式 Production Build 永遠為 false，並使 Rollup Tree-Shake 剔除 Mock。
 */
export function isDevMockEnabled(): boolean {
  return Boolean((import.meta.env.DEV || __APP_PREVIEW_MODE__) && __APP_ENABLE_MOCK__)
}
