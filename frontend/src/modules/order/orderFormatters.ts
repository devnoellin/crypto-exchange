import type { OrderRecord } from './order.types'

type TranslatorFn = (key: string) => string

export function splitOrderSymbol(symbol: string): { baseAsset: string; quoteAsset: string } {
  const [baseAsset = symbol, quoteAsset = 'USDT'] = symbol.split('_')

  return { baseAsset, quoteAsset }
}

export function formatOrderTypeLabel(type: OrderRecord['type'], translate: TranslatorFn): string {
  if (type === 'Limit') {
    return translate('trade.limit')
  }
  if (type === 'StopLimit') {
    return translate('trade.stopLimit')
  }

  return translate('trade.market')
}

export function formatOrderTriggerLabel(row: OrderRecord): string {
  if (!row.stopPrice) {
    return '--'
  }
  const symbol = row.triggerDirection === 'Above' ? '≥' : '≤'

  return `${symbol} ${row.stopPrice.toLocaleString('en-US', { minimumFractionDigits: 2 })}`
}
