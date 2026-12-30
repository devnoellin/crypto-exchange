import { computed, watch } from 'vue'
import { i18n } from '@/core/i18n'
import { onRealtimeEvent } from '@/core/realtime/realtimeClient'
import { pushToast } from '@/core/toast/toastService'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useWalletAction } from '@/modules/wallet/overview/useWalletAction'
import { orderApi } from '@/api/orderApi'
import {
  buildHistoryOrderColumns,
  buildOpenOrderColumns,
  buildUserTradeColumns,
} from './orderTableColumns'
import { useOrderStore, type OrderPanelTab } from './useOrderStore'
import type { OrderRecord } from './order.types'

let isOrderRealtimeBound = false
const translateKey = (key: string): string => i18n.global.t(key)

function isOrderActiveStatus(status: OrderRecord['status']): boolean {
  return status === 'Open' || status === 'PartiallyFilled' || status === 'PendingTrigger'
}

function upsertOrderInStore(
  orderStore: ReturnType<typeof useOrderStore>,
  order: OrderRecord,
): void {
  const openIndex = orderStore.openOrders.findIndex((item) => item.id === order.id)

  if (isOrderActiveStatus(order.status)) {
    if (openIndex >= 0) {
      orderStore.openOrders.splice(openIndex, 1, order)
    } else {
      orderStore.openOrders.unshift(order)
    }
  } else if (openIndex >= 0) {
    orderStore.openOrders.splice(openIndex, 1)
  }

  const historyIndex = orderStore.orderHistory.findIndex((item) => item.id === order.id)

  if (historyIndex >= 0) {
    orderStore.orderHistory.splice(historyIndex, 1, order)
  } else {
    orderStore.orderHistory.unshift(order)
  }
}

function clearOrderListsInStore(orderStore: ReturnType<typeof useOrderStore>): void {
  orderStore.openOrders = []
  orderStore.orderHistory = []
  orderStore.userTrades = []
}

function bindRealtimeOrderListener(orderStore: ReturnType<typeof useOrderStore>): void {
  if (isOrderRealtimeBound) {
    return
  }

  isOrderRealtimeBound = true
  onRealtimeEvent<OrderRecord>('UserOrderUpdated', (updatedOrder) => {
    upsertOrderInStore(orderStore, updatedOrder)
  })
}

async function loadAllOrderLists(
  orderStore: ReturnType<typeof useOrderStore>,
  isAuthenticated: boolean,
  currentSymbol?: string,
): Promise<void> {
  if (!isAuthenticated) {
    clearOrderListsInStore(orderStore)

    return
  }

  const filterSymbol = orderStore.isOnlyCurrentSymbol ? currentSymbol : undefined

  orderStore.isLoading = true

  try {
    const [openOrders, historyOrders, userTrades] = await Promise.all([
      orderApi.fetchOpenOrders(filterSymbol),
      orderApi.fetchOrderHistory(filterSymbol),
      orderApi.fetchUserTrades(filterSymbol),
    ])

    orderStore.openOrders = openOrders
    orderStore.orderHistory = historyOrders
    orderStore.userTrades = userTrades
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)
  } finally {
    orderStore.isLoading = false
  }
}

async function cancelSingleOrder(
  orderId: string,
  orderStore: ReturnType<typeof useOrderStore>,
  walletAction: ReturnType<typeof useWalletAction>,
): Promise<void> {
  orderStore.cancellingOrderId = orderId

  try {
    const cancelled = await orderApi.cancelOrder(orderId)

    upsertOrderInStore(orderStore, cancelled)
    await walletAction.fetchBalances()
    pushToast('success', i18n.global.t('order.cancelSuccess'))
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)
  } finally {
    orderStore.cancellingOrderId = null
  }
}

async function cancelOpenOrdersBatch(
  orderStore: ReturnType<typeof useOrderStore>,
  walletAction: ReturnType<typeof useWalletAction>,
  currentSymbol?: string,
): Promise<void> {
  const filterSymbol = orderStore.isOnlyCurrentSymbol ? currentSymbol : undefined

  orderStore.isCancellingAll = true

  try {
    const cancelledOrders = await orderApi.cancelAllOpenOrders(filterSymbol)

    for (const cancelled of cancelledOrders) {
      upsertOrderInStore(orderStore, cancelled)
    }
    await walletAction.fetchBalances()
    pushToast('success', i18n.global.t('order.cancelAllSuccess', { count: cancelledOrders.length }))
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)
  } finally {
    orderStore.isCancellingAll = false
  }
}

