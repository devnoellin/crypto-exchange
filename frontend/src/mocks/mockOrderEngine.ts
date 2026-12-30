import type { TickerItem } from '@/modules/market/market.types'
import type { OrderRecord } from '@/modules/order/order.types'
import type { PlaceOrderPayload } from '@/modules/trade/trade.types'
import {
  MOCK_TRADING_FEE_RATE,
  appendMockLedger,
  type MockExchangeState,
  type MockWalletState,
} from './mockSeedData'

const FEE_DECIMAL_PLACES = 8
const QUOTE_TOTAL_DECIMAL_PLACES = 2
const ORDER_ID_RADIX = 36
const ORDER_ID_SUFFIX_START = 2
const ORDER_ID_SUFFIX_END = 6
const HTTP_STATUS = {
  BAD_REQUEST: 400,
  NOT_FOUND: 404,
} as const

interface OrderExecutionContext {
  state: MockExchangeState
  ticker: TickerItem
  payload: PlaceOrderPayload
  orderId: string
  nowIso: string
  executionPrice: number
  isBuy: boolean
  lockAsset: string
  receiveAsset: string
  requiredLock: number
  lockWallet: MockWalletState
}

function placeStopLimitOrder(ctx: OrderExecutionContext): OrderRecord {
  const stopPrice = ctx.payload.stopPrice!

  ctx.lockWallet.available -= ctx.requiredLock
  ctx.lockWallet.locked += ctx.requiredLock
  appendMockLedger(
    ctx.state,
    ctx.lockAsset,
    'OrderFreeze',
    ctx.requiredLock,
    ctx.lockWallet.available,
    ctx.lockWallet.locked,
    ctx.orderId,
  )

  const stopOrder: OrderRecord = {
    id: ctx.orderId,
    clientOrderId: ctx.payload.clientOrderId,
    symbol: ctx.ticker.symbol,
    side: ctx.payload.side,
    type: 'StopLimit',
    price: ctx.executionPrice,
    stopPrice,
    triggerDirection: stopPrice >= ctx.ticker.lastPrice ? 'Above' : 'Below',
    quantity: ctx.payload.quantity,
    filledQuantity: 0,
    remainingQuantity: ctx.payload.quantity,
    averagePrice: 0,
    status: 'PendingTrigger',
    createdAt: ctx.nowIso,
    updatedAt: ctx.nowIso,
  }

  ctx.state.orders.unshift(stopOrder)

  return stopOrder
}

function executeImmediateFillOrder(ctx: OrderExecutionContext): OrderRecord {
  const fillPrice =
    ctx.payload.type === 'Market'
      ? ctx.ticker.lastPrice
      : Math.min(ctx.executionPrice, ctx.ticker.lastPrice)
  const actualCost = ctx.isBuy ? fillPrice * ctx.payload.quantity : ctx.payload.quantity
  const grossReceive = ctx.isBuy ? ctx.payload.quantity : fillPrice * ctx.payload.quantity
  const feeAmount = Number((grossReceive * MOCK_TRADING_FEE_RATE).toFixed(FEE_DECIMAL_PLACES))
  const netReceive = Math.max(0, grossReceive - feeAmount)

  ctx.lockWallet.available -= actualCost
  const receiveWallet = ctx.state.walletMap.get(ctx.receiveAsset) ?? { available: 0, locked: 0 }

  receiveWallet.available += netReceive
  ctx.state.walletMap.set(ctx.receiveAsset, receiveWallet)

  appendMockLedger(ctx.state, ctx.lockAsset, 'TradeDebit', actualCost, ctx.lockWallet.available, ctx.lockWallet.locked, ctx.orderId)
  appendMockLedger(ctx.state, ctx.receiveAsset, 'TradeCredit', netReceive, receiveWallet.available, receiveWallet.locked, ctx.orderId)
  appendMockLedger(ctx.state, ctx.receiveAsset, 'TradeFee', feeAmount, receiveWallet.available, receiveWallet.locked, ctx.orderId)

  const filledOrder: OrderRecord = {
    id: ctx.orderId,
    clientOrderId: ctx.payload.clientOrderId,
    symbol: ctx.ticker.symbol,
    side: ctx.payload.side,
    type: ctx.payload.type,
    price: ctx.payload.type === 'Limit' ? ctx.executionPrice : 0,
    stopPrice: null,
    triggerDirection: 'None',
    quantity: ctx.payload.quantity,
    filledQuantity: ctx.payload.quantity,
    remainingQuantity: 0,
    averagePrice: fillPrice,
    status: 'Filled',
    createdAt: ctx.nowIso,
    updatedAt: ctx.nowIso,
  }

  ctx.state.orders.unshift(filledOrder)
  ctx.state.userTrades.unshift({
    id: `mock-utrade-${Date.now()}`,
    orderId: ctx.orderId,
    symbol: ctx.ticker.symbol,
    side: ctx.payload.side,
    price: fillPrice,
    quantity: ctx.payload.quantity,
    quoteTotal: Number((fillPrice * ctx.payload.quantity).toFixed(QUOTE_TOTAL_DECIMAL_PLACES)),
    fee: feeAmount,
    feeAsset: ctx.receiveAsset,
    executedAt: ctx.nowIso,
  })

  return filledOrder
}

