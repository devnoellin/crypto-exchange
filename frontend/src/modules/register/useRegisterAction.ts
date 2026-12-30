import { useRouter } from 'vue-router'
import { i18n } from '@/core/i18n'
import { pushToast } from '@/core/toast/toastService'
import { useAccountAction } from '@/modules/account/useAccountAction'
import { registerApi } from '@/api/registerApi'
import { useRegisterStore } from './useRegisterStore'

const MIN_PASSWORD_LENGTH = 6

export function useRegisterAction() {
  const router = useRouter()
  const registerStore = useRegisterStore()
  const accountAction = useAccountAction()

  async function submitRegister(): Promise<boolean> {
    registerStore.errorMessage = ''

    if (
      !registerStore.email.trim() ||
      !registerStore.nickname.trim() ||
      registerStore.password.length < MIN_PASSWORD_LENGTH
    ) {
      registerStore.errorMessage = i18n.global.t('errors.VALIDATION_ERROR')

      return false
    }

    registerStore.isSubmitting = true

    try {
      const session = await registerApi.register({
        email: registerStore.email.trim(),
        nickname: registerStore.nickname.trim(),
        password: registerStore.password,
      })

      await accountAction.applyAuthenticatedSession(session)
      registerStore.password = ''
      registerStore.errorMessage = ''
      pushToast('success', i18n.global.t('account.registerSuccess'))
      await router.push('/trade/BTC_USDT')

      return true
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

      registerStore.errorMessage = message
      pushToast('error', message)

      return false
    } finally {
      registerStore.isSubmitting = false
    }
  }

  return {
    setNickname: (value: string): void => {
      registerStore.nickname = value
    },
    setEmail: (value: string): void => {
      registerStore.email = value
    },
    setPassword: (value: string): void => {
      registerStore.password = value
    },
    submitRegister,
  }
}
