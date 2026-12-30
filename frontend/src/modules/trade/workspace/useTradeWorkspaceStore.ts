import { ref } from 'vue'
import { defineStore } from 'pinia'
import type { OrderSide } from '../trade.types'

export type MobileTradePanelTab = 'chart' | 'orderbook' | 'trades' | 'pairs'

export const useTradeWorkspaceStore = defineStore('trade-workspace', () => {
  const activeMobileTab = ref<MobileTradePanelTab>('chart')
  const mobileDrawerSide = ref<OrderSide | null>(null)
  const isHotkeyHelpOpen = ref(false)

  return {
    activeMobileTab,
    mobileDrawerSide,
    isHotkeyHelpOpen,
  }
})
