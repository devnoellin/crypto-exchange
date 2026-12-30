import type { OrderSide, OrderType } from '@/core/types/tradeTypes'

export type { OrderSide, OrderType }
export type OrderStatus = 'Open' | 'PartiallyFilled' | 'Filled' | 'Cancelled' | 'PendingTrigger'
export type TriggerDirection = 'None' | 'Above' | 'Below'

export interface OrderRecord {
  id: string
  clientOrderId: string | null
  symbol: string
  side: OrderSide
  type: OrderType
  price: number
  stopPrice: number | null
  triggerDirection: TriggerDirection
  quantity: number
  filledQuantity: number
  remainingQuantity: number
  averagePrice: number
  status: OrderStatus
  createdAt: string
  updatedAt: string
}

export interface UserTradeRecord {
  id: string
  orderId: string
  symbol: string
  side: OrderSide
  price: number
  quantity: number
  quoteTotal: number
  fee: number
  feeAsset: string
  executedAt: string
}
