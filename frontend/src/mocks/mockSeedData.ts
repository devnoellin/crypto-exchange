import type { AccountProfile } from '@/modules/account/account.types'
import type { PriceAlertRecord } from '@/modules/alert/alert.types'
import type { GridBotRecord } from '@/modules/gridBot/gridBot.types'
import type { KlineBar } from '@/modules/klineChart/klineChart.types'
import type { MarketTradeItem, TickerItem } from '@/modules/market/market.types'
import type { OrderRecord, UserTradeRecord } from '@/modules/order/order.types'
import type { WalletLedgerRecord, WalletLedgerType } from '@/modules/wallet/wallet.types'

export interface MockPairSpec {
  symbol: string
  baseAsset: string
  quoteAsset: string
  basePrice: number
  pricePrecision: number
  quantityPrecision: number
  minOrderQuantity: number
}

export interface MockWalletState {
  available: number
  locked: number
}

export interface MockExchangeState {
  tickers: Map<string, TickerItem>
  tradesBySymbol: Map<string, MarketTradeItem[]>
  klinesMap: Map<string, KlineBar[]>
  walletMap: Map<string, MockWalletState>
  ledgers: WalletLedgerRecord[]
  orders: OrderRecord[]
  userTrades: UserTradeRecord[]
  gridBots: GridBotRecord[]
  priceAlerts: PriceAlertRecord[]
  gridBotLastIndexMap: Map<string, number>
  currentProfile: AccountProfile
  hasActiveSession: boolean
}

export const MOCK_DEFAULT_SYMBOL = 'BTC_USDT'
export const MOCK_ORDERBOOK_DEFAULT_DEPTH = 26
export const MOCK_TRADING_FEE_RATE = 0.001
export const MOCK_SESSION_TTL_MS = 86_400_000
export const MOCK_DEFAULT_DEPOSIT_AMOUNT = 1000
export const MOCK_MAX_RECENT_TRADES = 50
export const MOCK_GRID_PROFIT_EFFICIENCY = 0.85
export const MOCK_ANALYTICS_WIN_RATE = 72.5
export const MOCK_EQUITY_CURVE_WEIGHTS = [0, 0.2, 0.14, 0.45, 0.68, 0.86, 1] as const
export const MOCK_EQUITY_CURVE_LABELS = ['D-6', 'D-5', 'D-4', 'D-3', 'D-2', 'D-1', 'Now'] as const

export const PAIR_SPECS: MockPairSpec[] = [
  {
    symbol: 'BTC_USDT',
    baseAsset: 'BTC',
    quoteAsset: 'USDT',
    basePrice: 96_500,
    pricePrecision: 2,
    quantityPrecision: 5,
    minOrderQuantity: 0.0001,
  },
  {
    symbol: 'ETH_USDT',
    baseAsset: 'ETH',
    quoteAsset: 'USDT',
    basePrice: 3_420,
    pricePrecision: 2,
    quantityPrecision: 4,
    minOrderQuantity: 0.001,
  },
  {
    symbol: 'SOL_USDT',
    baseAsset: 'SOL',
    quoteAsset: 'USDT',
    basePrice: 215.5,
    pricePrecision: 2,
    quantityPrecision: 3,
    minOrderQuantity: 0.01,
  },
  {
    symbol: 'BNB_USDT',
    baseAsset: 'BNB',
    quoteAsset: 'USDT',
    basePrice: 685.2,
    pricePrecision: 2,
    quantityPrecision: 3,
    minOrderQuantity: 0.01,
  },
  {
    symbol: 'DOGE_USDT',
    baseAsset: 'DOGE',
    quoteAsset: 'USDT',
    basePrice: 0.385,
    pricePrecision: 4,
    quantityPrecision: 1,
    minOrderQuantity: 10,
  },
]

export const INTERVAL_SECONDS: Record<string, number> = {
  '1m': 60,
  '5m': 300,
  '15m': 900,
  '1h': 3600,
  '4h': 14_400,
  '1d': 86_400,
}

const INITIAL_WALLET_GRANTS: [string, number][] = [
  ['USDT', 100_000],
  ['BTC', 0.5],
  ['ETH', 5],
  ['SOL', 50],
  ['BNB', 20],
  ['DOGE', 10_000],
]

export function appendMockLedger(
  state: MockExchangeState,
  asset: string,
  transactionType: WalletLedgerType,
  amount: number,
  availableAfter: number,
  lockedAfter: number,
  referenceId: string,
): void {
  state.ledgers.unshift({
    id: `mock-ledger-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`,
    asset,
    transactionType,
    amount: Number(amount.toFixed(6)),
    availableAfter: Number(availableAfter.toFixed(6)),
    lockedAfter: Number(lockedAfter.toFixed(6)),
    referenceId,
    createdAt: new Date().toISOString(),
  })
}

