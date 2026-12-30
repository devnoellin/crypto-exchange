import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import type { PendingOrderConfirmation } from '../trade.types'

export const useLargeOrderConfirmStore = defineStore('tradeLargeOrderConfirm', () => {
  const pendingConfirmation = ref<PendingOrderConfirmation | null>(null)
  const isConfirmModalOpen = computed(() => pendingConfirmation.value !== null)

  return {
    pendingConfirmation,
    isConfirmModalOpen,
  }
})
