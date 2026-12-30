import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import type { AccountProfile } from './account.types'

export const useAccountStore = defineStore('account', () => {
  const accessToken = ref<string>('')
  const profile = ref<AccountProfile | null>(null)
  const isFetchingProfile = ref(false)

  const isAuthenticated = computed(() => Boolean(accessToken.value && profile.value))

  return {
    accessToken,
    profile,
    isFetchingProfile,
    isAuthenticated,
  }
})
