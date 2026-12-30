import { computed, getCurrentInstance, watch } from 'vue'
import { useRoute } from 'vue-router'
import { DEFAULT_SYMBOL } from '@/core/config/appConfig'
import { i18n } from '@/core/i18n'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useKlineChartAction } from '@/modules/klineChart/useKlineChartAction'
import { useMarketAction } from '@/modules/market/ticker/useMarketAction'
import { useOrderBookAction } from '@/modules/orderBook/ladder/useOrderBookAction'
import { useWalletAction } from '@/modules/wallet/overview/useWalletAction'
import { useTradeAction } from '../placement/useTradeAction'
import { focusInputInsideTarget } from '../tradeDomHelpers'
import type { OrderSide } from '../trade.types'
import { useTradeWorkspaceStore, type MobileTradePanelTab } from './useTradeWorkspaceStore'
import type { HotkeyHandlers } from './useTradingHotkeys'

export function resolveRouteSymbol(param: unknown): string {
  if (typeof param === 'string' && param.trim().length > 0) {
    return param.toUpperCase()
  }

  return DEFAULT_SYMBOL
}

function createTradeWorkspaceUiActions(workspaceStore: ReturnType<typeof useTradeWorkspaceStore>) {
  return {
    setActiveMobileTab: (tab: MobileTradePanelTab): void => {
      workspaceStore.activeMobileTab = tab
    },
    handleMobileTabChange: (tab: string): void => {
      workspaceStore.activeMobileTab = tab as MobileTradePanelTab
    },
    openMobileDrawer: (side: OrderSide): void => {
      workspaceStore.mobileDrawerSide = side
    },
    closeMobileDrawer: (): void => {
      workspaceStore.mobileDrawerSide = null
    },
    openHotkeyHelp: (): void => {
      workspaceStore.isHotkeyHelpOpen = true
    },
    closeHotkeyHelp: (): void => {
      workspaceStore.isHotkeyHelpOpen = false
    },
    toggleHotkeyHelp: (): void => {
      workspaceStore.isHotkeyHelpOpen = !workspaceStore.isHotkeyHelpOpen
    },
  }
}

export function useTradeWorkspaceAction() {
  const route = getCurrentInstance() ? useRoute() : null
  const currentSymbol = computed(() => resolveRouteSymbol(route?.params.symbol))
  const workspaceStore = useTradeWorkspaceStore()
  const accountStore = useAccountStore()
  const marketAction = useMarketAction()
  const orderBookAction = useOrderBookAction()
  const klineChartAction = useKlineChartAction()
  const walletAction = useWalletAction()
  const tradeAction = useTradeAction()
  const uiActions = createTradeWorkspaceUiActions(workspaceStore)

  const mobileTabs = computed(() => [
    { key: 'chart', label: i18n.global.t('market.klineTab') },
    { key: 'orderbook', label: i18n.global.t('market.orderBook') },
    { key: 'trades', label: i18n.global.t('market.recentTrades') },
    { key: 'pairs', label: i18n.global.t('market.pair') },
  ])

  const hotkeyHandlers: HotkeyHandlers = {
    onFocusSearch: () => focusInputInsideTarget('pair-search'),
    onFocusBuy: () => focusInputInsideTarget('buy-quantity'),
    onFocusSell: () => focusInputInsideTarget('sell-quantity'),
    onToggleHelp: () => uiActions.toggleHotkeyHelp(),
  }

  function syncSymbolWorkspace(symbol: string): void {
    marketAction.bindMarketRealtime()
    orderBookAction.bindOrderBookRealtime()
    klineChartAction.bindKlineRealtime()
    void Promise.all([
      marketAction.loadSymbolMarket(symbol),
      orderBookAction.fetchOrderBook(symbol),
      klineChartAction.fetchKlines(symbol),
    ])
  }

  function syncWalletSession(isLoggedIn: boolean): void {
    if (!isLoggedIn) {
      return
    }

    walletAction.bindWalletRealtime()
    void walletAction.fetchBalances()
  }

  function bindWorkspaceLifecycle(getSymbol: () => string = () => currentSymbol.value): void {
    watch(
      getSymbol,
      (symbol) => {
        syncSymbolWorkspace(symbol)
      },
      { immediate: true },
    )

    watch(
      () => accountStore.isAuthenticated,
      (isLoggedIn) => {
        syncWalletSession(isLoggedIn)
      },
      { immediate: true },
    )
  }

  return {
    currentSymbol,
    mobileTabs,
    hotkeyHandlers,
    resolveRouteSymbol,
    syncSymbolWorkspace,
    syncWalletSession,
    bindWorkspaceLifecycle,
    prefillOrderPrice: (price: number): void => tradeAction.prefillPrice(price),
    ...uiActions,
  }
}
