import { useRouter } from 'vue-router'
import { i18n } from '@/core/i18n'
import { pushToast } from '@/core/toast/toastService'
import { useAccountAction } from '@/modules/account/useAccountAction'
import { loginApi } from '@/api/loginApi'
import { useLoginStore } from './useLoginStore'

export function useLoginAction() {
  const router = useRouter()
  const loginStore = useLoginStore()
  const accountAction = useAccountAction()

  async function submitLogin(): Promise<boolean> {
    loginStore.errorMessage = ''

    if (!loginStore.email.trim() || !loginStore.password) {
      loginStore.errorMessage = i18n.global.t('errors.VALIDATION_ERROR')

      return false
    }

    loginStore.isSubmitting = true

    try {
      const session = await loginApi.login({
        email: loginStore.email.trim(),
        password: loginStore.password,
      })

      await accountAction.applyAuthenticatedSession(session)
      loginStore.password = ''
      loginStore.errorMessage = ''
      pushToast('success', i18n.global.t('account.loginSuccess', { name: session.account.nickname }))
      await router.push('/trade/BTC_USDT')

      return true
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

      loginStore.errorMessage = message
      pushToast('error', message)

      return false
    } finally {
      loginStore.isSubmitting = false
    }
  }

  return {
    setEmail: (value: string): void => {
      loginStore.email = value
    },
    setPassword: (value: string): void => {
      loginStore.password = value
    },
    submitLogin,
  }
}
