export interface AssetPositionPnl {
  asset: string
  holdingQuantity: number
  averageEntryPrice: number
  currentPrice: number
  marketValueUsdt: number
  unrealizedPnlUsdt: number
  unrealizedPnlPercent: number
  realizedPnlUsdt: number
  allocationPercent: number
}

export interface EquityPoint {
  label: string
  equityUsdt: number
}

export interface PortfolioAnalytics {
  totalEquityUsdt: number
  totalUnrealizedPnlUsdt: number
  totalRealizedPnlUsdt: number
  totalFeesPaidUsdt: number
  winRatePercent: number
  totalTradesCount: number
  positions: AssetPositionPnl[]
  equityCurve: EquityPoint[]
}
