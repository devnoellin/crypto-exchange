import { getCurrentInstance, watch } from 'vue'
import { useRouter, type Router } from 'vue-router'
import { marketApi } from '@/api/marketApi'
import { i18n } from '@/core/i18n'
import { onRealtimeEvent, subscribeSymbolChannel } from '@/core/realtime/realtimeClient'
import { pushToast } from '@/core/toast/toastService'
import { formatPrice } from '@/core/utils/format'
import { loadFavoriteSymbols, saveFavoriteSymbols } from '../marketHelpers'
import type { MarketTradeItem, TickerItem } from '../market.types'
import { useMarketStore } from './useMarketStore'

const RECENT_TRADES_FETCH_LIMIT = 40
const PRICE_FLASH_DURATION_MS = 560
const MAX_RECENT_TRADES = 50

let isMarketRealtimeBound = false
let priceFlashTimerId: number | null = null

function schedulePriceFlash(
  marketStore: ReturnType<typeof useMarketStore>,
  nextPrice: number,
  prevPrice: number,
): void {
  if (prevPrice <= 0 || nextPrice === prevPrice) {
    return
  }

  marketStore.priceFlashClass = nextPrice > prevPrice ? 'price-flash-up' : 'price-flash-down'
  if (typeof window === 'undefined') {
    return
  }

  if (priceFlashTimerId !== null) {
    window.clearTimeout(priceFlashTimerId)
  }

  priceFlashTimerId = window.setTimeout(() => {
    marketStore.priceFlashClass = ''
    priceFlashTimerId = null
  }, PRICE_FLASH_DURATION_MS)
}

function syncActiveTickerPriceFlash(
  marketStore: ReturnType<typeof useMarketStore>,
  previous: TickerItem | undefined,
  updated: TickerItem,
): void {
  if (!previous || updated.symbol !== marketStore.activeSymbol) {
    return
  }

  if (previous.lastPrice > 0 && updated.lastPrice !== previous.lastPrice) {
    marketStore.previousLastPrice = previous.lastPrice
    schedulePriceFlash(marketStore, updated.lastPrice, previous.lastPrice)
  }
}

function upsertTickerInStore(
  marketStore: ReturnType<typeof useMarketStore>,
  updated: TickerItem,
): void {
  const index = marketStore.tickers.findIndex((item) => item.symbol === updated.symbol)

  if (index >= 0) {
    syncActiveTickerPriceFlash(marketStore, marketStore.tickers[index], updated)
    marketStore.tickers.splice(index, 1, updated)
  } else {
    marketStore.tickers.push(updated)
  }
}

function prependTradeInStore(
  marketStore: ReturnType<typeof useMarketStore>,
  trade: MarketTradeItem,
): void {
  if (trade.symbol !== marketStore.activeSymbol) {
    return
  }

  marketStore.recentTrades.unshift(trade)
  if (marketStore.recentTrades.length > MAX_RECENT_TRADES) {
    marketStore.recentTrades.pop()
  }
}

function toggleFavoriteInStore(
  marketStore: ReturnType<typeof useMarketStore>,
  symbol: string,
): void {
  const normalized = symbol.toUpperCase()
  const index = marketStore.favoriteSymbols.indexOf(normalized)

  if (index >= 0) {
    marketStore.favoriteSymbols.splice(index, 1)
  } else {
    marketStore.favoriteSymbols.push(normalized)
  }

  saveFavoriteSymbols(marketStore.favoriteSymbols)
}

function bindMarketRealtimeListeners(marketStore: ReturnType<typeof useMarketStore>): void {
  if (isMarketRealtimeBound) {
    return
  }

  isMarketRealtimeBound = true

  onRealtimeEvent<TickerItem>('TickerUpdated', (ticker) => {
    upsertTickerInStore(marketStore, ticker)
  })

  onRealtimeEvent<MarketTradeItem>('TradeExecuted', (trade) => {
    prependTradeInStore(marketStore, trade)
  })
}

function createMarketUiActions(
  marketStore: ReturnType<typeof useMarketStore>,
  router: Router | null,
) {
  return {
    setTickers: (items: TickerItem[]): void => {
      marketStore.tickers = items
    },
    setMarketSearchQuery: (query: string): void => {
      marketStore.searchQuery = query
    },
    handleSearchInput: (event: Event): void => {
      const target = event.target as HTMLInputElement

      marketStore.searchQuery = target.value
    },
    setFavoritesOnly: (isOnly: boolean): void => {
      marketStore.isFavoritesOnly = isOnly
    },
    isFavoriteSymbol: (symbol: string): boolean =>
      marketStore.favoriteSymbolSet.has(symbol.toUpperCase()),
    toggleFavoriteSymbol: (symbol: string): void => {
      toggleFavoriteInStore(marketStore, symbol)
    },
    handleToggleFavoriteClick: (symbol: string, event: MouseEvent): void => {
      event.stopPropagation()
      toggleFavoriteInStore(marketStore, symbol)
    },
    navigateToSymbolTrade: (symbol: string): void => {
      if (router) {
        void router.push(`/trade/${symbol}`)
      }
    },
    navigateToTickerTrade: (ticker: TickerItem): void => {
      if (router) {
        void router.push(`/trade/${ticker.symbol}`)
      }
    },
  }
}

function bindMarketDocumentTitleSync(marketStore: ReturnType<typeof useMarketStore>): void {
  watch(
    [() => marketStore.lastPrice, () => marketStore.activeTicker],
    ([nextPrice, activeTicker]) => {
      if (activeTicker && nextPrice > 0) {
        const formatted = formatPrice(nextPrice, marketStore.pricePrecision)

        document.title = `${formatted} | ${activeTicker.baseAsset}/${activeTicker.quoteAsset} | VERTEX`
      }
    },
    { immediate: true },
  )
}

function resetMarketDocumentTitle(): void {
  document.title = i18n.global.t('common.documentTitle')
}

export function useMarketAction() {
  const router = getCurrentInstance() ? useRouter() : null
  const marketStore = useMarketStore()
  const uiActions = createMarketUiActions(marketStore, router)

  function hydrateFavorites(): void {
    marketStore.favoriteSymbols = loadFavoriteSymbols()
  }

  function bindMarketRealtime(): void {
    bindMarketRealtimeListeners(marketStore)
  }

  async function fetchTickers(): Promise<void> {
    try {
      const items = await marketApi.fetchTickers()

      marketStore.tickers = items
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.NETWORK_ERROR')

      pushToast('error', message)
    }
  }

  async function loadSymbolMarket(symbol: string): Promise<void> {
    const normalizedSymbol = symbol.toUpperCase()

    marketStore.activeSymbol = normalizedSymbol
    marketStore.previousLastPrice = 0
    marketStore.priceFlashClass = ''
    marketStore.isLoadingMarket = true

    try {
      const [tickers, trades] = await Promise.all([
        marketApi.fetchTickers(),
        marketApi.fetchRecentTrades(normalizedSymbol, RECENT_TRADES_FETCH_LIMIT),
      ])

      marketStore.tickers = tickers
      marketStore.recentTrades = trades

      await subscribeSymbolChannel(normalizedSymbol)
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.NETWORK_ERROR')

      pushToast('error', message)
    } finally {
      marketStore.isLoadingMarket = false
    }
  }

  return {
    hydrateFavorites,
    bindMarketRealtime,
    bindDocumentTitleSync: (): void => bindMarketDocumentTitleSync(marketStore),
    resetDocumentTitle: resetMarketDocumentTitle,
    fetchTickers,
    loadSymbolMarket,
    ...uiActions,
  }
}
