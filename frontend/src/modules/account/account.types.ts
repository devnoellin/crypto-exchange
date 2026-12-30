export interface AccountProfile {
  id: string
  email: string
  nickname: string
  createdAt: string
}

export interface AccountSession {
  accessToken: string
  expiresAt: string
  account: AccountProfile
}

export interface SessionStatusResponse {
  hasSession: boolean
}
