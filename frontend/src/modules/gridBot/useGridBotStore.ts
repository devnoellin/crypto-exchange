import { ref } from 'vue'
import { defineStore } from 'pinia'
import { DEFAULT_SYMBOL } from '@/core/config/appConfig'
import type { GridBotRecord } from './gridBot.types'

export const useGridBotStore = defineStore('gridBot', () => {
  const bots = ref<GridBotRecord[]>([])
  const selectedSymbol = ref(DEFAULT_SYMBOL)
  const lowerPrice = ref('')
  const upperPrice = ref('')
  const gridCount = ref('10')
  const investmentUsdt = ref('2000')
  const isLoading = ref(false)
  const isCreating = ref(false)
  const stoppingBotId = ref<string | null>(null)

  return {
    bots,
    selectedSymbol,
    lowerPrice,
    upperPrice,
    gridCount,
    investmentUsdt,
    isLoading,
    isCreating,
    stoppingBotId,
  }
})
