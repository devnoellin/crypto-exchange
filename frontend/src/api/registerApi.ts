import { httpClient } from '@/core/http/httpClient'
import type { AccountSession } from '@/modules/account/account.types'
import type { RegisterFormPayload } from '@/modules/register/register.types'

export const registerApi = {
  register(payload: RegisterFormPayload): Promise<AccountSession> {
    return httpClient.post<AccountSession>('/account/register', payload)
  },
}
