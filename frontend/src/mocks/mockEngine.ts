import type {
  AccountProfile,
  AccountSession,
  SessionStatusResponse,
} from '@/modules/account/account.types'
import type { CreatePriceAlertPayload, PriceAlertRecord } from '@/modules/alert/alert.types'
import type { PortfolioAnalytics } from '@/modules/analytics/analytics.types'
import type { CreateGridBotPayload, GridBotRecord } from '@/modules/gridBot/gridBot.types'
import type { KlineBar } from '@/modules/klineChart/klineChart.types'
import type { MarketTradeItem, TickerItem } from '@/modules/market/market.types'
import type { OrderBookSnapshot } from '@/modules/orderBook/orderBook.types'
import type { OrderRecord, UserTradeRecord } from '@/modules/order/order.types'
import type { PlaceOrderPayload } from '@/modules/trade/trade.types'
import type { WalletBalance, WalletLedgerRecord } from '@/modules/wallet/wallet.types'
import { advanceMockTickMarket, buildMockOrderBook } from './mockMarketEngine'
import {
  cancelMockOrder,
  evaluateTriggeredStopOrders,
  getMockOpenOrders,
  placeMockOrder,
} from './mockOrderEngine'
import {
  buildMockPortfolioAnalytics,
  createMockGridBot,
  createMockPriceAlert,
  deleteMockPriceAlert,
  evaluateGridBotArbitrages,
  evaluateTriggeredPriceAlerts,
  stopMockGridBot,
} from './mockBotAndAnalyticsEngine'
import {
  MOCK_DEFAULT_DEPOSIT_AMOUNT,
  MOCK_ORDERBOOK_DEFAULT_DEPTH,
  MOCK_SESSION_TTL_MS,
  appendMockLedger,
  createInitialMockState,
  type MockExchangeState,
} from './mockSeedData'

const QUOTE_ASSET_USDT = 'USDT'
const BALANCE_DECIMAL_PLACES = 6
const USDT_VALUE_DECIMAL_PLACES = 2
const HTTP_STATUS_UNAUTHORIZED = 401

export interface SimulatedTickResult {
  ticker: TickerItem
  orderBook: OrderBookSnapshot
  trade: MarketTradeItem
  updatedKlines: { interval: string; kline: KlineBar }[]
  triggeredOrders: OrderRecord[]
  triggeredAlerts: PriceAlertRecord[]
  hasBalanceChange: boolean
}

class DevMockExchangeEngine {
  private readonly state: MockExchangeState

  constructor() {
    this.state = createInitialMockState()
  }

  public login(email: string): AccountSession {
    this.state.hasActiveSession = true
    this.state.currentProfile = {
      id: 'mock-trader-001',
      email,
      nickname: email.split('@')[0] || 'CyberTrader',
      createdAt: new Date().toISOString(),
    }

    return {
      accessToken: 'mock-dev-jwt-token',
      expiresAt: new Date(Date.now() + MOCK_SESSION_TTL_MS).toISOString(),
      account: this.state.currentProfile,
    }
  }

  public register(email: string, nickname: string): AccountSession {
    this.state.hasActiveSession = true
    this.state.currentProfile = {
      id: 'mock-trader-001',
      email,
      nickname,
      createdAt: new Date().toISOString(),
    }

    return {
      accessToken: 'mock-dev-jwt-token',
      expiresAt: new Date(Date.now() + MOCK_SESSION_TTL_MS).toISOString(),
      account: this.state.currentProfile,
    }
  }

  public getSessionStatus(): SessionStatusResponse {
    return {
      hasSession: this.state.hasActiveSession,
    }
  }

  public refreshSession(): AccountSession {
    if (!this.state.hasActiveSession) {
      throw {
        status: HTTP_STATUS_UNAUTHORIZED,
        code: 'UNAUTHORIZED',
        message: 'Session expired',
      }
    }

    return {
      accessToken: 'mock-dev-jwt-token',
      expiresAt: new Date(Date.now() + MOCK_SESSION_TTL_MS).toISOString(),
      account: this.state.currentProfile,
    }
  }

  public logout(): { revoked: boolean } {
    this.state.hasActiveSession = false

    return { revoked: true }
  }

  public getProfile(): AccountProfile {
    return this.state.currentProfile
  }

  public getTickers(): TickerItem[] {
    return Array.from(this.state.tickers.values())
  }

  public getOrderBook(symbol: string, depth = MOCK_ORDERBOOK_DEFAULT_DEPTH): OrderBookSnapshot {
    return buildMockOrderBook(this.state, symbol, depth)
  }

  public getRecentTrades(symbol: string): MarketTradeItem[] {
    return [...(this.state.tradesBySymbol.get(symbol) ?? [])]
  }

