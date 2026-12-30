import { ref } from 'vue'
import { defineStore } from 'pinia'
import type { OrderBookDisplayMode, OrderBookSnapshot } from '../orderBook.types'

const DEFAULT_TICK_SIZE = '0.01'

export const useOrderBookStore = defineStore('orderBookLadder', () => {
  const orderBook = ref<OrderBookSnapshot | null>(null)
  const orderBookDisplayMode = ref<OrderBookDisplayMode>('all')
  const selectedTickSize = ref(DEFAULT_TICK_SIZE)

  return {
    orderBook,
    orderBookDisplayMode,
    selectedTickSize,
  }
})
