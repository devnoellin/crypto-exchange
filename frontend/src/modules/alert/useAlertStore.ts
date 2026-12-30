import { computed, reactive, ref } from 'vue'
import { defineStore } from 'pinia'
import { DEFAULT_SYMBOL } from '@/core/config/appConfig'
import type { AlertCondition, PriceAlertRecord } from './alert.types'

export interface AlertFormState {
  selectedSymbol: string
  condition: AlertCondition
  targetPrice: string
  note: string
}

export const useAlertStore = defineStore('alert', () => {
  const alerts = ref<PriceAlertRecord[]>([])
  const unreadCount = ref(0)
  const isSubmitting = ref(false)
  const isDropdownOpen = ref(false)
  const form = reactive<AlertFormState>({
    selectedSymbol: DEFAULT_SYMBOL,
    condition: 'Above',
    targetPrice: '',
    note: '',
  })

  const activeAlerts = computed(() => alerts.value.filter((item) => !item.isTriggered))
  const triggeredAlerts = computed(() => alerts.value.filter((item) => item.isTriggered))

  return {
    alerts,
    unreadCount,
    isSubmitting,
    isDropdownOpen,
    form,
    activeAlerts,
    triggeredAlerts,
  }
})
