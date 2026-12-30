import { nextTick, onMounted, onUnmounted, watch, type Ref } from 'vue'
import {
  createChart,
  type IChartApi,
  type ISeriesApi,
  type UTCTimestamp,
} from 'lightweight-charts'
import {
  BOLL_LINE_STYLE,
  BOLL_PERIOD,
  BOLL_STD_DEV_MULTIPLIER,
  CANDLE_SERIES_OPTIONS,
  EMA_LONG_PERIOD,
  EMA_SHORT_PERIOD,
  INDICATOR_LINE_COLORS,
  LINE_SERIES_DEFAULTS,
  MA_LONG_PERIOD,
  MA_MEDIUM_PERIOD,
  MA_SHORT_PERIOD,
  VOLUME_BAR_COLORS,
  VOLUME_TOP_MARGIN,
  buildKlineChartOptions,
} from './klineChartConfig'
import {
  calculateBollingerBands,
  calculateExponentialMovingAverage,
  calculateSimpleMovingAverage,
} from './klineIndicators'
import type { KlineBar, MaVisibilityState } from './klineChart.types'
import { useKlineChartAction } from './useKlineChartAction'
import { useKlineChartStore } from './useKlineChartStore'

interface ChartSeriesBundle {
  chart: IChartApi
  candle: ISeriesApi<'Candlestick'>
  volume: ISeriesApi<'Histogram'>
  ma7: ISeriesApi<'Line'>
  ma25: ISeriesApi<'Line'>
  ma99: ISeriesApi<'Line'>
  ema12: ISeriesApi<'Line'>
  ema26: ISeriesApi<'Line'>
  bollUpper: ISeriesApi<'Line'>
  bollLower: ISeriesApi<'Line'>
}

function createChartSeriesBundle(container: HTMLElement): ChartSeriesBundle {
  const chart = createChart(
    container,
    buildKlineChartOptions(container.clientWidth, container.clientHeight),
  )
  const candle = chart.addCandlestickSeries(CANDLE_SERIES_OPTIONS)
  const volume = chart.addHistogramSeries({ priceFormat: { type: 'volume' }, priceScaleId: '' })

  volume.priceScale().applyOptions({ scaleMargins: { top: VOLUME_TOP_MARGIN, bottom: 0 } })

  return {
    chart,
    candle,
    volume,
    ma7: chart.addLineSeries({ ...LINE_SERIES_DEFAULTS, color: INDICATOR_LINE_COLORS.ma7 }),
    ma25: chart.addLineSeries({ ...LINE_SERIES_DEFAULTS, color: INDICATOR_LINE_COLORS.ma25 }),
    ma99: chart.addLineSeries({ ...LINE_SERIES_DEFAULTS, color: INDICATOR_LINE_COLORS.ma99 }),
    ema12: chart.addLineSeries({ ...LINE_SERIES_DEFAULTS, color: INDICATOR_LINE_COLORS.ema12 }),
    ema26: chart.addLineSeries({ ...LINE_SERIES_DEFAULTS, color: INDICATOR_LINE_COLORS.ema26 }),
    bollUpper: chart.addLineSeries({
      ...LINE_SERIES_DEFAULTS,
      color: INDICATOR_LINE_COLORS.boll,
      lineStyle: BOLL_LINE_STYLE,
    }),
    bollLower: chart.addLineSeries({
      ...LINE_SERIES_DEFAULTS,
      color: INDICATOR_LINE_COLORS.boll,
      lineStyle: BOLL_LINE_STYLE,
    }),
  }
}

function toTimestampPoints(points: { time: number; value: number }[]) {
  return points.map((point) => ({ time: point.time as UTCTimestamp, value: point.value }))
}

function applyIndicatorSeries(
  bundle: ChartSeriesBundle,
  bars: KlineBar[],
  maVisibility: MaVisibilityState,
): void {
  bundle.ma7.setData(
    maVisibility.ma7 ? toTimestampPoints(calculateSimpleMovingAverage(bars, MA_SHORT_PERIOD)) : [],
  )
  bundle.ma25.setData(
    maVisibility.ma25 ? toTimestampPoints(calculateSimpleMovingAverage(bars, MA_MEDIUM_PERIOD)) : [],
  )
  bundle.ma99.setData(
    maVisibility.ma99 ? toTimestampPoints(calculateSimpleMovingAverage(bars, MA_LONG_PERIOD)) : [],
  )

  if (maVisibility.ema) {
    bundle.ema12.setData(toTimestampPoints(calculateExponentialMovingAverage(bars, EMA_SHORT_PERIOD)))
    bundle.ema26.setData(toTimestampPoints(calculateExponentialMovingAverage(bars, EMA_LONG_PERIOD)))
  } else {
    bundle.ema12.setData([])
    bundle.ema26.setData([])
  }

  if (maVisibility.boll) {
    const bands = calculateBollingerBands(bars, BOLL_PERIOD, BOLL_STD_DEV_MULTIPLIER)

    bundle.bollUpper.setData(bands.map((item) => ({ time: item.time as UTCTimestamp, value: item.upper })))
    bundle.bollLower.setData(bands.map((item) => ({ time: item.time as UTCTimestamp, value: item.lower })))
  } else {
    bundle.bollUpper.setData([])
    bundle.bollLower.setData([])
  }
}

