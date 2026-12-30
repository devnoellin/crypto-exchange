export interface TickerItem {
  symbol: string
  baseAsset: string
  quoteAsset: string
  lastPrice: number
  priceChange24h: number
  priceChangePercent24h: number
  high24h: number
  low24h: number
  volume24h: number
  quoteVolume24h: number
  pricePrecision: number
  quantityPrecision: number
  minOrderQuantity: number
}

export interface MarketTradeItem {
  id: string
  symbol: string
  price: number
  quantity: number
  side: string
  executedAt: string
}
