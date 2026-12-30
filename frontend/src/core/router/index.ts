import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { DEFAULT_SYMBOL } from '@/core/config/appConfig'

const CHUNK_RELOAD_GUARD_KEY = 'vertex_chunk_reload_target'
const CHUNK_LOAD_ERROR_REGEX =
  /Failed to fetch dynamically imported module|Importing a module script failed|Loading chunk .* failed|ChunkLoadError/i

const routes: RouteRecordRaw[] = [
  {
    path: '/',
    redirect: `/trade/${DEFAULT_SYMBOL}`,
  },
  {
    path: '/trade/:symbol?',
    name: 'SpotTrade',
    component: () => import('@/modules/trade/workspace/SpotTradePageView.vue'),
  },
  {
    path: '/markets',
    name: 'MarketsOverview',
    component: () => import('@/modules/market/overview/MarketsOverviewView.vue'),
  },
  {
    path: '/wallet',
    name: 'WalletOverview',
    component: () => import('@/modules/wallet/overview/WalletOverviewView.vue'),
  },
  {
    path: '/analytics',
    name: 'PortfolioAnalytics',
    component: () => import('@/modules/analytics/PortfolioAnalyticsView.vue'),
  },
  {
    path: '/grid-bot',
    name: 'GridBot',
    component: () => import('@/modules/gridBot/GridBotView.vue'),
  },
  {
    path: '/account',
    name: 'AccountProfile',
    component: () => import('@/modules/account/AccountProfileView.vue'),
  },
  {
    path: '/login',
    name: 'Login',
    component: () => import('@/modules/login/LoginView.vue'),
  },
  {
    path: '/register',
    name: 'Register',
    component: () => import('@/modules/register/RegisterView.vue'),
  },
]

function isDynamicChunkLoadError(error: unknown): boolean {
  const message = error instanceof Error ? error.message : String(error ?? '')

  return CHUNK_LOAD_ERROR_REGEX.test(message)
}

function readReloadGuardTarget(): string | null {
  try {
    return window.sessionStorage.getItem(CHUNK_RELOAD_GUARD_KEY)
  } catch {
    return null
  }
}

function writeReloadGuardTarget(targetPath: string): void {
  try {
    window.sessionStorage.setItem(CHUNK_RELOAD_GUARD_KEY, targetPath)
  } catch {
    return
  }
}

function clearReloadGuardTarget(): void {
  try {
    window.sessionStorage.removeItem(CHUNK_RELOAD_GUARD_KEY)
  } catch {
    return
  }
}

export const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior(_to, _from, savedPosition) {
    if (savedPosition) {
      return savedPosition
    }

    return { top: 0 }
  },
})

router.afterEach(() => {
  clearReloadGuardTarget()
})

router.onError((error, to) => {
  if (!isDynamicChunkLoadError(error)) {
    return
  }

  const targetPath = to?.fullPath || window.location.pathname

  if (readReloadGuardTarget() === targetPath) {
    return
  }

  writeReloadGuardTarget(targetPath)
  window.location.assign(targetPath)
})