function placeOpenLimitOrder(ctx: OrderExecutionContext): OrderRecord {
  ctx.lockWallet.available -= ctx.requiredLock
  ctx.lockWallet.locked += ctx.requiredLock
  appendMockLedger(
    ctx.state,
    ctx.lockAsset,
    'OrderFreeze',
    ctx.requiredLock,
    ctx.lockWallet.available,
    ctx.lockWallet.locked,
    ctx.orderId,
  )

  const openOrder: OrderRecord = {
    id: ctx.orderId,
    clientOrderId: ctx.payload.clientOrderId,
    symbol: ctx.ticker.symbol,
    side: ctx.payload.side,
    type: ctx.payload.type,
    price: ctx.executionPrice,
    stopPrice: null,
    triggerDirection: 'None',
    quantity: ctx.payload.quantity,
    filledQuantity: 0,
    remainingQuantity: ctx.payload.quantity,
    averagePrice: 0,
    status: 'Open',
    createdAt: ctx.nowIso,
    updatedAt: ctx.nowIso,
  }

  ctx.state.orders.unshift(openOrder)

  return openOrder
}

function shouldFillOrderImmediately(
  payload: PlaceOrderPayload,
  executionPrice: number,
  lastPrice: number,
): boolean {
  if (payload.type === 'Market') {
    return true
  }

  return payload.side === 'Buy' ? executionPrice >= lastPrice : executionPrice <= lastPrice
}

export function placeMockOrder(state: MockExchangeState, payload: PlaceOrderPayload): OrderRecord {
  const ticker = state.tickers.get(payload.symbol)

  if (!ticker) {
    throw { code: 'SYMBOL_NOT_FOUND', message: '找不到交易對', status: HTTP_STATUS.NOT_FOUND }
  }

  const executionPrice = payload.type === 'Market' ? ticker.lastPrice : (payload.price ?? ticker.lastPrice)
  const isBuy = payload.side === 'Buy'
  const lockAsset = isBuy ? ticker.quoteAsset : ticker.baseAsset
  const receiveAsset = isBuy ? ticker.baseAsset : ticker.quoteAsset
  const requiredLock = isBuy ? executionPrice * payload.quantity : payload.quantity
  const lockWallet = state.walletMap.get(lockAsset) ?? { available: 0, locked: 0 }

  if (lockWallet.available < requiredLock) {
    throw {
      code: 'INSUFFICIENT_BALANCE',
      message: `${lockAsset} 可用餘額不足`,
      status: HTTP_STATUS.BAD_REQUEST,
    }
  }

  const randomSuffix = Math.random()
    .toString(ORDER_ID_RADIX)
    .slice(ORDER_ID_SUFFIX_START, ORDER_ID_SUFFIX_END)
  const ctx: OrderExecutionContext = {
    state,
    ticker,
    payload,
    orderId: `mock-order-${Date.now()}-${randomSuffix}`,
    nowIso: new Date().toISOString(),
    executionPrice,
    isBuy,
    lockAsset,
    receiveAsset,
    requiredLock,
    lockWallet,
  }

  if (payload.type === 'StopLimit' && payload.stopPrice) {
    return placeStopLimitOrder(ctx)
  }

  if (shouldFillOrderImmediately(payload, executionPrice, ticker.lastPrice)) {
    return executeImmediateFillOrder(ctx)
  }

  return placeOpenLimitOrder(ctx)
}

