import { describe, expect, it } from 'vitest'
import {
  aggregateOrderBookLevels,
  computeTickSizeOptions,
} from '@/modules/orderBook/orderBookUtils'
import type { OrderBookLevel } from '@/modules/orderBook/orderBook.types'
import {
  calculateBollingerBands,
  calculateExponentialMovingAverage,
  calculateSimpleMovingAverage,
} from '@/modules/klineChart/klineIndicators'
import type { KlineBar } from '@/modules/klineChart/klineChart.types'

describe('orderBook & klineChart pure utilities', () => {
  it('應依價格精度產生 4 檔盤口聚合步進', () => {
    const btcTicks = computeTickSizeOptions(2)

    expect(btcTicks.map((item) => item.label)).toEqual(['0.01', '0.1', '1', '10'])

    const dogeTicks = computeTickSizeOptions(4)

    expect(dogeTicks.map((item) => item.label)).toEqual(['0.0001', '0.001', '0.01', '0.1'])
  })

  it('應將買盤向下聚合、賣盤向上聚合並正確計算累計掛單量', () => {
    const asks: OrderBookLevel[] = [
      { price: 96501.2, quantity: 0.5, total: 0.5 },
      { price: 96508.9, quantity: 0.3, total: 0.8 },
      { price: 96511.1, quantity: 1.0, total: 1.8 },
    ]

    const groupedAsks = aggregateOrderBookLevels(asks, 10, 'ask', 0)

    expect(groupedAsks).toEqual([
      { price: 96510, quantity: 0.8, total: 0.8 },
      { price: 96520, quantity: 1.0, total: 1.8 },
    ])

    const bids: OrderBookLevel[] = [
      { price: 96499.8, quantity: 0.4, total: 0.4 },
      { price: 96492.1, quantity: 0.6, total: 1.0 },
      { price: 96488.5, quantity: 2.0, total: 3.0 },
    ]

    const groupedBids = aggregateOrderBookLevels(bids, 10, 'bid', 0)

    expect(groupedBids).toEqual([
      { price: 96490, quantity: 1.0, total: 1.0 },
      { price: 96480, quantity: 2.0, total: 3.0 },
    ])
  })

  it('應正確計算簡單移動平均線（MA）', () => {
    const bars: KlineBar[] = [10, 20, 30, 40, 50].map((close, index) => ({
      time: 1_700_000_000 + index * 60,
      open: close,
      high: close,
      low: close,
      close,
      volume: 1,
    }))

    const ma3 = calculateSimpleMovingAverage(bars, 3)

    expect(ma3).toEqual([
      { time: 1_700_000_120, value: 20 },
      { time: 1_700_000_180, value: 30 },
      { time: 1_700_000_240, value: 40 },
    ])

    const ema3 = calculateExponentialMovingAverage(bars, 3)

    expect(ema3).toHaveLength(3)
    expect(ema3[0]?.value).toBe(20)
    expect(ema3[2]?.value).toBe(40)

    const boll = calculateBollingerBands(bars, 3, 2)

    expect(boll).toHaveLength(3)
    expect(boll[0]!.upper).toBeGreaterThan(boll[0]!.middle)
    expect(boll[0]!.lower).toBeLessThan(boll[0]!.middle)
  })
})
