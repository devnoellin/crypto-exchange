import type { CreatePriceAlertPayload, PriceAlertRecord } from '@/modules/alert/alert.types'
import type { AssetPositionPnl, PortfolioAnalytics } from '@/modules/analytics/analytics.types'
import type { CreateGridBotPayload, GridBotRecord } from '@/modules/gridBot/gridBot.types'
import type { WalletBalance } from '@/modules/wallet/wallet.types'
import {
  MOCK_ANALYTICS_WIN_RATE,
  MOCK_EQUITY_CURVE_LABELS,
  MOCK_EQUITY_CURVE_WEIGHTS,
  MOCK_GRID_PROFIT_EFFICIENCY,
  appendMockLedger,
  type MockExchangeState,
} from './mockSeedData'

const QUOTE_ASSET_USDT = 'USDT'
const MOCK_AVG_ENTRY_DISCOUNT_RATIO = 0.985
const USDT_DECIMAL_PLACES = 2
const GRID_STEP_PRECISION = 4
const GRID_PROFIT_PRECISION = 4
const PERCENT_MULTIPLIER = 100
const ALERT_ID_RADIX = 36
const ALERT_ID_SUFFIX_START = 2
const ALERT_ID_SUFFIX_END = 5
const HTTP_STATUS = {
  BAD_REQUEST: 400,
  NOT_FOUND: 404,
} as const

function roundToDecimals(value: number, decimals: number): number {
  return Number(value.toFixed(decimals))
}

function buildAssetPositionPnl(
  state: MockExchangeState,
  balance: WalletBalance,
  totalEquityUsdt: number,
): AssetPositionPnl {
  const allocationPercent =
    totalEquityUsdt > 0
      ? roundToDecimals(
          (balance.estimatedUsdtValue / totalEquityUsdt) * PERCENT_MULTIPLIER,
          USDT_DECIMAL_PLACES,
        )
      : 0

  // 穩定幣 USDT 基準價恆為 1，無浮動未實現損益
  if (balance.asset === QUOTE_ASSET_USDT) {
    return {
      asset: balance.asset,
      holdingQuantity: balance.total,
      averageEntryPrice: 1,
      currentPrice: 1,
      marketValueUsdt: balance.estimatedUsdtValue,
      unrealizedPnlUsdt: 0,
      unrealizedPnlPercent: 0,
      realizedPnlUsdt: 0,
      allocationPercent,
    }
  }

  const ticker = state.tickers.get(`${balance.asset}_${QUOTE_ASSET_USDT}`)
  const currentPrice = ticker?.lastPrice ?? 0
  const avgEntry = roundToDecimals(
    currentPrice * MOCK_AVG_ENTRY_DISCOUNT_RATIO,
    USDT_DECIMAL_PLACES,
  )
  const unrealizedPnl = roundToDecimals(
    (currentPrice - avgEntry) * balance.total,
    USDT_DECIMAL_PLACES,
  )
  const unrealizedPct =
    avgEntry > 0
      ? roundToDecimals(
          ((currentPrice - avgEntry) / avgEntry) * PERCENT_MULTIPLIER,
          USDT_DECIMAL_PLACES,
        )
      : 0

  return {
    asset: balance.asset,
    holdingQuantity: balance.total,
    averageEntryPrice: avgEntry,
    currentPrice,
    marketValueUsdt: balance.estimatedUsdtValue,
    unrealizedPnlUsdt: unrealizedPnl,
    unrealizedPnlPercent: unrealizedPct,
    realizedPnlUsdt: 0,
    allocationPercent,
  }
}