export function getMockOpenOrders(state: MockExchangeState, symbol?: string): OrderRecord[] {
  return state.orders.filter(
    (order) =>
      (order.status === 'Open' ||
        order.status === 'PartiallyFilled' ||
        order.status === 'PendingTrigger') &&
      (!symbol || order.symbol === symbol),
  )
}

export function cancelMockOrder(state: MockExchangeState, orderId: string): OrderRecord {
  const order = state.orders.find((item) => item.id === orderId)
  const isCancellable =
    order &&
    (order.status === 'Open' ||
      order.status === 'PartiallyFilled' ||
      order.status === 'PendingTrigger')

  if (!isCancellable) {
    throw {
      code: 'ORDER_CANNOT_CANCEL',
      message: '此委託單無法撤單',
      status: HTTP_STATUS.BAD_REQUEST,
    }
  }

  const [baseAsset = 'BTC', quoteAsset = 'USDT'] = order.symbol.split('_')
  const refundAsset = order.side === 'Buy' ? quoteAsset : baseAsset
  const refundAmount =
    order.side === 'Buy' ? order.price * order.remainingQuantity : order.remainingQuantity

  const wallet = state.walletMap.get(refundAsset)

  if (wallet) {
    wallet.locked = Math.max(0, wallet.locked - refundAmount)
    wallet.available += refundAmount
    appendMockLedger(state, refundAsset, 'OrderUnfreeze', refundAmount, wallet.available, wallet.locked, orderId)
  }

  order.status = 'Cancelled'
  order.updatedAt = new Date().toISOString()

  return { ...order }
}

function settleTriggeredStopOrder(
  state: MockExchangeState,
  order: OrderRecord,
  ticker: TickerItem,
  nextPrice: number,
): boolean {
  const isBuy = order.side === 'Buy'
  const shouldFill = (isBuy && order.price >= nextPrice) || (!isBuy && order.price <= nextPrice)

  if (!shouldFill) {
    order.status = 'Open'
    order.updatedAt = new Date().toISOString()

    return false
  }

  const lockAsset = isBuy ? ticker.quoteAsset : ticker.baseAsset
  const receiveAsset = isBuy ? ticker.baseAsset : ticker.quoteAsset
  const lockedAmt = isBuy ? order.price * order.quantity : order.quantity
  const grossReceive = isBuy ? order.quantity : nextPrice * order.quantity
  const feeAmt = Number((grossReceive * MOCK_TRADING_FEE_RATE).toFixed(FEE_DECIMAL_PLACES))
  const netReceive = Math.max(0, grossReceive - feeAmt)

  const lockWallet = state.walletMap.get(lockAsset)

  if (lockWallet) {
    lockWallet.locked = Math.max(0, lockWallet.locked - lockedAmt)
    const refund = isBuy ? Math.max(0, (order.price - nextPrice) * order.quantity) : 0

    lockWallet.available += refund
  }

  const receiveWallet = state.walletMap.get(receiveAsset) ?? { available: 0, locked: 0 }

  receiveWallet.available += netReceive
  state.walletMap.set(receiveAsset, receiveWallet)

  order.status = 'Filled'
  order.filledQuantity = order.quantity
  order.remainingQuantity = 0
  order.averagePrice = nextPrice
  order.updatedAt = new Date().toISOString()

  return true
}

export function evaluateTriggeredStopOrders(
  state: MockExchangeState,
  ticker: TickerItem,
  nextPrice: number,
): { triggeredOrders: OrderRecord[]; hasBalanceChange: boolean } {
  const triggeredOrders: OrderRecord[] = []
  let hasBalanceChange = false

  for (const order of state.orders) {
    if (order.symbol !== ticker.symbol || order.status !== 'PendingTrigger' || !order.stopPrice) {
      continue
    }

    const isTriggered =
      (order.triggerDirection === 'Above' && nextPrice >= order.stopPrice) ||
      (order.triggerDirection === 'Below' && nextPrice <= order.stopPrice)

    if (!isTriggered) {
      continue
    }

    if (settleTriggeredStopOrder(state, order, ticker, nextPrice)) {
      hasBalanceChange = true
    }
    triggeredOrders.push({ ...order })
  }

  return { triggeredOrders, hasBalanceChange }
}
