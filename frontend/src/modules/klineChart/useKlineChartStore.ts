import { computed, reactive, ref } from 'vue'
import { defineStore } from 'pinia'
import type { KlineInterval } from '@/core/config/appConfig'
import { MA_LONG_PERIOD, MA_MEDIUM_PERIOD, MA_SHORT_PERIOD } from './klineChartConfig'
import { calculateSimpleMovingAverage } from './klineIndicators'
import type { KlineBar, MaVisibilityState, MarketChartMode } from './klineChart.types'

export const useKlineChartStore = defineStore('klineChart', () => {
  const klines = ref<KlineBar[]>([])
  const latestKlineUpdate = ref<KlineBar | null>(null)
  const activeInterval = ref<KlineInterval>('1m')
  const activeChartMode = ref<MarketChartMode>('kline')
  const hoveredKlineBar = ref<KlineBar | null>(null)
  const maVisibility = reactive<MaVisibilityState>({
    ma7: true,
    ma25: true,
    ma99: false,
    ema: false,
    boll: false,
  })

  const klineReadoutBar = computed<KlineBar | null>(() => {
    if (hoveredKlineBar.value) {
      return hoveredKlineBar.value
    }

    return klines.value.length > 0 ? (klines.value[klines.value.length - 1] ?? null) : null
  })

  const latestMaValues = computed(() => {
    const bars = klines.value
    const ma7 = calculateSimpleMovingAverage(bars, MA_SHORT_PERIOD)
    const ma25 = calculateSimpleMovingAverage(bars, MA_MEDIUM_PERIOD)
    const ma99 = calculateSimpleMovingAverage(bars, MA_LONG_PERIOD)

    return {
      ma7: ma7[ma7.length - 1]?.value ?? null,
      ma25: ma25[ma25.length - 1]?.value ?? null,
      ma99: ma99[ma99.length - 1]?.value ?? null,
    }
  })

  return {
    klines,
    latestKlineUpdate,
    activeInterval,
    activeChartMode,
    hoveredKlineBar,
    maVisibility,
    klineReadoutBar,
    latestMaValues,
  }
})
