export interface KlineBar {
  time: number
  open: number
  high: number
  low: number
  close: number
  volume: number
}

export interface KlineUpdatePayload {
  symbol: string
  interval: string
  kline: KlineBar
}

export type MarketChartMode = 'kline' | 'depth'

export type MaIndicatorKey = 'ma7' | 'ma25' | 'ma99' | 'ema' | 'boll'

export type MaVisibilityState = Record<MaIndicatorKey, boolean>
