import { getCurrentInstance } from 'vue'
import { useRouter } from 'vue-router'
import {
  clearAccessToken,
  registerSessionRefreshedHandler,
  registerUnauthorizedHandler,
  setAccessToken,
} from '@/core/http/httpClient'
import { i18n } from '@/core/i18n'
import { connectRealtime, reconnectRealtimeWithToken } from '@/core/realtime/realtimeClient'
import { pushToast } from '@/core/toast/toastService'
import { accountApi } from '@/api/accountApi'
import { useAccountStore } from './useAccountStore'
import type { AccountProfile, AccountSession } from './account.types'

function writeInMemorySession(
  accountStore: ReturnType<typeof useAccountStore>,
  token: string,
  account: AccountProfile,
): void {
  setAccessToken(token)
  accountStore.accessToken = token
  accountStore.profile = account
}

function clearInMemorySession(accountStore: ReturnType<typeof useAccountStore>): void {
  clearAccessToken()
  accountStore.accessToken = ''
  accountStore.profile = null
}

export function useAccountAction() {
  const router = getCurrentInstance() ? useRouter() : null
  const accountStore = useAccountStore()

  async function hydrateAccountSession(): Promise<void> {
    try {
      const status = await accountApi.getSessionStatus()

      if (!status.hasSession) {
        clearInMemorySession(accountStore)

        return
      }

      const session = await accountApi.refreshSession()

      writeInMemorySession(accountStore, session.accessToken, session.account)
    } catch {
      clearInMemorySession(accountStore)
    }
  }

  async function applyAuthenticatedSession(session: AccountSession): Promise<void> {
    writeInMemorySession(accountStore, session.accessToken, session.account)
    await reconnectRealtimeWithToken()
  }

  async function fetchCurrentAccount(): Promise<void> {
    if (!accountStore.accessToken) {
      return
    }

    accountStore.isFetchingProfile = true

    try {
      const profile = await accountApi.fetchMe()

      accountStore.profile = profile
    } catch {
      clearInMemorySession(accountStore)
    } finally {
      accountStore.isFetchingProfile = false
    }
  }

  async function logout(shouldNotify = true): Promise<void> {
    try {
      await accountApi.logout()
    } catch {
      clearInMemorySession(accountStore)
    }

    clearInMemorySession(accountStore)
    await reconnectRealtimeWithToken()

    if (shouldNotify) {
      pushToast('info', i18n.global.t('account.logoutSuccess'))
    }
  }

  async function logoutAndRedirect(redirectPath = '/trade/BTC_USDT'): Promise<void> {
    await logout(true)
    if (router) {
      await router.push(redirectPath)
    }
  }

  async function initializeAppBootstrap(): Promise<void> {
    registerUnauthorizedHandler(() => {
      clearInMemorySession(accountStore)
      void reconnectRealtimeWithToken()
    })

    registerSessionRefreshedHandler((session) => {
      writeInMemorySession(accountStore, session.accessToken, session.account)
      void reconnectRealtimeWithToken()
    })

    if (accountStore.accessToken && !accountStore.profile) {
      await fetchCurrentAccount()
    }

    await connectRealtime()
  }

  return {
    hydrateAccountSession,
    applyAuthenticatedSession,
    fetchCurrentAccount,
    logout,
    logoutAndRedirect,
    initializeAppBootstrap,
  }
}
