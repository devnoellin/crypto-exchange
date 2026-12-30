import { emitRealtimeEvent } from '@/core/realtime/realtimeClient'
import { devMockEngine } from './mockEngine'

const MOCK_TICK_INTERVAL_MS = 1_400

let timerHandle: number | null = null
let activeMockSymbol = 'BTC_USDT'

export function setMockActiveSymbol(symbol: string): void {
  activeMockSymbol = symbol.toUpperCase()
}

export function startMockRealtimeFeed(): void {
  if (timerHandle !== null) {
    return
  }

  timerHandle = window.setInterval(() => {
    const tick = devMockEngine.simulateTick(activeMockSymbol)

    emitRealtimeEvent('TickerUpdated', tick.ticker)
    emitRealtimeEvent('OrderBookUpdated', tick.orderBook)
    emitRealtimeEvent('TradeExecuted', tick.trade)

    for (const item of tick.updatedKlines) {
      emitRealtimeEvent('KlineUpdated', {
        symbol: activeMockSymbol,
        interval: item.interval,
        kline: item.kline,
      })
    }

    for (const order of tick.triggeredOrders) {
      emitRealtimeEvent('UserOrderUpdated', order)
    }

    for (const alert of tick.triggeredAlerts) {
      emitRealtimeEvent('PriceAlertTriggered', alert)
    }

    if (tick.hasBalanceChange) {
      emitRealtimeEvent('BalanceUpdated', devMockEngine.getBalances())
    }
  }, MOCK_TICK_INTERVAL_MS)
}
