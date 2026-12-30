import { ColorType, CrosshairMode, type DeepPartial, type ChartOptions } from 'lightweight-charts'

export const MA_SHORT_PERIOD = 7
export const MA_MEDIUM_PERIOD = 25
export const MA_LONG_PERIOD = 99
export const EMA_SHORT_PERIOD = 12
export const EMA_LONG_PERIOD = 26
export const BOLL_PERIOD = 20
export const BOLL_STD_DEV_MULTIPLIER = 2
export const DEFAULT_CHART_HEIGHT_PX = 344

const CHART_FONT_SIZE = 11

export const VOLUME_TOP_MARGIN = 0.8
export const BOLL_LINE_STYLE = 2

export const CANDLE_SERIES_OPTIONS = {
  upColor: '#47A378',
  downColor: '#CF6260',
  borderUpColor: '#47A378',
  borderDownColor: '#CF6260',
  wickUpColor: '#47A378',
  wickDownColor: '#CF6260',
} as const

export const LINE_SERIES_DEFAULTS = {
  lineWidth: 1 as const,
  priceLineVisible: false,
  lastValueVisible: false,
} as const

export const INDICATOR_LINE_COLORS = {
  ma7: '#7BA4E0',
  ma25: '#3B74CC',
  ma99: '#957DAD',
  ema12: '#8EAEDB',
  ema26: '#CFA242',
  boll: 'rgba(102, 157, 246, 0.72)',
} as const

export const VOLUME_BAR_COLORS = {
  up: 'rgba(71, 163, 120, 0.30)',
  down: 'rgba(207, 98, 96, 0.30)',
} as const

export function buildKlineChartOptions(width: number, height: number): DeepPartial<ChartOptions> {
  return {
    layout: {
      background: { type: ColorType.Solid, color: '#0A162E' },
      textColor: '#9FB3D1',
      fontFamily: "'JetBrains Mono', ui-monospace, monospace",
      fontSize: CHART_FONT_SIZE,
    },
    grid: {
      vertLines: { color: 'rgba(29, 58, 114, 0.42)' },
      horzLines: { color: 'rgba(29, 58, 114, 0.42)' },
    },
    crosshair: {
      mode: CrosshairMode.Normal,
      vertLine: { color: '#3B74CC', labelBackgroundColor: '#102145' },
      horzLine: { color: '#3B74CC', labelBackgroundColor: '#102145' },
    },
    rightPriceScale: {
      borderColor: '#1D3A72',
    },
    timeScale: {
      borderColor: '#1D3A72',
      timeVisible: true,
      secondsVisible: false,
    },
    width,
    height: height || DEFAULT_CHART_HEIGHT_PX,
  }
}
