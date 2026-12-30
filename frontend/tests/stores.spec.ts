import { beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useKlineChartAction } from '@/modules/klineChart/useKlineChartAction'
import { useKlineChartStore } from '@/modules/klineChart/useKlineChartStore'
import { useMarketAction } from '@/modules/market/ticker/useMarketAction'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { useMarketOverviewAction } from '@/modules/market/overview/useMarketOverviewAction'
import { useDepthChartAction } from '@/modules/orderBook/depthChart/useDepthChartAction'
import { useOrderBookAction } from '@/modules/orderBook/ladder/useOrderBookAction'
import { useOrderAction } from '@/modules/order/useOrderAction'
import { useOrderStore } from '@/modules/order/useOrderStore'
import { useDepositAction } from '@/modules/wallet/deposit/useDepositAction'
import { useDepositStore } from '@/modules/wallet/deposit/useDepositStore'
import { useWalletAction } from '@/modules/wallet/overview/useWalletAction'
import { useWalletStore } from '@/modules/wallet/overview/useWalletStore'
import type { OrderRecord } from '@/modules/order/order.types'

describe('useMarketStore / useMarketAction', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
  })

  it('marketStore 應支援自選收藏切換與篩選', () => {
    const store = useMarketStore()
    const action = useMarketAction()

    action.setTickers([
      {
        symbol: 'BTC_USDT',
        baseAsset: 'BTC',
        quoteAsset: 'USDT',
        lastPrice: 96500,
        priceChange24h: 500,
        priceChangePercent24h: 0.52,
        high24h: 97000,
        low24h: 95000,
        volume24h: 100,
        quoteVolume24h: 9650000,
        pricePrecision: 2,
        quantityPrecision: 5,
        minOrderQuantity: 0.0001,
      },
      {
        symbol: 'SOL_USDT',
        baseAsset: 'SOL',
        quoteAsset: 'USDT',
        lastPrice: 215,
        priceChange24h: -3,
        priceChangePercent24h: -1.38,
        high24h: 220,
        low24h: 210,
        volume24h: 5000,
        quoteVolume24h: 1075000,
        pricePrecision: 2,
        quantityPrecision: 3,
        minOrderQuantity: 0.01,
      },
    ])

    action.setFavoritesOnly(true)
    expect(store.filteredTickers.map((item) => item.symbol)).toEqual(['BTC_USDT'])

    action.toggleFavoriteSymbol('SOL_USDT')
    expect(action.isFavoriteSymbol('SOL_USDT')).toBe(true)
    expect(store.filteredTickers.map((item) => item.symbol)).toEqual(['BTC_USDT', 'SOL_USDT'])

    const overviewAction = useMarketOverviewAction()

    overviewAction.setSearchQuery('SOL')
    expect(overviewAction.filteredTickers.value.map((item) => item.symbol)).toEqual(['SOL_USDT'])
  })
})

describe('useWalletStore / useWalletAction', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
  })

  it('walletStore 應正確累加估算總資產與更新單筆餘額', () => {
    const store = useWalletStore()
    const action = useWalletAction()

    action.setBalances([
      { asset: 'USDT', available: 10000, locked: 500, total: 10500, estimatedUsdtValue: 10500 },
      { asset: 'BTC', available: 0.5, locked: 0, total: 0.5, estimatedUsdtValue: 48250 },
    ])

    expect(store.totalEstimatedUsdt).toBe(58750)
    expect(store.availableByAssetMap.get('USDT')).toBe(10000)

    action.upsertBalances([
      { asset: 'USDT', available: 20000, locked: 0, total: 20000, estimatedUsdtValue: 20000 },
    ])
    expect(store.totalEstimatedUsdt).toBe(68250)

    const depositStore = useDepositStore()
    const depositAction = useDepositAction()

    depositAction.openDepositModal()
    depositAction.setDepositingAsset('USDT')
    expect(depositStore.isDepositModalOpen).toBe(true)
    expect(depositStore.depositingAsset).toBe('USDT')
  })
})

describe('useOrderStore / useOrderAction', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
  })

  it('orderStore 應依委託狀態正確維護當前委託與歷史委託列表', () => {
    const store = useOrderStore()
    const action = useOrderAction()
    const baseOrder: OrderRecord = {
      id: 'ord-1',
      clientOrderId: 'vx-1',
      symbol: 'BTC_USDT',
      side: 'Buy',
      type: 'Limit',
      price: 90000,
      stopPrice: null,
      triggerDirection: 'None',
      quantity: 0.1,
      filledQuantity: 0,
      remainingQuantity: 0.1,
      averagePrice: 0,
      status: 'Open',
      createdAt: new Date().toISOString(),
      updatedAt: new Date().toISOString(),
    }

    action.upsertOrder(baseOrder)
    expect(store.openOrders).toHaveLength(1)
    expect(store.orderHistory).toHaveLength(1)

    action.upsertOrder({ ...baseOrder, status: 'Cancelled' })
    expect(store.openOrders).toHaveLength(0)
    expect(store.orderHistory[0]?.status).toBe('Cancelled')
  })
})

describe('useOrderBookAction / useOrderBookStore', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
  })

  it('orderBookAction 應依盤口快照正確計算聚合價位、買賣力道比例與深度圖幾何', () => {
    const orderBookAction = useOrderBookAction()

    orderBookAction.setOrderBookTickSize('10')
    orderBookAction.setOrderBook({
      symbol: 'BTC_USDT',
      lastPrice: 96500,
      updatedAt: new Date().toISOString(),
      asks: [
        { price: 96505, quantity: 1, total: 1 },
        { price: 96508, quantity: 2, total: 3 },
      ],
      bids: [
        { price: 96495, quantity: 3, total: 3 },
        { price: 96485, quantity: 4, total: 7 },
      ],
    })

    const depthChartAction = useDepthChartAction()

    expect(orderBookAction.displayAsks.value).toEqual([{ price: 96510, quantity: 3, total: 3 }])
    expect(orderBookAction.displayBids.value).toHaveLength(2)
    expect(orderBookAction.bidAskRatio.value).toEqual({ bidPercent: 70, askPercent: 30 })
    expect(depthChartAction.depthChartGeometry.value).not.toBeNull()
  })
})

describe('useKlineChartStore / useKlineChartAction', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
  })

  it('klineChartStore 應正確維護 K 線序列、即時更新與指標開關', () => {
    const klineStore = useKlineChartStore()
    const klineAction = useKlineChartAction()

    klineAction.setKlines([
      { time: 1_700_000_000, open: 100, high: 110, low: 95, close: 105, volume: 10 },
    ])
    klineAction.applyKlineBar({
      time: 1_700_000_000,
      open: 100,
      high: 115,
      low: 95,
      close: 112,
      volume: 14,
    })

    expect(klineStore.klines).toHaveLength(1)
    expect(klineStore.klineReadoutBar?.close).toBe(112)

    klineAction.toggleKlineIndicator('ma99')
    expect(klineStore.maVisibility.ma99).toBe(true)
  })
})