function toCandlePoint(bar: KlineBar) {
  return {
    time: bar.time as UTCTimestamp,
    open: bar.open,
    high: bar.high,
    low: bar.low,
    close: bar.close,
  }
}

function toVolumePoint(bar: KlineBar) {
  return {
    time: bar.time as UTCTimestamp,
    value: bar.volume,
    color: bar.close >= bar.open ? VOLUME_BAR_COLORS.up : VOLUME_BAR_COLORS.down,
  }
}

interface KlineChartRenderer {
  initChart: () => void
  destroyChart: () => void
  syncMovingAverageSeries: (bars: KlineBar[]) => void
  renderAllBars: (bars: KlineBar[]) => void
  updateSingleBar: (bar: KlineBar) => void
}

function createKlineChartRenderer(
  chartContainerRef: Ref<HTMLElement | null>,
  maVisibility: MaVisibilityState,
  getBars: () => KlineBar[],
  onHoverBar: (bar: KlineBar | null) => void,
): KlineChartRenderer {
  let bundle: ChartSeriesBundle | null = null
  let resizeObserver: ResizeObserver | null = null

  function initChart(): void {
    const container = chartContainerRef.value

    if (!container || bundle) {
      return
    }

    bundle = createChartSeriesBundle(container)
    bundle.chart.subscribeCrosshairMove((param) => {
      if (!param.time) {
        onHoverBar(null)

        return
      }
      const matched = getBars().find((bar) => bar.time === Number(param.time))

      onHoverBar(matched ?? null)
    })

    resizeObserver = new ResizeObserver((entries) => {
      const rect = entries[0]?.contentRect

      if (rect && bundle && rect.width > 0 && rect.height > 0) {
        bundle.chart.applyOptions({ width: rect.width, height: rect.height })
      }
    })
    resizeObserver.observe(container)
  }

  function destroyChart(): void {
    resizeObserver?.disconnect()
    resizeObserver = null
    bundle?.chart.remove()
    bundle = null
  }

  function syncMovingAverageSeries(bars: KlineBar[]): void {
    if (bundle) {
      applyIndicatorSeries(bundle, bars, maVisibility)
    }
  }

  function renderAllBars(bars: KlineBar[]): void {
    if (!bundle || bars.length === 0) {
      return
    }
    bundle.candle.setData(bars.map(toCandlePoint))
    bundle.volume.setData(bars.map(toVolumePoint))
    applyIndicatorSeries(bundle, bars, maVisibility)
    bundle.chart.timeScale().fitContent()
  }

  function updateSingleBar(bar: KlineBar): void {
    if (!bundle) {
      return
    }
    bundle.candle.update(toCandlePoint(bar))
    bundle.volume.update(toVolumePoint(bar))
    applyIndicatorSeries(bundle, getBars(), maVisibility)
  }

  return { initChart, destroyChart, syncMovingAverageSeries, renderAllBars, updateSingleBar }
}

function bindKlineChartLifecycle(
  renderer: KlineChartRenderer,
  klineChartStore: ReturnType<typeof useKlineChartStore>,
): void {
  watch(
    () => klineChartStore.klines,
    (bars) => {
      renderer.renderAllBars(bars)
    },
  )

  watch(
    () => klineChartStore.latestKlineUpdate,
    (bar) => {
      if (bar && klineChartStore.activeChartMode === 'kline') {
        renderer.updateSingleBar(bar)
      }
    },
  )

  watch(
    () => [
      klineChartStore.maVisibility.ma7,
      klineChartStore.maVisibility.ma25,
      klineChartStore.maVisibility.ma99,
      klineChartStore.maVisibility.ema,
      klineChartStore.maVisibility.boll,
    ],
    () => {
      renderer.syncMovingAverageSeries(klineChartStore.klines)
    },
  )

  watch(
    () => klineChartStore.activeChartMode,
    async (nextMode) => {
      if (nextMode === 'depth') {
        renderer.destroyChart()

        return
      }

      await nextTick()
      renderer.initChart()
      renderer.renderAllBars(klineChartStore.klines)
    },
  )

  onMounted(() => {
    renderer.initChart()
    if (klineChartStore.klines.length > 0) {
      renderer.renderAllBars(klineChartStore.klines)
    }
  })

  onUnmounted(() => {
    renderer.destroyChart()
  })
}

/**
 * 封裝 Lightweight Charts 的生命週期、指標線繪製、資料同步與容器 RWD 尺寸調整，維持 KlineChartView 精簡。
 */
export function useKlineChart(chartContainerRef: Ref<HTMLElement | null>): void {
  const klineChartStore = useKlineChartStore()
  const klineChartAction = useKlineChartAction()

  const renderer = createKlineChartRenderer(
    chartContainerRef,
    klineChartStore.maVisibility,
    () => klineChartStore.klines,
    (bar) => {
      klineChartAction.setHoveredKlineBar(bar)
    },
  )

  bindKlineChartLifecycle(renderer, klineChartStore)
}
