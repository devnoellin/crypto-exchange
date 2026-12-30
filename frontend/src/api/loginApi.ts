import { httpClient } from '@/core/http/httpClient'
import type { AccountSession } from '@/modules/account/account.types'
import type { LoginFormPayload } from '@/modules/login/login.types'

export const loginApi = {
  login(payload: LoginFormPayload): Promise<AccountSession> {
    return httpClient.post<AccountSession>('/account/login', payload)
  },
}
