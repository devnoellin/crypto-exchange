import { tradeApi } from '@/api/tradeApi'
import { i18n } from '@/core/i18n'
import { pushToast } from '@/core/toast/toastService'
import { formatPrice, formatQuantity, generateClientOrderId } from '@/core/utils/format'
import type { useAccountStore } from '@/modules/account/useAccountStore'
import type { TickerItem } from '@/modules/market/market.types'
import type { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import type { OrderRecord, OrderSide, OrderType } from '@/modules/order/order.types'
import type { useOrderAction } from '@/modules/order/useOrderAction'
import type { useWalletAction } from '@/modules/wallet/overview/useWalletAction'
import type { useLargeOrderConfirmAction } from '../confirm/useLargeOrderConfirmAction'
import {
  DEFAULT_PRICE_PRECISION,
  HIGH_VALUE_CONFIRM_THRESHOLD_USDT,
  TRADING_FEE_RATE,
} from '../tradeCalculators'
import type { PendingOrderConfirmation } from '../trade.types'
import type { useTradeStore } from './useTradeStore'

export interface SpotOrderExecutionDeps {
  tradeStore: ReturnType<typeof useTradeStore>
  accountStore: ReturnType<typeof useAccountStore>
  marketStore: ReturnType<typeof useMarketStore>
  walletAction: ReturnType<typeof useWalletAction>
  orderAction: ReturnType<typeof useOrderAction>
  largeOrderConfirmAction: ReturnType<typeof useLargeOrderConfirmAction>
}

interface ValidatedOrderDraft {
  side: OrderSide
  orderType: OrderType
  limitPrice: number | null
  stopPrice: number | null
  quantity: number
  estimatedTotalUsdt: number
}

function parsePositiveNumber(rawValue: string): number | null {
  const parsed = Number(rawValue)

  if (!Number.isFinite(parsed) || parsed <= 0) {
    return null
  }

  return parsed
}

function validateOrderDraft(
  side: OrderSide,
  orderType: OrderType,
  ticker: TickerItem,
  rawPrice: string,
  rawStopPrice: string,
  rawQuantity: string,
): ValidatedOrderDraft | null {
  const quantity = parsePositiveNumber(rawQuantity)

  if (quantity === null) {
    pushToast('warning', i18n.global.t('trade.invalidQuantity'))

    return null
  }

  if (quantity < ticker.minOrderQuantity) {
    pushToast(
      'warning',
      i18n.global.t('trade.minQuantityHint', {
        min: ticker.minOrderQuantity,
        asset: ticker.baseAsset,
      }),
    )

    return null
  }

  const needsLimitPrice = orderType === 'Limit' || orderType === 'StopLimit'
  const limitPrice = needsLimitPrice ? parsePositiveNumber(rawPrice) : null

  if (needsLimitPrice && limitPrice === null) {
    pushToast('warning', i18n.global.t('trade.invalidPrice'))

    return null
  }

  const stopPrice = orderType === 'StopLimit' ? parsePositiveNumber(rawStopPrice) : null

  if (orderType === 'StopLimit' && stopPrice === null) {
    pushToast('warning', i18n.global.t('trade.invalidStopPrice'))

    return null
  }

  const effectivePrice = limitPrice ?? ticker.lastPrice

  return {
    side,
    orderType,
    limitPrice,
    stopPrice,
    quantity,
    estimatedTotalUsdt: effectivePrice * quantity,
  }
}

function buildHighValueConfirmation(
  draft: ValidatedOrderDraft,
  ticker: TickerItem,
): PendingOrderConfirmation {
  const isBuy = draft.side === 'Buy'
  const feeText = isBuy
    ? `${formatQuantity(draft.quantity * TRADING_FEE_RATE, ticker.quantityPrecision)} ${ticker.baseAsset}`
    : `${formatPrice(draft.estimatedTotalUsdt * TRADING_FEE_RATE, DEFAULT_PRICE_PRECISION)} ${ticker.quoteAsset}`

  return {
    symbol: ticker.symbol,
    side: draft.side,
    type: draft.orderType,
    stopPrice: draft.stopPrice,
    price: draft.limitPrice,
    quantity: draft.quantity,
    estimatedTotalUsdt: draft.estimatedTotalUsdt,
    estimatedFeeText: feeText,
  }
}

function notifyOrderCreatedToast(
  createdOrder: OrderRecord,
  ticker: TickerItem,
  stopPrice: number | null,
): void {
  const pairText = ticker.symbol.replace('_', '/')

  if (createdOrder.status === 'PendingTrigger' && stopPrice !== null) {
    pushToast(
      'info',
      i18n.global.t('trade.stopOrderSubmitted', {
        stopPrice: formatPrice(stopPrice, ticker.pricePrecision),
      }),
    )

    return
  }

  const toastKey =
    createdOrder.status === 'Filled' ? 'trade.orderFilledImmediate' : 'trade.orderSubmitted'

  pushToast('success', i18n.global.t(toastKey, { symbol: pairText }))
}

function setSubmittingState(
  tradeStore: ReturnType<typeof useTradeStore>,
  side: OrderSide,
  isLoading: boolean,
): void {
  if (side === 'Buy') {
    tradeStore.isSubmittingBuy = isLoading

    return
  }

  tradeStore.isSubmittingSell = isLoading
}

async function submitValidatedOrder(
  draft: ValidatedOrderDraft,
  ticker: TickerItem,
  deps: SpotOrderExecutionDeps,
): Promise<boolean> {
  setSubmittingState(deps.tradeStore, draft.side, true)

  try {
    const createdOrder = await tradeApi.placeOrder({
      symbol: ticker.symbol,
      side: draft.side,
      type: draft.orderType,
      price: draft.limitPrice,
      stopPrice: draft.stopPrice,
      quantity: draft.quantity,
      clientOrderId: generateClientOrderId(),
    })

    deps.orderAction.upsertOrder(createdOrder)
    if (draft.side === 'Buy') {
      deps.tradeStore.buyQuantity = ''
      deps.tradeStore.buyPercent = 0
    } else {
      deps.tradeStore.sellQuantity = ''
      deps.tradeStore.sellPercent = 0
    }

    await Promise.all([
      deps.walletAction.fetchBalances(),
      deps.orderAction.fetchAllOrderLists(ticker.symbol),
    ])
    notifyOrderCreatedToast(createdOrder, ticker, draft.stopPrice)

    return true
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)

    return false
  } finally {
    setSubmittingState(deps.tradeStore, draft.side, false)
  }
}

