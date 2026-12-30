import type { KlineBar } from './klineChart.types'

const INDICATOR_DECIMAL_PLACES = 4
const DEFAULT_BOLL_PERIOD = 20
const DEFAULT_BOLL_STD_DEV = 2

export interface IndicatorPoint {
  time: number
  value: number
}

export interface BollingerBandPoint {
  time: number
  upper: number
  middle: number
  lower: number
}

export function calculateSimpleMovingAverage(
  bars: KlineBar[],
  period: number,
): IndicatorPoint[] {
  if (period <= 0 || bars.length < period) {
    return []
  }

  const points: IndicatorPoint[] = []
  let rollingSum = 0

  for (let index = 0; index < bars.length; index++) {
    const bar = bars[index]

    if (!bar) {
      continue
    }

    rollingSum += bar.close
    if (index >= period) {
      const expired = bars[index - period]

      if (expired) {
        rollingSum -= expired.close
      }
    }

    if (index >= period - 1) {
      points.push({
        time: bar.time,
        value: Number((rollingSum / period).toFixed(INDICATOR_DECIMAL_PLACES)),
      })
    }
  }

  return points
}

export function calculateExponentialMovingAverage(
  bars: KlineBar[],
  period: number,
): IndicatorPoint[] {
  if (period <= 0 || bars.length < period) {
    return []
  }

  const smoothing = 2 / (period + 1)
  let seedSum = 0

  for (let index = 0; index < period; index++) {
    seedSum += bars[index]?.close ?? 0
  }

  let previousEma = seedSum / period
  const points: IndicatorPoint[] = [
    {
      time: bars[period - 1]!.time,
      value: Number(previousEma.toFixed(INDICATOR_DECIMAL_PLACES)),
    },
  ]

  for (let index = period; index < bars.length; index++) {
    const bar = bars[index]

    if (!bar) {
      continue
    }

    previousEma = (bar.close - previousEma) * smoothing + previousEma
    points.push({
      time: bar.time,
      value: Number(previousEma.toFixed(INDICATOR_DECIMAL_PLACES)),
    })
  }

  return points
}

export function calculateBollingerBands(
  bars: KlineBar[],
  period = DEFAULT_BOLL_PERIOD,
  stdDevMultiplier = DEFAULT_BOLL_STD_DEV,
): BollingerBandPoint[] {
  if (period <= 1 || bars.length < period) {
    return []
  }

  const result: BollingerBandPoint[] = []

  for (let index = period - 1; index < bars.length; index++) {
    const windowSlice = bars.slice(index - period + 1, index + 1)
    const mean = windowSlice.reduce((sum, item) => sum + item.close, 0) / period
    const variance =
      windowSlice.reduce((sum, item) => sum + (item.close - mean) ** 2, 0) / period
    const stdDev = Math.sqrt(variance)

    const currentBar = bars[index]!

    result.push({
      time: currentBar.time,
      upper: Number((mean + stdDevMultiplier * stdDev).toFixed(INDICATOR_DECIMAL_PLACES)),
      middle: Number(mean.toFixed(INDICATOR_DECIMAL_PLACES)),
      lower: Number((mean - stdDevMultiplier * stdDev).toFixed(INDICATOR_DECIMAL_PLACES)),
    })
  }

  return result
}
