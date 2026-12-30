import { httpClient } from '@/core/http/httpClient'
import type {
  AccountProfile,
  AccountSession,
  SessionStatusResponse,
} from '@/modules/account/account.types'

export const accountApi = {
  fetchMe(): Promise<AccountProfile> {
    return httpClient.get<AccountProfile>('/account/me')
  },
  getSessionStatus(): Promise<SessionStatusResponse> {
    return httpClient.get<SessionStatusResponse>('/account/session-status')
  },
  refreshSession(): Promise<AccountSession> {
    return httpClient.post<AccountSession>('/account/refresh')
  },
  logout(): Promise<void> {
    return httpClient.post<void>('/account/logout')
  },
}
