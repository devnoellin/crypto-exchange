import { httpClient } from '@/core/http/httpClient'
import type { KlineBar } from '@/modules/klineChart/klineChart.types'
import type { MarketTradeItem, TickerItem } from '@/modules/market/market.types'
import type { OrderBookSnapshot } from '@/modules/orderBook/orderBook.types'

const DEFAULT_ORDERBOOK_DEPTH = 26
const DEFAULT_RECENT_TRADES_LIMIT = 40
const DEFAULT_KLINE_LIMIT = 180

export const marketApi = {
  fetchTickers(): Promise<TickerItem[]> {
    return httpClient.get<TickerItem[]>('/markets/tickers')
  },
  fetchOrderBook(symbol: string, depth = DEFAULT_ORDERBOOK_DEPTH): Promise<OrderBookSnapshot> {
    return httpClient.get<OrderBookSnapshot>(`/markets/${symbol}/orderbook`, { depth })
  },
  fetchRecentTrades(
    symbol: string,
    limit = DEFAULT_RECENT_TRADES_LIMIT,
  ): Promise<MarketTradeItem[]> {
    return httpClient.get<MarketTradeItem[]>(`/markets/${symbol}/trades`, { limit })
  },
  fetchKlines(
    symbol: string,
    interval = '1m',
    limit = DEFAULT_KLINE_LIMIT,
  ): Promise<KlineBar[]> {
    return httpClient.get<KlineBar[]>(`/markets/${symbol}/klines`, { interval, limit })
  },
}
