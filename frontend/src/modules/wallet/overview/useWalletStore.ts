import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import type { WalletBalance, WalletLedgerRecord } from '../wallet.types'

export type WalletViewTab = 'balances' | 'ledgers'

export const useWalletStore = defineStore('walletOverview', () => {
  const activeTab = ref<WalletViewTab>('balances')
  const balances = ref<WalletBalance[]>([])
  const ledgers = ref<WalletLedgerRecord[]>([])
  const isLoading = ref(false)
  const isLoadingLedgers = ref(false)

  const totalEstimatedUsdt = computed(() =>
    balances.value.reduce((sum, item) => sum + item.estimatedUsdtValue, 0),
  )

  const balanceMap = computed(() => {
    const map = new Map<string, WalletBalance>()

    for (const item of balances.value) {
      map.set(item.asset.toUpperCase(), item)
    }

    return map
  })

  const availableByAssetMap = computed(() => {
    const map = new Map<string, number>()

    for (const item of balances.value) {
      map.set(item.asset.toUpperCase(), item.available)
    }

    return map
  })

  return {
    activeTab,
    balances,
    ledgers,
    isLoading,
    isLoadingLedgers,
    totalEstimatedUsdt,
    balanceMap,
    availableByAssetMap,
  }
})
