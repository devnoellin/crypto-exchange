import type { DropdownOption } from '@/components/select/UiDropdown.vue'
import { formatPrice } from '@/core/utils/format'
import type { TickerItem } from './market.types'

export interface SymbolDropdownOption {
  value: string
  label: string
}

export type MarketPriceDirection = 'up' | 'down' | 'flat'

export const FAVORITES_STORAGE_KEY = 'vertex_favorite_symbols'
export const DEFAULT_FAVORITE_SYMBOLS = ['BTC_USDT', 'ETH_USDT']
export const DEFAULT_PRICE_PRECISION = 2
export const DEFAULT_QUANTITY_PRECISION = 4

export const FALLBACK_SYMBOL_OPTIONS: SymbolDropdownOption[] = [
  { value: 'BTC_USDT', label: 'BTC/USDT' },
  { value: 'ETH_USDT', label: 'ETH/USDT' },
  { value: 'SOL_USDT', label: 'SOL/USDT' },
  { value: 'BNB_USDT', label: 'BNB/USDT' },
  { value: 'DOGE_USDT', label: 'DOGE/USDT' },
]

export function loadFavoriteSymbols(): string[] {
  if (typeof localStorage === 'undefined') {
    return [...DEFAULT_FAVORITE_SYMBOLS]
  }

  const raw = localStorage.getItem(FAVORITES_STORAGE_KEY)

  if (!raw) {
    return [...DEFAULT_FAVORITE_SYMBOLS]
  }

  try {
    const parsed = JSON.parse(raw)

    return Array.isArray(parsed)
      ? parsed.filter((item): item is string => typeof item === 'string')
      : []
  } catch {
    return [...DEFAULT_FAVORITE_SYMBOLS]
  }
}

export function saveFavoriteSymbols(symbols: string[]): void {
  if (typeof localStorage !== 'undefined') {
    localStorage.setItem(FAVORITES_STORAGE_KEY, JSON.stringify(symbols))
  }
}

export function buildSymbolOptions(tickers: TickerItem[]): SymbolDropdownOption[] {
  if (tickers.length === 0) {
    return FALLBACK_SYMBOL_OPTIONS
  }

  return tickers.map((ticker) => ({
    value: ticker.symbol,
    label: `${ticker.baseAsset}/${ticker.quoteAsset}`,
  }))
}

export function buildTickerPairDropdownOptions(tickers: TickerItem[]): DropdownOption[] {
  return tickers.map((ticker) => ({
    value: ticker.symbol,
    label: `${ticker.baseAsset}/${ticker.quoteAsset}`,
    description: `$${formatPrice(ticker.lastPrice, ticker.pricePrecision)}`,
  }))
}

export function filterMarketTickers(
  tickers: TickerItem[],
  searchQuery: string,
  isFavoritesOnly: boolean,
  favoriteSymbols: string[],
): TickerItem[] {
  const keyword = searchQuery.trim().toUpperCase()

  return tickers.filter((item) => {
    if (isFavoritesOnly && !favoriteSymbols.includes(item.symbol)) {
      return false
    }

    if (!keyword) {
      return true
    }

    return (
      item.symbol.includes(keyword) ||
      item.baseAsset.includes(keyword) ||
      item.quoteAsset.includes(keyword)
    )
  })
}

export function resolvePriceDirection(
  currentPrice: number,
  previousLastPrice: number,
): MarketPriceDirection {
  if (previousLastPrice === 0 || currentPrice === previousLastPrice) {
    return 'flat'
  }

  return currentPrice > previousLastPrice ? 'up' : 'down'
}

export function resolvePriceColorClass(
  direction: MarketPriceDirection,
  changePercent: number,
): string {
  if (direction === 'up') {
    return 'text-trade-buy'
  }

  if (direction === 'down') {
    return 'text-trade-sell'
  }

  return changePercent >= 0 ? 'text-trade-buy' : 'text-trade-sell'
}
