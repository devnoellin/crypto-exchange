import { ref } from 'vue'
import { defineStore } from 'pinia'

export const useLoginStore = defineStore('login', () => {
  const email = ref('')
  const password = ref('')
  const isSubmitting = ref(false)
  const errorMessage = ref('')

  return {
    email,
    password,
    isSubmitting,
    errorMessage,
  }
})
