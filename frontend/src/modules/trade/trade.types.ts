import type { OrderSide, OrderType } from '@/modules/order/order.types'

export type { OrderSide, OrderType }

export interface PlaceOrderPayload {
  symbol: string
  side: OrderSide
  type: OrderType
  price: number | null
  stopPrice: number | null
  quantity: number
  clientOrderId: string
}

export interface PendingOrderConfirmation {
  symbol: string
  side: OrderSide
  type: OrderType
  stopPrice: number | null
  price: number | null
  quantity: number
  estimatedTotalUsdt: number
  estimatedFeeText: string
}