function createOrderUiActions(orderStore: ReturnType<typeof useOrderStore>) {
  return {
    upsertOrder: (order: OrderRecord): void => {
      upsertOrderInStore(orderStore, order)
    },
    setActiveTab: (tab: OrderPanelTab): void => {
      orderStore.activeTab = tab
    },
    handleTabChange: (nextTab: string): void => {
      orderStore.activeTab = nextTab as OrderPanelTab
    },
    setOnlyCurrentSymbol: (value: boolean): void => {
      orderStore.isOnlyCurrentSymbol = value
    },
    handleToggleFilter: (event: Event): void => {
      const target = event.target as HTMLInputElement

      orderStore.isOnlyCurrentSymbol = target.checked
    },
    openCancelAllModal: (): void => {
      orderStore.isCancelAllModalOpen = true
    },
    closeCancelAllModal: (): void => {
      orderStore.isCancelAllModalOpen = false
    },
  }
}

function createOrderViewDerived(
  orderStore: ReturnType<typeof useOrderStore>,
  cancelOrder: (orderId: string) => Promise<void>,
) {
  const tabs = computed(() => [
    { key: 'open', label: i18n.global.t('order.openOrders'), badgeCount: orderStore.openOrders.length },
    { key: 'history', label: i18n.global.t('order.orderHistory') },
    { key: 'trades', label: i18n.global.t('order.tradeHistory') },
  ])

  const openOrderColumns = computed(() =>
    buildOpenOrderColumns(translateKey, {
      getCancellingOrderId: () => orderStore.cancellingOrderId,
      onCancelOrder: (orderId) => {
        void cancelOrder(orderId)
      },
    }),
  )

  const historyOrderColumns = computed(() => buildHistoryOrderColumns(translateKey))
  const userTradeColumns = computed(() => buildUserTradeColumns(translateKey))

  return {
    tabs,
    openOrderColumns,
    historyOrderColumns,
    userTradeColumns,
  }
}

export function useOrderAction() {
  const orderStore = useOrderStore()
  const accountStore = useAccountStore()
  const walletAction = useWalletAction()
  const canCancelAllOpenOrders = computed(
    () =>
      accountStore.isAuthenticated &&
      orderStore.activeTab === 'open' &&
      orderStore.openOrders.length > 0,
  )

  function bindOrderRealtime(): void {
    bindRealtimeOrderListener(orderStore)
  }

  async function fetchAllOrderLists(currentSymbol?: string): Promise<void> {
    await loadAllOrderLists(orderStore, accountStore.isAuthenticated, currentSymbol)
  }

  function bindOrderLifecycle(getActiveSymbol: () => string): void {
    watch(
      [() => accountStore.isAuthenticated, getActiveSymbol, () => orderStore.isOnlyCurrentSymbol],
      () => {
        bindOrderRealtime()
        void fetchAllOrderLists(getActiveSymbol())
      },
      { immediate: true },
    )
  }

  async function cancelOrder(orderId: string): Promise<void> {
    await cancelSingleOrder(orderId, orderStore, walletAction)
  }

  async function cancelAllOpenOrders(currentSymbol?: string): Promise<void> {
    await cancelOpenOrdersBatch(orderStore, walletAction, currentSymbol)
  }

  async function confirmCancelAllOrders(currentSymbol?: string): Promise<void> {
    orderStore.isCancelAllModalOpen = false
    await cancelAllOpenOrders(currentSymbol)
  }

  return {
    canCancelAllOpenOrders,
    ...createOrderViewDerived(orderStore, cancelOrder),
    bindOrderRealtime,
    bindOrderLifecycle,
    fetchAllOrderLists,
    cancelOrder,
    cancelAllOpenOrders,
    confirmCancelAllOrders,
    ...createOrderUiActions(orderStore),
  }
}
