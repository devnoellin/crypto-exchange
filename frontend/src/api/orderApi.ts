import { httpClient } from '@/core/http/httpClient'
import type { OrderRecord, UserTradeRecord } from '@/modules/order/order.types'

const DEFAULT_ORDER_HISTORY_LIMIT = 50
const DEFAULT_USER_TRADES_LIMIT = 50

export const orderApi = {
  fetchOpenOrders(symbol?: string): Promise<OrderRecord[]> {
    return httpClient.get<OrderRecord[]>('/orders/open', symbol ? { symbol } : undefined)
  },
  fetchOrderHistory(symbol?: string, limit = DEFAULT_ORDER_HISTORY_LIMIT): Promise<OrderRecord[]> {
    return httpClient.get<OrderRecord[]>('/orders/history', {
      ...(symbol ? { symbol } : {}),
      limit,
    })
  },
  fetchUserTrades(
    symbol?: string,
    limit = DEFAULT_USER_TRADES_LIMIT,
  ): Promise<UserTradeRecord[]> {
    return httpClient.get<UserTradeRecord[]>('/orders/trades', {
      ...(symbol ? { symbol } : {}),
      limit,
    })
  },
  cancelOrder(orderId: string): Promise<OrderRecord> {
    return httpClient.delete<OrderRecord>(`/orders/${orderId}`)
  },
  cancelAllOpenOrders(symbol?: string): Promise<OrderRecord[]> {
    const query = symbol ? `?symbol=${encodeURIComponent(symbol)}` : ''

    return httpClient.delete<OrderRecord[]>(`/orders/open${query}`)
  },
}
