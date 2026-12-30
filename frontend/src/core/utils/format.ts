export const DEFAULT_PRICE_PRECISION = 2
const DEFAULT_QUANTITY_PRECISION = 4
const BILLION_THRESHOLD = 1_000_000_000
const MILLION_THRESHOLD = 1_000_000
const THOUSAND_THRESHOLD = 1_000
const CLIENT_ORDER_ID_RADIX = 36
const CLIENT_ORDER_ID_SLICE_START = 2
const CLIENT_ORDER_ID_SLICE_END = 12

export function formatNumber(value: number, decimals = 2): string {
  if (!Number.isFinite(value)) {
    return '0'
  }

  return value.toLocaleString('en-US', {
    minimumFractionDigits: decimals,
    maximumFractionDigits: decimals,
  })
}

export function formatPrice(value: number, precision = 2): string {
  return formatNumber(value, precision)
}

export function formatQuantity(value: number, precision = DEFAULT_QUANTITY_PRECISION): string {
  return formatNumber(value, precision)
}

export function formatSignedPercent(value: number): string {
  if (!Number.isFinite(value)) {
    return '0.00%'
  }

  const prefix = value > 0 ? '+' : ''

  return `${prefix}${value.toFixed(2)}%`
}

export function formatCompactVolume(value: number): string {
  if (!Number.isFinite(value)) {
    return '0'
  }

  if (value >= BILLION_THRESHOLD) {
    return `${(value / BILLION_THRESHOLD).toFixed(2)}B`
  }

  if (value >= MILLION_THRESHOLD) {
    return `${(value / MILLION_THRESHOLD).toFixed(2)}M`
  }

  if (value >= THOUSAND_THRESHOLD) {
    return `${(value / THOUSAND_THRESHOLD).toFixed(2)}K`
  }

  return value.toFixed(2)
}

export function formatTimeOnly(isoTimestamp: string): string {
  const date = new Date(isoTimestamp)

  if (Number.isNaN(date.getTime())) {
    return '--:--:--'
  }

  return date.toLocaleTimeString('en-GB', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
    hour12: false,
  })
}

export function formatDateTime(isoTimestamp: string): string {
  const date = new Date(isoTimestamp)

  if (Number.isNaN(date.getTime())) {
    return '--'
  }

  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  const time = formatTimeOnly(isoTimestamp)

  return `${year}-${month}-${day} ${time}`
}

export function generateClientOrderId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `vx-${crypto.randomUUID()}`
  }

  const randomPart = Math.random()
    .toString(CLIENT_ORDER_ID_RADIX)
    .slice(CLIENT_ORDER_ID_SLICE_START, CLIENT_ORDER_ID_SLICE_END)

  return `vx-${Date.now()}-${randomPart}`
}
