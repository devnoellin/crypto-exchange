import type { OrderBookLevel, OrderBookSnapshot } from './orderBook.types'

export const SPLIT_LEVEL_COUNT = 13
export const SINGLE_SIDE_LEVEL_COUNT = 26
export const MIN_DEPTH_TOTAL_FLOOR = 0.0001
export const DEFAULT_BALANCED_PERCENT = 50

const DECIMAL_BASE = 10
const TICK_MULTIPLIER_TEN = 10
const TICK_MULTIPLIER_THOUSAND = 1000
const TICK_SIZE_MULTIPLIERS = [1, TICK_MULTIPLIER_TEN, 100, TICK_MULTIPLIER_THOUSAND] as const
const FLOAT_ROUNDING_EPSILON = 1e-9
const QUANTITY_DECIMAL_PLACES = 8

export interface TickSizeOption {
  value: string
  label: string
}

export function computeTickSizeOptions(pricePrecision: number): TickSizeOption[] {
  const safePrecision = Math.max(0, pricePrecision)
  const baseStep = Number((DECIMAL_BASE ** -safePrecision).toFixed(safePrecision))

  return TICK_SIZE_MULTIPLIERS.map((multiplier) => {
    const stepValue = baseStep * multiplier
    const decimals = Math.max(0, safePrecision - Math.round(Math.log10(multiplier)))
    const label = stepValue.toFixed(decimals)

    return { value: label, label }
  })
}

export function aggregateOrderBookLevels(
  levels: OrderBookLevel[],
  tickSize: number,
  side: 'ask' | 'bid',
  decimals: number,
): OrderBookLevel[] {
  if (tickSize <= 0) {
    return levels
  }

  const bucketMap = new Map<number, number>()

  for (const level of levels) {
    const scaled = level.price / tickSize
    const bucketIndex =
      side === 'ask'
        ? Math.ceil(scaled - FLOAT_ROUNDING_EPSILON)
        : Math.floor(scaled + FLOAT_ROUNDING_EPSILON)
    const bucketPrice = Number((bucketIndex * tickSize).toFixed(decimals))
    const currentQuantity = bucketMap.get(bucketPrice) ?? 0

    bucketMap.set(
      bucketPrice,
      Number((currentQuantity + level.quantity).toFixed(QUANTITY_DECIMAL_PLACES)),
    )
  }

  const sortedPrices = Array.from(bucketMap.keys()).sort((left, right) => {
    return side === 'ask' ? left - right : right - left
  })

  let cumulativeTotal = 0

  return sortedPrices.map((price) => {
    const quantity = bucketMap.get(price) ?? 0

    cumulativeTotal = Number((cumulativeTotal + quantity).toFixed(QUANTITY_DECIMAL_PLACES))

    return { price, quantity, total: cumulativeTotal }
  })
}

export function computeBarWidth(total: number, maxTotal: number): string {
  const percent = Math.min(100, Math.round((total / maxTotal) * 100))

  return `${percent}%`
}

export function computeMaxDepthTotal(levels: OrderBookLevel[]): number {
  return levels.reduce((max, level) => Math.max(max, level.total), MIN_DEPTH_TOTAL_FLOOR)
}

export function computeBidAskRatio(
  orderBook: OrderBookSnapshot | null,
): { bidPercent: number; askPercent: number } {
  const totalBidVolume = (orderBook?.bids ?? []).reduce((sum, level) => sum + level.quantity, 0)
  const totalAskVolume = (orderBook?.asks ?? []).reduce((sum, level) => sum + level.quantity, 0)
  const combined = totalBidVolume + totalAskVolume

  if (combined <= 0) {
    return { bidPercent: DEFAULT_BALANCED_PERCENT, askPercent: DEFAULT_BALANCED_PERCENT }
  }

  const bidPercent = Math.round((totalBidVolume / combined) * 100)

  return { bidPercent, askPercent: 100 - bidPercent }
}
