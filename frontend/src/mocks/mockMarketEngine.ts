import type { KlineBar } from '@/modules/klineChart/klineChart.types'
import type { MarketTradeItem, TickerItem } from '@/modules/market/market.types'
import type { OrderBookLevel, OrderBookSnapshot } from '@/modules/orderBook/orderBook.types'
import {
  INTERVAL_SECONDS,
  MOCK_DEFAULT_SYMBOL,
  MOCK_MAX_RECENT_TRADES,
  MOCK_ORDERBOOK_DEFAULT_DEPTH,
  type MockExchangeState,
} from './mockSeedData'

const DECIMAL_BASE = 10
const ORDERBOOK_SPREAD_RATIO = 0.00025
const ORDERBOOK_LEVEL_QTY_BASE = 15
const ORDERBOOK_LEVEL_QTY_SPAN = 140
const RANDOM_CENTER_OFFSET = 0.5
const TICK_MAX_VOLATILITY_RATIO = 0.0014
const MIN_TICKER_PRICE = 0.0001
const PERCENT_MULTIPLIER = 100
const PERCENT_DECIMAL_PLACES = 2
const TRADE_ID_RADIX = 36
const TRADE_ID_SUFFIX_START = 2
const TRADE_ID_SUFFIX_END = 5
const LIVE_TRADE_QTY_BASE = 5
const LIVE_TRADE_QTY_SPAN = 50
const MS_PER_SECOND = 1_000
const KLINE_VOLUME_PRECISION = 4

export interface MarketTickUpdate {
  ticker: TickerItem
  orderBook: OrderBookSnapshot
  trade: MarketTradeItem
  updatedKlines: { interval: string; kline: KlineBar }[]
}

function generateRandomOrderBookQuantity(ticker: TickerItem): number {
  const multiplier = ORDERBOOK_LEVEL_QTY_BASE + Math.random() * ORDERBOOK_LEVEL_QTY_SPAN

  return Number((ticker.minOrderQuantity * multiplier).toFixed(ticker.quantityPrecision))
}

export function buildMockOrderBook(
  state: MockExchangeState,
  symbol: string,
  depth = MOCK_ORDERBOOK_DEFAULT_DEPTH,
): OrderBookSnapshot {
  const ticker = state.tickers.get(symbol) ?? state.tickers.get(MOCK_DEFAULT_SYMBOL)!
  const step = Math.max(
    DECIMAL_BASE ** -ticker.pricePrecision,
    Number((ticker.lastPrice * ORDERBOOK_SPREAD_RATIO).toFixed(ticker.pricePrecision)),
  )

  const asks: OrderBookLevel[] = []
  const bids: OrderBookLevel[] = []
  let askTotal = 0
  let bidTotal = 0

  for (let i = 1; i <= depth; i++) {
    const askQty = generateRandomOrderBookQuantity(ticker)

    askTotal = Number((askTotal + askQty).toFixed(ticker.quantityPrecision))
    asks.push({
      price: Number((ticker.lastPrice + step * i).toFixed(ticker.pricePrecision)),
      quantity: askQty,
      total: askTotal,
    })

    const bidQty = generateRandomOrderBookQuantity(ticker)

    bidTotal = Number((bidTotal + bidQty).toFixed(ticker.quantityPrecision))
    bids.push({
      price: Number(Math.max(step, ticker.lastPrice - step * i).toFixed(ticker.pricePrecision)),
      quantity: bidQty,
      total: bidTotal,
    })
  }

  return {
    symbol: ticker.symbol,
    asks,
    bids,
    lastPrice: ticker.lastPrice,
    updatedAt: new Date().toISOString(),
  }
}

