import { computed, getCurrentInstance } from 'vue'
import { useRouter } from 'vue-router'
import { i18n } from '@/core/i18n'
import { filterMarketTickers } from '../marketHelpers'
import type { TickerItem } from '../market.types'
import { useMarketAction } from '../ticker/useMarketAction'
import { useMarketStore } from '../ticker/useMarketStore'
import { buildMarketsTableColumns } from './marketsTableColumns'
import { useMarketOverviewStore } from './useMarketOverviewStore'

const translateKey = (key: string): string => i18n.global.t(key)

export function useMarketOverviewAction() {
  const router = getCurrentInstance() ? useRouter() : null
  const overviewStore = useMarketOverviewStore()
  const marketStore = useMarketStore()
  const marketAction = useMarketAction()

  const filteredTickers = computed<TickerItem[]>(() =>
    filterMarketTickers(
      marketStore.tickers,
      overviewStore.searchQuery,
      overviewStore.isFavoritesOnly,
      marketStore.favoriteSymbols,
    ),
  )

  function navigateToTickerTrade(ticker: TickerItem): void {
    if (router) {
      void router.push(`/trade/${ticker.symbol}`)
    }
  }

  const marketColumns = computed(() =>
    buildMarketsTableColumns(translateKey, navigateToTickerTrade),
  )

  function initializeOverview(): void {
    marketAction.bindMarketRealtime()
    void marketAction.fetchTickers()
  }

  function setSearchQuery(query: string): void {
    overviewStore.searchQuery = query
  }

  function handleSearchInput(event: Event): void {
    const target = event.target as HTMLInputElement

    overviewStore.searchQuery = target.value
  }

  function setFavoritesOnly(isOnly: boolean): void {
    overviewStore.isFavoritesOnly = isOnly
  }

  return {
    filteredTickers,
    marketColumns,
    initializeOverview,
    setSearchQuery,
    handleSearchInput,
    setFavoritesOnly,
    navigateToTickerTrade,
  }
}
