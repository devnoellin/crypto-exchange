import { ref } from 'vue'
import { defineStore } from 'pinia'
import type { OrderType } from '../trade.types'

export const useTradeStore = defineStore('trade-placement', () => {
  const orderType = ref<OrderType>('Limit')
  const buyStopPrice = ref('')
  const buyPrice = ref('')
  const buyQuantity = ref('')
  const buyPercent = ref(0)
  const sellStopPrice = ref('')
  const sellPrice = ref('')
  const sellQuantity = ref('')
  const sellPercent = ref(0)
  const isSubmittingBuy = ref(false)
  const isSubmittingSell = ref(false)

  return {
    orderType,
    buyStopPrice,
    buyPrice,
    buyQuantity,
    buyPercent,
    sellStopPrice,
    sellPrice,
    sellQuantity,
    sellPercent,
    isSubmittingBuy,
    isSubmittingSell,
  }
})
