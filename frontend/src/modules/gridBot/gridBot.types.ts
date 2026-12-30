export interface GridBotRecord {
  id: string
  symbol: string
  lowerPrice: number
  upperPrice: number
  gridCount: number
  gridStep: number
  investmentUsdt: number
  status: 'Running' | 'Stopped'
  completedArbitrages: number
  realizedProfitUsdt: number
  profitPercent: number
  createdAt: string
  stoppedAt: string | null
}

export interface CreateGridBotPayload {
  symbol: string
  lowerPrice: number
  upperPrice: number
  gridCount: number
  investmentUsdt: number
}