function computeNextTicker(ticker: TickerItem): { updatedTicker: TickerItem; delta: number } {
  const delta = ticker.lastPrice * (Math.random() - RANDOM_CENTER_OFFSET) * TICK_MAX_VOLATILITY_RATIO
  const nextPrice = Number(
    Math.max(MIN_TICKER_PRICE, ticker.lastPrice + delta).toFixed(ticker.pricePrecision),
  )
  const open24h = ticker.lastPrice - ticker.priceChange24h
  const nextChange = Number((nextPrice - open24h).toFixed(ticker.pricePrecision))
  const nextPercent =
    open24h > 0
      ? Number(((nextChange / open24h) * PERCENT_MULTIPLIER).toFixed(PERCENT_DECIMAL_PLACES))
      : 0

  return {
    delta,
    updatedTicker: {
      ...ticker,
      lastPrice: nextPrice,
      priceChange24h: nextChange,
      priceChangePercent24h: nextPercent,
      high24h: Math.max(ticker.high24h, nextPrice),
      low24h: Math.min(ticker.low24h, nextPrice),
    },
  }
}

function appendLiveTrade(
  state: MockExchangeState,
  ticker: TickerItem,
  delta: number,
): MarketTradeItem {
  const randomSuffix = Math.random()
    .toString(TRADE_ID_RADIX)
    .slice(TRADE_ID_SUFFIX_START, TRADE_ID_SUFFIX_END)
  const quantityMultiplier = LIVE_TRADE_QTY_BASE + Math.random() * LIVE_TRADE_QTY_SPAN
  const trade: MarketTradeItem = {
    id: `mock-live-${Date.now()}-${randomSuffix}`,
    symbol: ticker.symbol,
    price: ticker.lastPrice,
    quantity: Number((ticker.minOrderQuantity * quantityMultiplier).toFixed(ticker.quantityPrecision)),
    side: delta >= 0 ? 'Buy' : 'Sell',
    executedAt: new Date().toISOString(),
  }

  const trades = state.tradesBySymbol.get(ticker.symbol) ?? []

  trades.unshift(trade)
  if (trades.length > MOCK_MAX_RECENT_TRADES) {
    trades.pop()
  }

  return trade
}

function advanceAllKlineIntervals(
  state: MockExchangeState,
  symbol: string,
  nextPrice: number,
  tradeQuantity: number,
): { interval: string; kline: KlineBar }[] {
  const nowSec = Math.floor(Date.now() / MS_PER_SECOND)
  const updatedKlines: { interval: string; kline: KlineBar }[] = []

  for (const [interval, stepSec] of Object.entries(INTERVAL_SECONDS)) {
    const bars = state.klinesMap.get(`${symbol}:${interval}`) ?? []
    const bucket = nowSec - (nowSec % stepSec)
    let latestBar = bars[bars.length - 1]

    if (!latestBar || latestBar.time !== bucket) {
      latestBar = {
        time: bucket,
        open: nextPrice,
        high: nextPrice,
        low: nextPrice,
        close: nextPrice,
        volume: tradeQuantity,
      }
      bars.push(latestBar)
    } else {
      latestBar = {
        ...latestBar,
        high: Math.max(latestBar.high, nextPrice),
        low: Math.min(latestBar.low, nextPrice),
        close: nextPrice,
        volume: Number((latestBar.volume + tradeQuantity).toFixed(KLINE_VOLUME_PRECISION)),
      }
      bars[bars.length - 1] = latestBar
    }

    updatedKlines.push({ interval, kline: latestBar })
  }

  return updatedKlines
}

export function advanceMockTickMarket(
  state: MockExchangeState,
  symbol: string,
): MarketTickUpdate {
  const currentTicker = state.tickers.get(symbol) ?? state.tickers.get(MOCK_DEFAULT_SYMBOL)!
  const { updatedTicker, delta } = computeNextTicker(currentTicker)

  state.tickers.set(updatedTicker.symbol, updatedTicker)

  const trade = appendLiveTrade(state, updatedTicker, delta)
  const updatedKlines = advanceAllKlineIntervals(
    state,
    updatedTicker.symbol,
    updatedTicker.lastPrice,
    trade.quantity,
  )

  return {
    ticker: updatedTicker,
    orderBook: buildMockOrderBook(state, updatedTicker.symbol, MOCK_ORDERBOOK_DEFAULT_DEPTH),
    trade,
    updatedKlines,
  }
}
