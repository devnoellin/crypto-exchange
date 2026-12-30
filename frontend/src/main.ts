import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import { ApiClientError, initializeHttpLayer } from './core/http/httpClient'
import { i18n } from './core/i18n'
import { router } from './core/router'
import { pushToast } from './core/toast/toastService'
import { useAccountAction } from './modules/account/useAccountAction'
import { useMarketAction } from './modules/market/ticker/useMarketAction'
import './styles/main.css'

const ERROR_TOAST_COOLDOWN_MS = 3_000

let lastGlobalErrorToastAt = 0

function notifyGlobalError(reason: unknown): void {
  if (reason instanceof ApiClientError) {
    return
  }

  const now = Date.now()

  if (now - lastGlobalErrorToastAt < ERROR_TOAST_COOLDOWN_MS) {
    return
  }

  lastGlobalErrorToastAt = now
  pushToast('error', i18n.global.t('errors.UNEXPECTED_RUNTIME_ERROR'))
}

function bindGlobalErrorBoundaries(app: ReturnType<typeof createApp>): void {
  app.config.errorHandler = (error) => {
    notifyGlobalError(error)
  }

  window.addEventListener('unhandledrejection', (event) => {
    notifyGlobalError(event.reason)
  })
}

async function bootstrap(): Promise<void> {
  // 若為 DEV 且 VITE_USE_MOCK=true，動態掛載 Mock Adapter（Production 100% 剔除）
  await initializeHttpLayer()

  const app = createApp(App)

  bindGlobalErrorBoundaries(app)
  app.use(createPinia())
  useMarketAction().hydrateFavorites()
  await useAccountAction().hydrateAccountSession()
  app.use(router)
  app.use(i18n)
  app.mount('#app')
}

void bootstrap()
