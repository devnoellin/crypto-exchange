import { DEFAULT_PRICE_PRECISION } from '@/core/utils/format'
import type { OrderType } from '@/modules/order/order.types'

export { DEFAULT_PRICE_PRECISION }
export const TRADING_FEE_RATE = 0.001
export const DEFAULT_QUANTITY_PRECISION = 4
export const STEP_BASE = 10
export const HIGH_VALUE_CONFIRM_THRESHOLD_USDT = 10_000

export function calculateEstimatedOrderTotal(
  orderType: OrderType,
  rawQuantity: string,
  rawPrice: string,
  marketLastPrice: number,
): number {
  const quantity = Number(rawQuantity)
  const price = orderType === 'Market' ? marketLastPrice : Number(rawPrice)

  if (!Number.isFinite(quantity) || !Number.isFinite(price) || quantity <= 0 || price <= 0) {
    return 0
  }

  return quantity * price
}

export function calculateBuyEstimatedFee(rawQuantity: string): number {
  const quantity = Number(rawQuantity)

  if (!Number.isFinite(quantity) || quantity <= 0) {
    return 0
  }

  return quantity * TRADING_FEE_RATE
}

export function calculateSellEstimatedFee(estimatedTotal: number): number {
  if (estimatedTotal <= 0) {
    return 0
  }

  return estimatedTotal * TRADING_FEE_RATE
}

export function calculatePriceStep(precision: number): number {
  return Number((STEP_BASE ** -precision).toFixed(precision)) * STEP_BASE
}

export function calculateFlooredQuantity(rawQuantity: number, quantityPrecision: number): string {
  const factor = STEP_BASE ** quantityPrecision
  const floored = Math.floor(rawQuantity * factor) / factor

  return floored > 0 ? floored.toFixed(quantityPrecision) : ''
}
