import type { AssetPositionPnl, EquityPoint } from './analytics.types'

export const DONUT_COLORS = ['#4A7EC7', '#479A74', '#C9A14A', '#C45B59', '#7C93C3', '#566987']
export const DEFAULT_DONUT_FALLBACK_COLOR = '#3B82F6'
export const DONUT_RADIUS = 56
export const EQUITY_SVG_WIDTH = 520
export const EQUITY_SVG_HEIGHT = 180
export const EQUITY_PAD_X = 24
export const EQUITY_PAD_Y = 20
export const EQUITY_MIN_SCALE = 0.995
export const EQUITY_MAX_SCALE = 1.005

export interface DonutSegment {
  asset: string
  percent: number
  color: string
  dashArray: string
  dashOffset: number
}

export interface EquityCurveCoord {
  x: number
  y: number
  label: string
  value: number
}

export interface EquityCurveGeometry {
  width: number
  height: number
  coords: EquityCurveCoord[]
  linePath: string
  areaPath: string
}

export function computeDonutSegments(positions: AssetPositionPnl[]): DonutSegment[] {
  const circumference = 2 * Math.PI * DONUT_RADIUS
  let cumulativePercent = 0

  return positions
    .filter((item) => item.allocationPercent > 0)
    .map((item, index) => {
      const dashLength = (item.allocationPercent / 100) * circumference
      const dashOffset = -((cumulativePercent / 100) * circumference)

      cumulativePercent += item.allocationPercent

      return {
        asset: item.asset,
        percent: item.allocationPercent,
        color: DONUT_COLORS[index % DONUT_COLORS.length] ?? DEFAULT_DONUT_FALLBACK_COLOR,
        dashArray: `${dashLength} ${circumference}`,
        dashOffset,
      }
    })
}

export function computeEquityCurveGeometry(
  points: EquityPoint[],
): EquityCurveGeometry | null {
  if (points.length === 0) {
    return null
  }

  const values = points.map((point) => point.equityUsdt)
  const minEquity = Math.min(...values) * EQUITY_MIN_SCALE
  const maxEquity = Math.max(...values) * EQUITY_MAX_SCALE
  const span = Math.max(maxEquity - minEquity, 1)

  const coords: EquityCurveCoord[] = points.map((point, index) => {
    const x =
      EQUITY_PAD_X + (index / Math.max(points.length - 1, 1)) * (EQUITY_SVG_WIDTH - EQUITY_PAD_X * 2)
    const y =
      EQUITY_SVG_HEIGHT -
      EQUITY_PAD_Y -
      ((point.equityUsdt - minEquity) / span) * (EQUITY_SVG_HEIGHT - EQUITY_PAD_Y * 2)

    return { x, y, label: point.label, value: point.equityUsdt }
  })

  const linePath = coords
    .map((coord, idx) => `${idx === 0 ? 'M' : 'L'} ${coord.x.toFixed(1)} ${coord.y.toFixed(1)}`)
    .join(' ')
  const last = coords[coords.length - 1]!
  const first = coords[0]!
  const baseLineY = EQUITY_SVG_HEIGHT - EQUITY_PAD_Y
  const areaPath = `${linePath} L ${last.x.toFixed(1)} ${baseLineY} L ${first.x.toFixed(1)} ${baseLineY} Z`

  return {
    width: EQUITY_SVG_WIDTH,
    height: EQUITY_SVG_HEIGHT,
    coords,
    linePath,
    areaPath,
  }
}
