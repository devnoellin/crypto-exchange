import axios, {
  type AxiosError,
  type AxiosInstance,
  type AxiosRequestConfig,
  type InternalAxiosRequestConfig,
} from 'axios'
import { i18n } from '@/core/i18n'
import { pushToast } from '@/core/toast/toastService'

export interface ApiErrorPayload {
  code: string
  message: string
}

export interface ApiResponseEnvelope<T> {
  success: boolean
  data: T
  error: ApiErrorPayload | null
}

export interface RefreshedSessionAccount {
  id: string
  email: string
  nickname: string
  createdAt: string
}

export interface RefreshedAuthSession {
  accessToken: string
  expiresAt: string
  account: RefreshedSessionAccount
}

interface RetryableAxiosRequestConfig extends InternalAxiosRequestConfig {
  _hasRetriedRefresh?: boolean
}

export class ApiClientError extends Error {
  public readonly code: string
  public readonly statusCode: number

  constructor(code: string, message: string, statusCode: number) {
    super(message)
    this.name = 'ApiClientError'
    this.code = code
    this.statusCode = statusCode
  }
}

const HTTP_TIMEOUT_MS = 15_000
const HTTP_STATUS_UNAUTHORIZED = 401
const HTTP_STATUS_TOO_MANY_REQUESTS = 429
const CORRELATION_HEX_RADIX = 16
const CORRELATION_RANDOM_SLICE_LENGTH = 10
const AUTH_REFRESH_EXCLUDED_PATHS = [
  '/account/login',
  '/account/register',
  '/account/refresh',
  '/account/logout',
  '/account/session-status',
] as const

let inMemoryAccessToken = ''
let unauthorizedHandler: (() => void) | null = null
let sessionRefreshedHandler: ((session: RefreshedAuthSession) => void) | null = null
let inFlightRefreshPromise: Promise<string | null> | null = null

export function getAccessToken(): string {
  return inMemoryAccessToken
}

export function setAccessToken(token: string): void {
  inMemoryAccessToken = token
}

export function clearAccessToken(): void {
  inMemoryAccessToken = ''
}

export function registerUnauthorizedHandler(handler: () => void): void {
  unauthorizedHandler = handler
}

export function registerSessionRefreshedHandler(
  handler: (session: RefreshedAuthSession) => void,
): void {
  sessionRefreshedHandler = handler
}

function createCorrelationId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID()
  }

  const timestampHex = Date.now().toString(CORRELATION_HEX_RADIX)
  const randomHex = Math.random()
    .toString(CORRELATION_HEX_RADIX)
    .slice(2, 2 + CORRELATION_RANDOM_SLICE_LENGTH)

  return `vx-${timestampHex}-${randomHex}`
}

function isAuthExcludedPath(url?: string): boolean {
  if (!url) {
    return false
  }

  const pathOnly = (url.split('?')[0] ?? '').replace(/^\/api\/v1/, '')

  return AUTH_REFRESH_EXCLUDED_PATHS.some((excludedPath) => pathOnly.endsWith(excludedPath))
}

function resolveLocalizedError(code: string, serverMessage: string): string {
  const key = `errors.${code}`

  if (i18n.global.te(key)) {
    return i18n.global.t(key)
  }

  return serverMessage
}

function buildApiClientError(
  error: AxiosError<ApiResponseEnvelope<unknown>>,
  statusCode: number,
): ApiClientError {
  const errorPayload = error.response?.data?.error

  if (errorPayload) {
    const translatedMessage = resolveLocalizedError(errorPayload.code, errorPayload.message)

    return new ApiClientError(errorPayload.code, translatedMessage, statusCode)
  }

  const fallbackCode = statusCode === 0 ? 'NETWORK_ERROR' : 'INTERNAL_ERROR'
  const fallbackMessage = resolveLocalizedError(fallbackCode, error.message)

  return new ApiClientError(fallbackCode, fallbackMessage, statusCode)
}

const axiosInstance: AxiosInstance = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || '/api/v1',
  timeout: HTTP_TIMEOUT_MS,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
})