export async function executeSpotOrder(
  side: OrderSide,
  isConfirmed: boolean,
  deps: SpotOrderExecutionDeps,
  onSuccess?: () => void,
): Promise<boolean> {
  if (!deps.accountStore.isAuthenticated) {
    pushToast('warning', i18n.global.t('trade.loginToTrade'))

    return false
  }

  const ticker = deps.marketStore.activeTicker

  if (!ticker) {
    return false
  }

  const isBuy = side === 'Buy'
  const draft = validateOrderDraft(
    side,
    deps.tradeStore.orderType,
    ticker,
    isBuy ? deps.tradeStore.buyPrice : deps.tradeStore.sellPrice,
    isBuy ? deps.tradeStore.buyStopPrice : deps.tradeStore.sellStopPrice,
    isBuy ? deps.tradeStore.buyQuantity : deps.tradeStore.sellQuantity,
  )

  if (!draft) {
    return false
  }

  if (!isConfirmed && draft.estimatedTotalUsdt >= HIGH_VALUE_CONFIRM_THRESHOLD_USDT) {
    const confirmation = buildHighValueConfirmation(draft, ticker)

    deps.largeOrderConfirmAction.openConfirmation(confirmation, () =>
      executeSpotOrder(side, true, deps, onSuccess),
    )

    return false
  }

  const isSuccess = await submitValidatedOrder(draft, ticker, deps)

  if (isSuccess && onSuccess) {
    onSuccess()
  }

  return isSuccess
}
