import { ref } from 'vue'
import { defineStore } from 'pinia'

export const useMarketOverviewStore = defineStore('marketOverview', () => {
  const searchQuery = ref('')
  const isFavoritesOnly = ref(false)

  return {
    searchQuery,
    isFavoritesOnly,
  }
})