async function performSingleFlightRefresh(): Promise<string | null> {
  if (inFlightRefreshPromise) {
    return inFlightRefreshPromise
  }

  inFlightRefreshPromise = (async () => {
    try {
      const response = await axiosInstance.post<ApiResponseEnvelope<RefreshedAuthSession>>(
        '/account/refresh',
      )
      const session = response.data?.success ? response.data.data : null

      if (!session?.accessToken) {
        return null
      }

      setAccessToken(session.accessToken)
      sessionRefreshedHandler?.(session)

      return session.accessToken
    } catch {
      return null
    } finally {
      inFlightRefreshPromise = null
    }
  })()

  return inFlightRefreshPromise
}

axiosInstance.interceptors.request.use((config) => {
  config.headers['X-Correlation-Id'] = createCorrelationId()

  if (inMemoryAccessToken) {
    config.headers.Authorization = `Bearer ${inMemoryAccessToken}`
  }

  return config
})

function shouldAttemptSilentRefresh(
  statusCode: number,
  originalConfig: RetryableAxiosRequestConfig,
): boolean {
  if (statusCode !== HTTP_STATUS_UNAUTHORIZED) {
    return false
  }

  return !originalConfig._hasRetriedRefresh && !isAuthExcludedPath(originalConfig.url)
}

function handleRateLimitToast(
  error: AxiosError<ApiResponseEnvelope<unknown>>,
  statusCode: number,
): void {
  if (statusCode !== HTTP_STATUS_TOO_MANY_REQUESTS) {
    return
  }

  const serverMessage = error.response?.data?.error?.message ?? error.message

  pushToast('warning', resolveLocalizedError('RATE_LIMIT_EXCEEDED', serverMessage))
}

axiosInstance.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ApiResponseEnvelope<unknown>>) => {
    const statusCode = error.response?.status ?? 0
    const originalConfig = error.config as RetryableAxiosRequestConfig | undefined

    if (originalConfig && shouldAttemptSilentRefresh(statusCode, originalConfig)) {
      originalConfig._hasRetriedRefresh = true
      const refreshedToken = await performSingleFlightRefresh()

      if (refreshedToken) {
        originalConfig.headers.Authorization = `Bearer ${refreshedToken}`

        return axiosInstance.request(originalConfig)
      }

      clearAccessToken()
      unauthorizedHandler?.()
    } else if (statusCode === HTTP_STATUS_UNAUTHORIZED && originalConfig?._hasRetriedRefresh) {
      clearAccessToken()
      unauthorizedHandler?.()
    }

    handleRateLimitToast(error, statusCode)

    return Promise.reject(buildApiClientError(error, statusCode))
  },
)

/**
 * 僅於 DEV + VITE_USE_MOCK=true 或獨立 preview 模式時動態掛載瀏覽器端 Adapter。
 * 正式 Production 建置時 __APP_ENABLE_MOCK__ 與 __APP_PREVIEW_MODE__ 皆為編譯期 false，Rollup 會 100% 剔除 src/mocks。
 */
export async function initializeHttpLayer(): Promise<void> {
  if ((import.meta.env.DEV || __APP_PREVIEW_MODE__) && __APP_ENABLE_MOCK__) {
    const { installDevMockAdapter } = await import('@/mocks/mockHttpAdapter')

    installDevMockAdapter(axiosInstance)
  }
}

export async function httpRequest<T>(config: AxiosRequestConfig): Promise<T> {
  const response = await axiosInstance.request<ApiResponseEnvelope<T>>(config)
  const envelope = response.data

  if (!envelope.success) {
    const code = envelope.error?.code ?? 'INTERNAL_ERROR'
    const message = resolveLocalizedError(code, envelope.error?.message ?? 'Request failed')

    throw new ApiClientError(code, message, response.status)
  }

  return envelope.data
}

export const httpClient = {
  get<T>(url: string, params?: Record<string, unknown>): Promise<T> {
    return httpRequest<T>({ method: 'GET', url, params })
  },
  post<T>(url: string, payload?: unknown): Promise<T> {
    return httpRequest<T>({ method: 'POST', url, data: payload })
  },
  delete<T>(url: string): Promise<T> {
    return httpRequest<T>({ method: 'DELETE', url })
  },
}
