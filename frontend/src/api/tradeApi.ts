import { httpClient } from '@/core/http/httpClient'
import type { OrderRecord } from '@/modules/order/order.types'
import type { PlaceOrderPayload } from '@/modules/trade/trade.types'

export const tradeApi = {
  placeOrder(payload: PlaceOrderPayload): Promise<OrderRecord> {
    return httpClient.post<OrderRecord>('/orders', payload)
  },
}
