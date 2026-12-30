export interface OrderBookLevel {
  price: number
  quantity: number
  total: number
}

export interface OrderBookSnapshot {
  symbol: string
  asks: OrderBookLevel[]
  bids: OrderBookLevel[]
  lastPrice: number
  updatedAt: string
}

export type OrderBookDisplayMode = 'all' | 'bids' | 'asks'
