import { ref } from 'vue'
import { defineStore } from 'pinia'
import type { OrderRecord, UserTradeRecord } from './order.types'

export type OrderPanelTab = 'open' | 'history' | 'trades'

export const useOrderStore = defineStore('order', () => {
  const activeTab = ref<OrderPanelTab>('open')
  const isOnlyCurrentSymbol = ref(false)
  const openOrders = ref<OrderRecord[]>([])
  const orderHistory = ref<OrderRecord[]>([])
  const userTrades = ref<UserTradeRecord[]>([])
  const isLoading = ref(false)
  const cancellingOrderId = ref<string | null>(null)
  const isCancellingAll = ref(false)
  const isCancelAllModalOpen = ref(false)

  return {
    activeTab,
    isOnlyCurrentSymbol,
    openOrders,
    orderHistory,
    userTrades,
    isLoading,
    cancellingOrderId,
    isCancellingAll,
    isCancelAllModalOpen,
  }
})
