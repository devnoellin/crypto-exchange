import { computed, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import type { BadgeTone } from '@/components/badge/UiBadge.vue'
import { DEFAULT_SYMBOL } from '@/core/config/appConfig'
import { setAppLocale, type SupportedLocale } from '@/core/i18n'
import { realtimeStatus, type RealtimeConnectionStatus } from '@/core/realtime/realtimeClient'

export const LOCALE_OPTIONS = [
  { value: 'zh-TW', label: '繁體中文' },
  { value: 'en-US', label: 'English' },
]

const STATUS_BADGE_MAP: Record<RealtimeConnectionStatus, { tone: BadgeTone; key: string }> = {
  connected: { tone: 'buy', key: 'common.live' },
  reconnecting: { tone: 'warning', key: 'common.reconnecting' },
  mock: { tone: 'buy', key: 'common.live' },
  disconnected: { tone: 'neutral', key: 'common.offline' },
}

const PREVIEW_NOTICE_STORAGE_KEY = 'vertex_preview_notice_dismissed'

function readInitialPreviewNoticeOpen(): boolean {
  if (!__APP_PREVIEW_MODE__) {
    return false
  }

  try {
    return sessionStorage.getItem(PREVIEW_NOTICE_STORAGE_KEY) !== '1'
  } catch {
    return true
  }
}

const isPreviewNoticeOpen = ref(readInitialPreviewNoticeOpen())

/**
 * 主版面外框協調邏輯：集中處理即時連線徽章、預覽提示彈窗、語系切換與導覽列路由狀態。
 */
export function useMainLayout() {
  const route = useRoute()
  const router = useRouter()

  const connectionBadge = computed(() => STATUS_BADGE_MAP[realtimeStatus.value])
  const isRealtimeActive = computed(() => realtimeStatus.value !== 'disconnected')

  function handleLocaleChange(value: string): void {
    setAppLocale(value as SupportedLocale)
  }

  function dismissPreviewNotice(): void {
    isPreviewNoticeOpen.value = false

    try {
      sessionStorage.setItem(PREVIEW_NOTICE_STORAGE_KEY, '1')
    } catch {
      return
    }
  }

  function isNavActive(prefix: string): boolean {
    return route.path.startsWith(prefix)
  }

  function navigateTo(targetPath: string): void {
    void router.push(targetPath)
  }

  function navigateToDefaultTrade(): void {
    void router.push(`/trade/${DEFAULT_SYMBOL}`)
  }

  return {
    isPreviewMode: __APP_PREVIEW_MODE__,
    isPreviewNoticeOpen,
    dismissPreviewNotice,
    localeOptions: LOCALE_OPTIONS,
    connectionBadge,
    isRealtimeActive,
    handleLocaleChange,
    isNavActive,
    navigateTo,
    navigateToDefaultTrade,
  }
}
