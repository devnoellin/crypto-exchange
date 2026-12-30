import { computed, watch } from 'vue'
import { marketApi } from '@/api/marketApi'
import type { DropdownOption } from '@/components/select/UiDropdown.vue'
import { ORDERBOOK_DEPTH } from '@/core/config/appConfig'
import { i18n } from '@/core/i18n'
import { onRealtimeEvent } from '@/core/realtime/realtimeClient'
import { pushToast } from '@/core/toast/toastService'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import type { OrderBookDisplayMode, OrderBookSnapshot } from '../orderBook.types'
import {
  SINGLE_SIDE_LEVEL_COUNT,
  SPLIT_LEVEL_COUNT,
  aggregateOrderBookLevels,
  computeBidAskRatio,
  computeMaxDepthTotal,
  computeTickSizeOptions,
} from '../orderBookUtils'
import { useOrderBookStore } from './useOrderBookStore'

let isOrderBookRealtimeBound = false
let pendingOrderBookSnapshot: OrderBookSnapshot | null = null
let orderBookFrameId: number | null = null

function bindOrderBookRealtimeListener(
  orderBookStore: ReturnType<typeof useOrderBookStore>,
  marketStore: ReturnType<typeof useMarketStore>,
): void {
  if (isOrderBookRealtimeBound) {
    return
  }

  isOrderBookRealtimeBound = true

  function flushOrderBookFrame(): void {
    orderBookFrameId = null
    if (!pendingOrderBookSnapshot) {
      return
    }

    const latest = pendingOrderBookSnapshot

    pendingOrderBookSnapshot = null
    if (latest.symbol === marketStore.activeSymbol) {
      orderBookStore.orderBook = latest
    }
  }

  // 使用 requestAnimationFrame 合併高頻盤口更新，維持 60fps 絲滑不掉幀
  onRealtimeEvent<OrderBookSnapshot>('OrderBookUpdated', (snapshot) => {
    if (snapshot.symbol !== marketStore.activeSymbol) {
      return
    }

    pendingOrderBookSnapshot = snapshot
    if (orderBookFrameId === null) {
      orderBookFrameId = window.requestAnimationFrame(flushOrderBookFrame)
    }
  })
}

function createOrderBookDerivedGetters(
  orderBookStore: ReturnType<typeof useOrderBookStore>,
  marketStore: ReturnType<typeof useMarketStore>,
) {
  const tickSizeOptions = computed<DropdownOption[]>(() =>
    computeTickSizeOptions(marketStore.pricePrecision),
  )

  const orderBookDisplayDecimals = computed(() => {
    const parts = orderBookStore.selectedTickSize.split('.')

    return parts[1]?.length ?? 0
  })

  const displayAsks = computed(() => {
    const aggregated = aggregateOrderBookLevels(
      orderBookStore.orderBook?.asks ?? [],
      Number(orderBookStore.selectedTickSize),
      'ask',
      orderBookDisplayDecimals.value,
    )
    const count =
      orderBookStore.orderBookDisplayMode === 'asks' ? SINGLE_SIDE_LEVEL_COUNT : SPLIT_LEVEL_COUNT

    return aggregated.slice(0, count).reverse()
  })

  const displayBids = computed(() => {
    const aggregated = aggregateOrderBookLevels(
      orderBookStore.orderBook?.bids ?? [],
      Number(orderBookStore.selectedTickSize),
      'bid',
      orderBookDisplayDecimals.value,
    )
    const count =
      orderBookStore.orderBookDisplayMode === 'bids' ? SINGLE_SIDE_LEVEL_COUNT : SPLIT_LEVEL_COUNT

    return aggregated.slice(0, count)
  })

  const maxAskDepthTotal = computed(() => computeMaxDepthTotal(displayAsks.value))
  const maxBidDepthTotal = computed(() => computeMaxDepthTotal(displayBids.value))
  const bidAskRatio = computed(() => computeBidAskRatio(orderBookStore.orderBook))
  const spreadColorClass = computed(() => {
    if (marketStore.priceDirection === 'up') {
      return 'text-trade-buy'
    }

    if (marketStore.priceDirection === 'down') {
      return 'text-trade-sell'
    }

    return 'text-brand-cyan'
  })

  return {
    tickSizeOptions,
    orderBookDisplayDecimals,
    displayAsks,
    displayBids,
    maxAskDepthTotal,
    maxBidDepthTotal,
    bidAskRatio,
    spreadColorClass,
  }
}

export function useOrderBookAction() {
  const orderBookStore = useOrderBookStore()
  const marketStore = useMarketStore()
  const derived = createOrderBookDerivedGetters(orderBookStore, marketStore)

  function bindOrderBookRealtime(): void {
    bindOrderBookRealtimeListener(orderBookStore, marketStore)
  }

  async function fetchOrderBook(symbol?: string): Promise<void> {
    const targetSymbol = (symbol ?? marketStore.activeSymbol).toUpperCase()

    try {
      const snapshot = await marketApi.fetchOrderBook(targetSymbol, ORDERBOOK_DEPTH)

      orderBookStore.orderBook = snapshot
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.NETWORK_ERROR')

      pushToast('error', message)
    }
  }

  function syncDefaultTickSize(): void {
    const firstOption = derived.tickSizeOptions.value[0]

    if (firstOption) {
      orderBookStore.selectedTickSize = firstOption.value
    }
  }

  function bindTickSizeSync(): void {
    watch(
      [() => marketStore.activeSymbol, () => marketStore.pricePrecision],
      () => {
        syncDefaultTickSize()
      },
      { immediate: true },
    )
  }

  return {
    ...derived,
    bindOrderBookRealtime,
    fetchOrderBook,
    setOrderBook: (snapshot: OrderBookSnapshot | null): void => {
      orderBookStore.orderBook = snapshot
    },
    setOrderBookMode: (mode: OrderBookDisplayMode): void => {
      orderBookStore.orderBookDisplayMode = mode
    },
    setOrderBookTickSize: (tickSize: string): void => {
      orderBookStore.selectedTickSize = tickSize
    },
    syncDefaultTickSize,
    bindTickSizeSync,
  }
}
