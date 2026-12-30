import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { AxiosResponse, InternalAxiosRequestConfig } from 'axios'

vi.mock('@/core/realtime/realtimeClient', () => ({
  connectRealtime: vi.fn().mockResolvedValue(undefined),
  reconnectRealtimeWithToken: vi.fn().mockResolvedValue(undefined),
}))

import { accountApi } from '@/api/accountApi'
import {
  clearAccessToken,
  getAccessToken,
  httpRequest,
  setAccessToken,
} from '@/core/http/httpClient'
import { useAccountAction } from '@/modules/account/useAccountAction'
import { useAccountStore } from '@/modules/account/useAccountStore'

function createOkEnvelopeResponse<T>(
  config: InternalAxiosRequestConfig,
  payload: T,
): AxiosResponse {
  return {
    data: { success: true, data: payload, error: null },
    status: 200,
    statusText: 'OK',
    headers: {},
    config,
  }
}

describe('Auth Hardening & In-Memory Session', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    clearAccessToken()
    vi.restoreAllMocks()
  })

  it('AccessToken 僅存於記憶體並自動附加 Authorization 與 X-Correlation-Id', async () => {
    setAccessToken('in-memory-jwt-token')
    expect(getAccessToken()).toBe('in-memory-jwt-token')

    const capturedConfigs: InternalAxiosRequestConfig[] = []

    const result = await httpRequest<{ ok: boolean }>({
      method: 'GET',
      url: '/markets/tickers',
      adapter: async (config) => {
        capturedConfigs.push(config)

        return createOkEnvelopeResponse(config, { ok: true })
      },
    })
    const captured = capturedConfigs[0]

    expect(result).toEqual({ ok: true })
    expect(captured).toBeDefined()
    expect(captured?.withCredentials).toBe(true)
    expect(captured?.headers.Authorization).toBe('Bearer in-memory-jwt-token')
    expect(typeof captured?.headers['X-Correlation-Id']).toBe('string')
    expect(String(captured?.headers['X-Correlation-Id']).length).toBeGreaterThan(8)
  })

  it('訪客啟動時 getSessionStatus 回傳 hasSession=false 不可呼叫 refreshSession', async () => {
    const statusSpy = vi.spyOn(accountApi, 'getSessionStatus').mockResolvedValue({
      hasSession: false,
    })
    const refreshSpy = vi.spyOn(accountApi, 'refreshSession')

    const accountStore = useAccountStore()
    const accountAction = useAccountAction()

    await accountAction.hydrateAccountSession()

    expect(statusSpy).toHaveBeenCalledTimes(1)
    expect(refreshSpy).not.toHaveBeenCalled()
    expect(accountStore.isAuthenticated).toBe(false)
    expect(getAccessToken()).toBe('')
  })

  it('已登入使用者啟動時 getSessionStatus 回傳 hasSession=true 應靜默換發記憶體 AccessToken', async () => {
    vi.spyOn(accountApi, 'getSessionStatus').mockResolvedValue({ hasSession: true })
    const refreshSpy = vi.spyOn(accountApi, 'refreshSession').mockResolvedValue({
      accessToken: 'refreshed-memory-token',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      account: {
        id: 'uid-1',
        email: 'trader@cryptoexchange.local',
        nickname: 'TraderOne',
        createdAt: new Date().toISOString(),
      },
    })

    const accountStore = useAccountStore()
    const accountAction = useAccountAction()

    await accountAction.hydrateAccountSession()

    expect(refreshSpy).toHaveBeenCalledTimes(1)
    expect(accountStore.isAuthenticated).toBe(true)
    expect(accountStore.accessToken).toBe('refreshed-memory-token')
    expect(accountStore.profile?.nickname).toBe('TraderOne')
    expect(getAccessToken()).toBe('refreshed-memory-token')
  })

  it('logout 應呼叫遠端撤銷端點並清空記憶體 Token 與帳戶狀態', async () => {
    const logoutSpy = vi.spyOn(accountApi, 'logout').mockResolvedValue(undefined)
    const accountStore = useAccountStore()
    const accountAction = useAccountAction()

    setAccessToken('active-token')
    accountStore.accessToken = 'active-token'
    accountStore.profile = {
      id: 'uid-1',
      email: 'trader@cryptoexchange.local',
      nickname: 'TraderOne',
      createdAt: new Date().toISOString(),
    }

    await accountAction.logout(false)

    expect(logoutSpy).toHaveBeenCalledTimes(1)
    expect(getAccessToken()).toBe('')
    expect(accountStore.accessToken).toBe('')
    expect(accountStore.profile).toBeNull()
    expect(accountStore.isAuthenticated).toBe(false)
  })
})
