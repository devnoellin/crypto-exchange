import type { OrderBookLevel, OrderBookSnapshot } from '../orderBook.types'

export interface DepthPoint {
  x: number
  y: number
  price: number
  total: number
  side: 'bid' | 'ask'
}

export interface DepthChartGeometry {
  bidPoints: DepthPoint[]
  askPoints: DepthPoint[]
  allPoints: DepthPoint[]
  bidLinePath: string
  bidAreaPath: string
  askLinePath: string
  askAreaPath: string
  midPrice: number
  midX: number
  minPrice: number
  maxPrice: number
  maxTotal: number
  baseY: number
}

export const DEPTH_SVG_WIDTH = 640
export const DEPTH_SVG_HEIGHT = 310
export const DEPTH_PAD_LEFT = 14
export const DEPTH_PAD_RIGHT = 14
export const DEPTH_PAD_TOP = 18
export const DEPTH_PAD_BOTTOM = 26

const MAX_DEPTH_LEVELS = 15
const MIN_SPAN_EPSILON = 0.0001

function buildStepPath(points: DepthPoint[]): string {
  if (points.length === 0) {
    return ''
  }

  const first = points[0]!
  let path = `M ${first.x.toFixed(1)} ${first.y.toFixed(1)}`

  for (let index = 1; index < points.length; index++) {
    const prev = points[index - 1]!
    const curr = points[index]!

    path += ` L ${curr.x.toFixed(1)} ${prev.y.toFixed(1)} L ${curr.x.toFixed(1)} ${curr.y.toFixed(1)}`
  }

  return path
}

function buildAreaPath(
  linePath: string,
  points: DepthPoint[],
  baseY: number,
  fallbackX: number,
): string {
  const lastX = points[points.length - 1]?.x ?? fallbackX
  const firstX = points[0]?.x ?? fallbackX

  return `${linePath} L ${lastX} ${baseY} L ${firstX} ${baseY} Z`
}

function mapLevelsToPoints(
  levels: OrderBookLevel[],
  side: 'bid' | 'ask',
  mapX: (price: number) => number,
  mapY: (total: number) => number,
): DepthPoint[] {
  return levels.map((level) => ({
    x: mapX(level.price),
    y: mapY(level.total),
    price: level.price,
    total: level.total,
    side,
  }))
}

export function computeDepthChartGeometry(
  orderBook: OrderBookSnapshot | null,
): DepthChartGeometry | null {
  if (!orderBook) {
    return null
  }

  const bids = orderBook.bids.slice(0, MAX_DEPTH_LEVELS).reverse()
  const asks = orderBook.asks.slice(0, MAX_DEPTH_LEVELS)

  if (bids.length === 0 || asks.length === 0) {
    return null
  }

  const minPrice = bids[0]!.price
  const maxPrice = asks[asks.length - 1]!.price
  const priceSpan = Math.max(maxPrice - minPrice, MIN_SPAN_EPSILON)
  const maxTotal = Math.max(bids[0]!.total, asks[asks.length - 1]!.total, MIN_SPAN_EPSILON)

  const plotWidth = DEPTH_SVG_WIDTH - DEPTH_PAD_LEFT - DEPTH_PAD_RIGHT
  const plotHeight = DEPTH_SVG_HEIGHT - DEPTH_PAD_TOP - DEPTH_PAD_BOTTOM
  const baseY = DEPTH_SVG_HEIGHT - DEPTH_PAD_BOTTOM
  const mapX = (price: number): number =>
    DEPTH_PAD_LEFT + ((price - minPrice) / priceSpan) * plotWidth
  const mapY = (total: number): number => baseY - (total / maxTotal) * plotHeight

  const bidPoints = mapLevelsToPoints(bids, 'bid', mapX, mapY)
  const askPoints = mapLevelsToPoints(asks, 'ask', mapX, mapY)
  const bidLinePath = buildStepPath(bidPoints)
  const askLinePath = buildStepPath(askPoints)
  const midPrice = orderBook.lastPrice || (minPrice + maxPrice) / 2

  return {
    bidPoints,
    askPoints,
    allPoints: [...bidPoints, ...askPoints],
    bidLinePath,
    bidAreaPath: buildAreaPath(bidLinePath, bidPoints, baseY, DEPTH_PAD_LEFT),
    askLinePath,
    askAreaPath: buildAreaPath(askLinePath, askPoints, baseY, DEPTH_SVG_WIDTH),
    midPrice,
    midX: mapX(midPrice),
    minPrice,
    maxPrice,
    maxTotal,
    baseY,
  }
}

export function findNearestDepthPoint(
  points: DepthPoint[],
  relativeX: number,
): DepthPoint | null {
  let nearest: DepthPoint | null = null
  let smallestDistance = Number.POSITIVE_INFINITY

  for (const point of points) {
    const distance = Math.abs(point.x - relativeX)

    if (distance < smallestDistance) {
      smallestDistance = distance
      nearest = point
    }
  }

  return nearest
}
