import { ref } from 'vue'
import { defineStore } from 'pinia'
import { PRESET_DEPOSIT_USDT } from '../walletPresets'

export const useDepositStore = defineStore('walletDeposit', () => {
  const isDepositModalOpen = ref(false)
  const selectedAsset = ref('USDT')
  const amountDraft = ref(String(PRESET_DEPOSIT_USDT))
  const depositingAsset = ref<string | null>(null)

  return {
    isDepositModalOpen,
    selectedAsset,
    amountDraft,
    depositingAsset,
  }
})