function buildInitialTicker(spec: MockPairSpec): TickerItem {
  const changePercent = Number(((Math.random() - 0.45) * 6).toFixed(2))
  const priceChange = Number((spec.basePrice * (changePercent / 100)).toFixed(spec.pricePrecision))
  const lastPrice = Number((spec.basePrice + priceChange).toFixed(spec.pricePrecision))

  return {
    symbol: spec.symbol,
    baseAsset: spec.baseAsset,
    quoteAsset: spec.quoteAsset,
    lastPrice,
    priceChange24h: priceChange,
    priceChangePercent24h: changePercent,
    high24h: Number((lastPrice * 1.032).toFixed(spec.pricePrecision)),
    low24h: Number((lastPrice * 0.968).toFixed(spec.pricePrecision)),
    volume24h: Number((1500 / (spec.basePrice / 100 + 1) + 120).toFixed(2)),
    quoteVolume24h: Math.round(45_000_000 + Math.random() * 180_000_000),
    pricePrecision: spec.pricePrecision,
    quantityPrecision: spec.quantityPrecision,
    minOrderQuantity: spec.minOrderQuantity,
  }
}

function buildInitialTrades(spec: MockPairSpec, lastPrice: number): MarketTradeItem[] {
  const trades: MarketTradeItem[] = []
  let priceCursor = lastPrice

  for (let i = 0; i < 30; i++) {
    priceCursor = Number(
      (priceCursor * (1 + (Math.random() - 0.5) * 0.0012)).toFixed(spec.pricePrecision),
    )
    trades.push({
      id: `mock-trade-${spec.symbol}-${i}`,
      symbol: spec.symbol,
      price: priceCursor,
      quantity: Number(
        (spec.minOrderQuantity * (5 + Math.random() * 60)).toFixed(spec.quantityPrecision),
      ),
      side: Math.random() > 0.5 ? 'Buy' : 'Sell',
      executedAt: new Date(Date.now() - i * 4_500).toISOString(),
    })
  }

  return trades
}

function buildInitialKlines(
  spec: MockPairSpec,
  lastPrice: number,
  nowSec: number,
  stepSec: number,
): KlineBar[] {
  const bars: KlineBar[] = []
  const latestBucket = nowSec - (nowSec % stepSec)
  let running = lastPrice * 0.985

  for (let idx = 120; idx >= 0; idx--) {
    const open = Number(running.toFixed(spec.pricePrecision))
    const drift = (lastPrice - open) * 0.04 + open * (Math.random() - 0.5) * 0.008
    const close = Number(Math.max(spec.basePrice * 0.5, open + drift).toFixed(spec.pricePrecision))
    const wick = open * (0.001 + Math.random() * 0.003)

    bars.push({
      time: latestBucket - idx * stepSec,
      open,
      high: Number((Math.max(open, close) + wick).toFixed(spec.pricePrecision)),
      low: Number((Math.min(open, close) - wick).toFixed(spec.pricePrecision)),
      close,
      volume: Number((10 + Math.random() * 90).toFixed(2)),
    })
    running = close
  }

  return bars
}

export function createInitialMockState(): MockExchangeState {
  const state: MockExchangeState = {
    tickers: new Map<string, TickerItem>(),
    tradesBySymbol: new Map<string, MarketTradeItem[]>(),
    klinesMap: new Map<string, KlineBar[]>(),
    walletMap: new Map<string, MockWalletState>(),
    ledgers: [],
    orders: [],
    userTrades: [],
    gridBots: [],
    priceAlerts: [],
    gridBotLastIndexMap: new Map<string, number>(),
    currentProfile: {
      id: 'mock-trader-001',
      email: 'trader@cryptoexchange.local',
      nickname: __APP_PREVIEW_MODE__ ? 'VertexTrader' : 'CyberMockTrader',
      createdAt: new Date().toISOString(),
    },
    hasActiveSession: Boolean(__APP_PREVIEW_MODE__),
  }

  for (const [asset, amount] of INITIAL_WALLET_GRANTS) {
    state.walletMap.set(asset, { available: amount, locked: 0 })
    appendMockLedger(state, asset, 'InitialGrant', amount, amount, 0, 'INITIAL_GRANT')
  }

  const nowSec = Math.floor(Date.now() / 1000)

  for (const spec of PAIR_SPECS) {
    const ticker = buildInitialTicker(spec)

    state.tickers.set(spec.symbol, ticker)
    state.tradesBySymbol.set(spec.symbol, buildInitialTrades(spec, ticker.lastPrice))

    for (const [interval, stepSec] of Object.entries(INTERVAL_SECONDS)) {
      state.klinesMap.set(
        `${spec.symbol}:${interval}`,
        buildInitialKlines(spec, ticker.lastPrice, nowSec, stepSec),
      )
    }
  }

  return state
}
