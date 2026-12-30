import { ref } from 'vue'
import { defineStore } from 'pinia'

export const useRegisterStore = defineStore('register', () => {
  const email = ref('')
  const nickname = ref('')
  const password = ref('')
  const isSubmitting = ref(false)
  const errorMessage = ref('')

  return {
    email,
    nickname,
    password,
    isSubmitting,
    errorMessage,
  }
})
