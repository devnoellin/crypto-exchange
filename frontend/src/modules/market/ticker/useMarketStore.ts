import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import type { DropdownOption } from '@/components/select/UiDropdown.vue'
import { DEFAULT_SYMBOL } from '@/core/config/appConfig'
import {
  DEFAULT_FAVORITE_SYMBOLS,
  DEFAULT_PRICE_PRECISION,
  DEFAULT_QUANTITY_PRECISION,
  buildSymbolOptions,
  buildTickerPairDropdownOptions,
  filterMarketTickers,
  resolvePriceColorClass,
  resolvePriceDirection,
  type MarketPriceDirection,
  type SymbolDropdownOption,
} from '../marketHelpers'
import type { MarketTradeItem, TickerItem } from '../market.types'

export type { SymbolDropdownOption }

export const useMarketStore = defineStore('marketTicker', () => {
  const activeSymbol = ref<string>(DEFAULT_SYMBOL)
  const tickers = ref<TickerItem[]>([])
  const recentTrades = ref<MarketTradeItem[]>([])
  const previousLastPrice = ref<number>(0)
  const priceFlashClass = ref('')
  const isLoadingMarket = ref(false)
  const searchQuery = ref('')
  const favoriteSymbols = ref<string[]>([...DEFAULT_FAVORITE_SYMBOLS])
  const isFavoritesOnly = ref(false)

  const activeTicker = computed<TickerItem | null>(
    () =>
      tickers.value.find((item) => item.symbol === activeSymbol.value) ?? tickers.value[0] ?? null,
  )
  const baseAsset = computed(() => activeTicker.value?.baseAsset ?? 'BTC')
  const quoteAsset = computed(() => activeTicker.value?.quoteAsset ?? 'USDT')
  const pricePrecision = computed(
    () => activeTicker.value?.pricePrecision ?? DEFAULT_PRICE_PRECISION,
  )
  const qtyPrecision = computed(
    () => activeTicker.value?.quantityPrecision ?? DEFAULT_QUANTITY_PRECISION,
  )
  const lastPrice = computed(() => activeTicker.value?.lastPrice ?? 0)
  const favoriteSymbolSet = computed(() => new Set(favoriteSymbols.value))
  const symbolOptions = computed<SymbolDropdownOption[]>(() => buildSymbolOptions(tickers.value))
  const tickerPairDropdownOptions = computed<DropdownOption[]>(() =>
    buildTickerPairDropdownOptions(tickers.value),
  )
  const filteredTickers = computed<TickerItem[]>(() =>
    filterMarketTickers(
      tickers.value,
      searchQuery.value,
      isFavoritesOnly.value,
      favoriteSymbols.value,
    ),
  )
  const priceDirection = computed<MarketPriceDirection>(() =>
    resolvePriceDirection(lastPrice.value, previousLastPrice.value),
  )
  const priceColorClass = computed(() =>
    resolvePriceColorClass(priceDirection.value, activeTicker.value?.priceChangePercent24h ?? 0),
  )
  const changeColorClass = computed(() =>
    (activeTicker.value?.priceChangePercent24h ?? 0) >= 0 ? 'text-trade-buy' : 'text-trade-sell',
  )

  return {
    activeSymbol,
    tickers,
    recentTrades,
    previousLastPrice,
    priceFlashClass,
    isLoadingMarket,
    searchQuery,
    favoriteSymbols,
    isFavoritesOnly,
    activeTicker,
    baseAsset,
    quoteAsset,
    pricePrecision,
    qtyPrecision,
    lastPrice,
    favoriteSymbolSet,
    symbolOptions,
    tickerPairDropdownOptions,
    filteredTickers,
    priceDirection,
    priceColorClass,
    changeColorClass,
  }
})
