import { marketApi } from '@/api/marketApi'
import type { KlineInterval } from '@/core/config/appConfig'
import { i18n } from '@/core/i18n'
import { onRealtimeEvent } from '@/core/realtime/realtimeClient'
import { pushToast } from '@/core/toast/toastService'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { useKlineChartStore } from './useKlineChartStore'
import type {
  KlineBar,
  KlineUpdatePayload,
  MaVisibilityState,
  MarketChartMode,
} from './klineChart.types'

const KLINE_FETCH_LIMIT = 180
const MAX_KLINE_BARS = 300

let isKlineRealtimeBound = false

function replaceKlinesInStore(
  klineChartStore: ReturnType<typeof useKlineChartStore>,
  bars: KlineBar[],
): void {
  klineChartStore.klines = bars
  klineChartStore.latestKlineUpdate = bars.length > 0 ? (bars[bars.length - 1] ?? null) : null
}

function upsertKlineBarInStore(
  klineChartStore: ReturnType<typeof useKlineChartStore>,
  bar: KlineBar,
): void {
  klineChartStore.latestKlineUpdate = bar
  const lastIndex = klineChartStore.klines.length - 1

  if (lastIndex >= 0 && klineChartStore.klines[lastIndex]?.time === bar.time) {
    klineChartStore.klines[lastIndex] = bar

    return
  }

  klineChartStore.klines.push(bar)
  if (klineChartStore.klines.length > MAX_KLINE_BARS) {
    klineChartStore.klines.shift()
  }
}

function bindKlineRealtimeListener(
  klineChartStore: ReturnType<typeof useKlineChartStore>,
  marketStore: ReturnType<typeof useMarketStore>,
): void {
  if (isKlineRealtimeBound) {
    return
  }

  isKlineRealtimeBound = true

  onRealtimeEvent<KlineUpdatePayload>('KlineUpdated', (payload) => {
    if (
      payload.symbol === marketStore.activeSymbol &&
      payload.interval === klineChartStore.activeInterval
    ) {
      upsertKlineBarInStore(klineChartStore, payload.kline)
    }
  })
}

export function useKlineChartAction() {
  const klineChartStore = useKlineChartStore()
  const marketStore = useMarketStore()

  function bindKlineRealtime(): void {
    bindKlineRealtimeListener(klineChartStore, marketStore)
  }

  function setKlines(bars: KlineBar[]): void {
    replaceKlinesInStore(klineChartStore, bars)
  }

  function applyKlineBar(bar: KlineBar): void {
    upsertKlineBarInStore(klineChartStore, bar)
  }

  async function fetchKlines(symbol?: string, interval?: KlineInterval): Promise<void> {
    const targetSymbol = (symbol ?? marketStore.activeSymbol).toUpperCase()
    const targetInterval = interval ?? klineChartStore.activeInterval

    try {
      const bars = await marketApi.fetchKlines(targetSymbol, targetInterval, KLINE_FETCH_LIMIT)

      replaceKlinesInStore(klineChartStore, bars)
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.NETWORK_ERROR')

      pushToast('error', message)
    }
  }

  async function changeKlineInterval(interval: KlineInterval): Promise<void> {
    klineChartStore.activeInterval = interval
    await fetchKlines(marketStore.activeSymbol, interval)
  }

  return {
    bindKlineRealtime,
    setKlines,
    applyKlineBar,
    fetchKlines,
    changeKlineInterval,
    setHoveredKlineBar: (bar: KlineBar | null): void => {
      klineChartStore.hoveredKlineBar = bar
    },
    setActiveChartMode: (mode: MarketChartMode): void => {
      klineChartStore.activeChartMode = mode
    },
    handleModeTabChange: (mode: string): void => {
      klineChartStore.activeChartMode = mode as MarketChartMode
    },
    toggleKlineIndicator: (key: keyof MaVisibilityState): void => {
      klineChartStore.maVisibility[key] = !klineChartStore.maVisibility[key]
    },
  }
}