export function buildMockPortfolioAnalytics(
  state: MockExchangeState,
  balances: WalletBalance[],
): PortfolioAnalytics {
  const totalEquityUsdt = balances.reduce((sum, item) => sum + item.estimatedUsdtValue, 0)
  const positions = balances.map((balance) => buildAssetPositionPnl(state, balance, totalEquityUsdt))
  const totalUnrealized = positions.reduce((sum, item) => sum + item.unrealizedPnlUsdt, 0)
  const gridProfit = state.gridBots.reduce((sum, bot) => sum + bot.realizedProfitUsdt, 0)
  const totalFees = state.userTrades.reduce(
    (sum, trade) => sum + trade.fee * (trade.feeAsset === QUOTE_ASSET_USDT ? 1 : trade.price),
    0,
  )
  const baseEquity = Math.max(0, totalEquityUsdt - totalUnrealized - gridProfit)

  return {
    totalEquityUsdt: roundToDecimals(totalEquityUsdt, USDT_DECIMAL_PLACES),
    totalUnrealizedPnlUsdt: roundToDecimals(totalUnrealized, USDT_DECIMAL_PLACES),
    totalRealizedPnlUsdt: roundToDecimals(gridProfit, USDT_DECIMAL_PLACES),
    totalFeesPaidUsdt: roundToDecimals(totalFees, USDT_DECIMAL_PLACES),
    winRatePercent: MOCK_ANALYTICS_WIN_RATE,
    totalTradesCount: state.userTrades.length,
    positions,
    equityCurve: MOCK_EQUITY_CURVE_LABELS.map((label, idx) => ({
      label,
      equityUsdt: roundToDecimals(
        baseEquity + (totalUnrealized + gridProfit) * (MOCK_EQUITY_CURVE_WEIGHTS[idx] ?? 1),
        USDT_DECIMAL_PLACES,
      ),
    })),
  }
}

export function createMockGridBot(
  state: MockExchangeState,
  payload: CreateGridBotPayload,
): GridBotRecord {
  const usdtWallet = state.walletMap.get(QUOTE_ASSET_USDT) ?? { available: 0, locked: 0 }

  if (usdtWallet.available < payload.investmentUsdt) {
    throw {
      code: 'INSUFFICIENT_BALANCE',
      message: 'USDT 可用餘額不足',
      status: HTTP_STATUS.BAD_REQUEST,
    }
  }

  const botId = `mock-grid-${Date.now()}`

  usdtWallet.available -= payload.investmentUsdt
  usdtWallet.locked += payload.investmentUsdt
  appendMockLedger(
    state,
    QUOTE_ASSET_USDT,
    'GridBotFreeze',
    payload.investmentUsdt,
    usdtWallet.available,
    usdtWallet.locked,
    botId,
  )

  const bot: GridBotRecord = {
    id: botId,
    symbol: payload.symbol,
    lowerPrice: payload.lowerPrice,
    upperPrice: payload.upperPrice,
    gridCount: payload.gridCount,
    gridStep: roundToDecimals(
      (payload.upperPrice - payload.lowerPrice) / payload.gridCount,
      GRID_STEP_PRECISION,
    ),
    investmentUsdt: payload.investmentUsdt,
    status: 'Running',
    completedArbitrages: 0,
    realizedProfitUsdt: 0,
    profitPercent: 0,
    createdAt: new Date().toISOString(),
    stoppedAt: null,
  }

  state.gridBots.unshift(bot)
  const ticker = state.tickers.get(payload.symbol)
  const initialIndex = ticker
    ? Math.max(0, Math.min(payload.gridCount, Math.floor((ticker.lastPrice - payload.lowerPrice) / bot.gridStep)))
    : 0

  state.gridBotLastIndexMap.set(botId, initialIndex)

  return { ...bot }
}

export function stopMockGridBot(state: MockExchangeState, botId: string): GridBotRecord {
  const bot = state.gridBots.find((item) => item.id === botId)

  if (!bot || bot.status !== 'Running') {
    throw {
      code: 'ORDER_NOT_FOUND',
      message: '找不到運行中的量化策略',
      status: HTTP_STATUS.NOT_FOUND,
    }
  }

  const usdtWallet = state.walletMap.get(QUOTE_ASSET_USDT)

  if (usdtWallet) {
    usdtWallet.locked = Math.max(0, usdtWallet.locked - bot.investmentUsdt)
    usdtWallet.available += bot.investmentUsdt
    appendMockLedger(
      state,
      QUOTE_ASSET_USDT,
      'GridBotUnfreeze',
      bot.investmentUsdt,
      usdtWallet.available,
      usdtWallet.locked,
      bot.id,
    )
  }

  bot.status = 'Stopped'
  bot.stoppedAt = new Date().toISOString()

  return { ...bot }
}