  public getKlines(symbol: string, interval: string): KlineBar[] {
    return [
      ...(this.state.klinesMap.get(`${symbol}:${interval}`) ??
        this.state.klinesMap.get(`${symbol}:1m`) ??
        []),
    ]
  }

  private toWalletBalance(asset: string, available: number, locked: number): WalletBalance {
    const total = available + locked
    const unitPrice =
      asset === QUOTE_ASSET_USDT
        ? 1
        : (this.state.tickers.get(`${asset}_${QUOTE_ASSET_USDT}`)?.lastPrice ?? 0)

    return {
      asset,
      available: Number(available.toFixed(BALANCE_DECIMAL_PLACES)),
      locked: Number(locked.toFixed(BALANCE_DECIMAL_PLACES)),
      total: Number(total.toFixed(BALANCE_DECIMAL_PLACES)),
      estimatedUsdtValue: Number((total * unitPrice).toFixed(USDT_VALUE_DECIMAL_PLACES)),
    }
  }

  public getBalances(): WalletBalance[] {
    const balances: WalletBalance[] = []

    for (const [asset, wallet] of this.state.walletMap.entries()) {
      balances.push(this.toWalletBalance(asset, wallet.available, wallet.locked))
    }

    return balances.sort((left, right) => right.estimatedUsdtValue - left.estimatedUsdtValue)
  }

  public getLedgers(asset?: string): WalletLedgerRecord[] {
    return this.state.ledgers.filter((item) => !asset || item.asset === asset.toUpperCase())
  }

  public depositAssets(asset: string, amount = MOCK_DEFAULT_DEPOSIT_AMOUNT): WalletBalance {
    const key = asset.toUpperCase()
    const current = this.state.walletMap.get(key) ?? { available: 0, locked: 0 }

    current.available += amount
    this.state.walletMap.set(key, current)
    appendMockLedger(this.state, key, 'Deposit', amount, current.available, current.locked, 'DEPOSIT_CREDIT')

    return this.toWalletBalance(key, current.available, current.locked)
  }

  public placeOrder(payload: PlaceOrderPayload): OrderRecord {
    return placeMockOrder(this.state, payload)
  }

  public cancelOrder(orderId: string): OrderRecord {
    return cancelMockOrder(this.state, orderId)
  }

  public cancelAllOpenOrders(symbol?: string): OrderRecord[] {
    return getMockOpenOrders(this.state, symbol).map((order) => cancelMockOrder(this.state, order.id))
  }

  public getOpenOrders(symbol?: string): OrderRecord[] {
    return getMockOpenOrders(this.state, symbol)
  }

  public getOrderHistory(symbol?: string): OrderRecord[] {
    return this.state.orders.filter((order) => !symbol || order.symbol === symbol)
  }

  public getUserTrades(symbol?: string): UserTradeRecord[] {
    return this.state.userTrades.filter((trade) => !symbol || trade.symbol === symbol)
  }

  public getPortfolioAnalytics(): PortfolioAnalytics {
    return buildMockPortfolioAnalytics(this.state, this.getBalances())
  }

  public getGridBots(): GridBotRecord[] {
    return [...this.state.gridBots]
  }

  public createGridBot(payload: CreateGridBotPayload): GridBotRecord {
    return createMockGridBot(this.state, payload)
  }

  public stopGridBot(botId: string): GridBotRecord {
    return stopMockGridBot(this.state, botId)
  }

  public getPriceAlerts(): PriceAlertRecord[] {
    return [...this.state.priceAlerts]
  }

  public createPriceAlert(payload: CreatePriceAlertPayload): PriceAlertRecord {
    return createMockPriceAlert(this.state, payload)
  }

  public deletePriceAlert(alertId: string): { deleted: boolean } {
    return deleteMockPriceAlert(this.state, alertId)
  }

  public simulateTick(symbol: string): SimulatedTickResult {
    const marketUpdate = advanceMockTickMarket(this.state, symbol)
    const { ticker } = marketUpdate
    const stopResult = evaluateTriggeredStopOrders(this.state, ticker, ticker.lastPrice)
    const isGridBalanceChanged = evaluateGridBotArbitrages(this.state, ticker.symbol, ticker.lastPrice)
    const triggeredAlerts = evaluateTriggeredPriceAlerts(this.state, ticker.symbol, ticker.lastPrice)

    return {
      ...marketUpdate,
      triggeredOrders: stopResult.triggeredOrders,
      triggeredAlerts,
      hasBalanceChange: stopResult.hasBalanceChange || isGridBalanceChanged,
    }
  }
}

export const devMockEngine = new DevMockExchangeEngine()