export function createMockPriceAlert(
  state: MockExchangeState,
  payload: CreatePriceAlertPayload,
): PriceAlertRecord {
  const randomSuffix = Math.random()
    .toString(ALERT_ID_RADIX)
    .slice(ALERT_ID_SUFFIX_START, ALERT_ID_SUFFIX_END)
  const alert: PriceAlertRecord = {
    id: `mock-alert-${Date.now()}-${randomSuffix}`,
    symbol: payload.symbol.toUpperCase(),
    condition: payload.condition,
    targetPrice: payload.targetPrice,
    note: payload.note ?? '',
    isTriggered: false,
    triggeredPrice: null,
    createdAt: new Date().toISOString(),
    triggeredAt: null,
  }

  state.priceAlerts.unshift(alert)

  return { ...alert }
}

export function deleteMockPriceAlert(
  state: MockExchangeState,
  alertId: string,
): { deleted: boolean } {
  const index = state.priceAlerts.findIndex((item) => item.id === alertId)

  if (index >= 0) {
    state.priceAlerts.splice(index, 1)
  }

  return { deleted: true }
}

export function evaluateGridBotArbitrages(
  state: MockExchangeState,
  symbol: string,
  nextPrice: number,
): boolean {
  let hasBalanceChange = false

  for (const bot of state.gridBots) {
    const isEligible =
      bot.symbol === symbol &&
      bot.status === 'Running' &&
      bot.gridStep > 0 &&
      nextPrice >= bot.lowerPrice &&
      nextPrice <= bot.upperPrice

    if (!isEligible) {
      continue
    }

    const nextIndex = Math.max(
      0,
      Math.min(bot.gridCount, Math.floor((nextPrice - bot.lowerPrice) / bot.gridStep)),
    )
    const prevIndex = state.gridBotLastIndexMap.get(bot.id) ?? nextIndex

    if (nextIndex === prevIndex) {
      continue
    }

    const crossed = Math.abs(nextIndex - prevIndex)

    state.gridBotLastIndexMap.set(bot.id, nextIndex)
    const profitRate = (bot.gridStep / bot.lowerPrice) * MOCK_GRID_PROFIT_EFFICIENCY
    const profit = roundToDecimals(
      (bot.investmentUsdt / bot.gridCount) * profitRate * crossed,
      GRID_PROFIT_PRECISION,
    )
    const usdtWallet = state.walletMap.get(QUOTE_ASSET_USDT)

    if (profit > 0 && usdtWallet) {
      bot.completedArbitrages += crossed
      bot.realizedProfitUsdt = roundToDecimals(bot.realizedProfitUsdt + profit, GRID_PROFIT_PRECISION)
      bot.profitPercent = roundToDecimals(
        (bot.realizedProfitUsdt / bot.investmentUsdt) * PERCENT_MULTIPLIER,
        USDT_DECIMAL_PLACES,
      )
      usdtWallet.available += profit
      appendMockLedger(
        state,
        QUOTE_ASSET_USDT,
        'GridBotProfit',
        profit,
        usdtWallet.available,
        usdtWallet.locked,
        bot.id,
      )
      hasBalanceChange = true
    }
  }

  return hasBalanceChange
}

export function evaluateTriggeredPriceAlerts(
  state: MockExchangeState,
  symbol: string,
  nextPrice: number,
): PriceAlertRecord[] {
  const triggeredAlerts: PriceAlertRecord[] = []

  for (const alert of state.priceAlerts) {
    if (alert.symbol !== symbol || alert.isTriggered) {
      continue
    }

    const isHit =
      (alert.condition === 'Above' && nextPrice >= alert.targetPrice) ||
      (alert.condition === 'Below' && nextPrice <= alert.targetPrice)

    if (!isHit) {
      continue
    }

    alert.isTriggered = true
    alert.triggeredPrice = nextPrice
    alert.triggeredAt = new Date().toISOString()
    triggeredAlerts.push({ ...alert })
  }

  return triggeredAlerts
}
