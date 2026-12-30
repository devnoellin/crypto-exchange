import { watch, type Ref } from 'vue'
import { useRouter, type Router } from 'vue-router'
import { alertApi } from '@/api/alertApi'
import { i18n } from '@/core/i18n'
import { onRealtimeEvent } from '@/core/realtime/realtimeClient'
import { pushToast } from '@/core/toast/toastService'
import { formatPrice } from '@/core/utils/format'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { useAlertStore, type AlertFormState } from './useAlertStore'
import type { AlertCondition, CreatePriceAlertPayload, PriceAlertRecord } from './alert.types'

interface TickerPreview {
  symbol: string
  lastPrice: number
  pricePrecision: number
}

const ALERT_TOAST_DURATION_MS = 6_000
const ALERT_PRICE_PRECISION = 2
const DEFAULT_PRICE_OFFSET_MULTIPLIER = 1.005

let isAlertRealtimeBound = false

function upsertTriggeredAlert(
  alertStore: ReturnType<typeof useAlertStore>,
  triggered: PriceAlertRecord,
): void {
  const index = alertStore.alerts.findIndex((item) => item.id === triggered.id)

  if (index >= 0) {
    alertStore.alerts.splice(index, 1, triggered)
  } else {
    alertStore.alerts.unshift(triggered)
  }

  alertStore.unreadCount += 1
}

function applyDropdownOpenDefaults(
  form: AlertFormState,
  activeTicker?: TickerPreview | null,
): void {
  if (!activeTicker) {
    return
  }

  form.selectedSymbol = activeTicker.symbol
  if (!form.targetPrice) {
    form.targetPrice = (activeTicker.lastPrice * DEFAULT_PRICE_OFFSET_MULTIPLIER).toFixed(
      activeTicker.pricePrecision,
    )
  }
}

function clearAllAlertState(alertStore: ReturnType<typeof useAlertStore>): void {
  alertStore.alerts = []
  alertStore.unreadCount = 0
  alertStore.isDropdownOpen = false
}

function bindRealtimeAlertListener(alertStore: ReturnType<typeof useAlertStore>): void {
  if (isAlertRealtimeBound) {
    return
  }

  isAlertRealtimeBound = true
  onRealtimeEvent<PriceAlertRecord>('PriceAlertTriggered', (alert) => {
    upsertTriggeredAlert(alertStore, alert)
    const priceText = formatPrice(alert.triggeredPrice ?? alert.targetPrice, ALERT_PRICE_PRECISION)

    pushToast(
      'info',
      i18n.global.t('alert.triggeredToast', {
        symbol: alert.symbol.replace('_', '/'),
        price: priceText,
      }),
      ALERT_TOAST_DURATION_MS,
    )
  })
}

async function submitCreateAlertRequest(
  payload: CreatePriceAlertPayload,
  alertStore: ReturnType<typeof useAlertStore>,
): Promise<boolean> {
  alertStore.isSubmitting = true

  try {
    const created = await alertApi.createAlert(payload)

    alertStore.alerts.unshift(created)
    pushToast(
      'success',
      i18n.global.t('alert.createdSuccess', { symbol: created.symbol.replace('_', '/') }),
    )

    return true
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)

    return false
  } finally {
    alertStore.isSubmitting = false
  }
}

function createAlertOutsideClickController(onOutsideClick: () => void) {
  let activeHandler: ((event: MouseEvent) => void) | null = null

  function unbindOutsideClick(): void {
    if (!activeHandler) {
      return
    }

    document.removeEventListener('click', activeHandler)
    activeHandler = null
  }

  function bindOutsideClick(containerRef: Ref<HTMLElement | null>): void {
    unbindOutsideClick()
    activeHandler = (event: MouseEvent): void => {
      if (!containerRef.value) {
        return
      }

      if (!containerRef.value.contains(event.target as Node)) {
        onOutsideClick()
      }
    }
    document.addEventListener('click', activeHandler)
  }

  return { bindOutsideClick, unbindOutsideClick }
}

function createAlertUiActions(
  alertStore: ReturnType<typeof useAlertStore>,
  marketStore: ReturnType<typeof useMarketStore>,
  router: Router,
) {
  const outsideClickController = createAlertOutsideClickController(() => {
    alertStore.isDropdownOpen = false
  })

  return {
    toggleDropdown: (): void => {
      alertStore.isDropdownOpen = !alertStore.isDropdownOpen
      if (!alertStore.isDropdownOpen) {
        return
      }

      alertStore.unreadCount = 0
      applyDropdownOpenDefaults(alertStore.form, marketStore.activeTicker)
    },
    closeDropdown: (): void => {
      alertStore.isDropdownOpen = false
    },
    jumpToSymbolTrade: (symbol: string): void => {
      alertStore.isDropdownOpen = false
      void router.push(`/trade/${symbol}`)
    },
    ...outsideClickController,
    setSelectedSymbol: (symbol: string): void => {
      alertStore.form.selectedSymbol = symbol
    },
    setCondition: (condition: AlertCondition): void => {
      alertStore.form.condition = condition
    },
    setTargetPrice: (value: string): void => {
      alertStore.form.targetPrice = value
    },
    setNote: (value: string): void => {
      alertStore.form.note = value
    },
  }
}

function bindAlertAuthLifecycle(
  accountStore: ReturnType<typeof useAccountStore>,
  syncAlertSession: (isAuthenticated: boolean) => void,
): void {
  watch(
    () => accountStore.isAuthenticated,
    (isAuthenticated) => {
      syncAlertSession(isAuthenticated)
    },
    { immediate: true },
  )
}

export function useAlertAction() {
  const router = useRouter()
  const alertStore = useAlertStore()
  const accountStore = useAccountStore()
  const marketStore = useMarketStore()

  function bindAlertRealtime(): void {
    bindRealtimeAlertListener(alertStore)
  }

  async function fetchAlerts(): Promise<void> {
    if (!accountStore.isAuthenticated) {
      clearAllAlertState(alertStore)

      return
    }

    try {
      const alertItems = await alertApi.fetchAlerts()

      alertStore.alerts = alertItems
    } catch {
      // 略過未就緒靜默載入失敗，避免干擾啟動流程
    }
  }

  async function createAlert(payload: CreatePriceAlertPayload): Promise<boolean> {
    if (!accountStore.isAuthenticated) {
      pushToast('warning', i18n.global.t('trade.loginToTrade'))

      return false
    }

    return submitCreateAlertRequest(payload, alertStore)
  }

  async function submitAlertForm(): Promise<boolean> {
    const parsedPrice = Number(alertStore.form.targetPrice)

    if (!Number.isFinite(parsedPrice) || parsedPrice <= 0) {
      return false
    }

    const isCreated = await createAlert({
      symbol: alertStore.form.selectedSymbol,
      condition: alertStore.form.condition,
      targetPrice: parsedPrice,
      note: alertStore.form.note.trim(),
    })

    if (isCreated) {
      alertStore.form.note = ''
    }

    return isCreated
  }

  async function deleteAlert(alertId: string): Promise<void> {
    try {
      await alertApi.deleteAlert(alertId)
      alertStore.alerts = alertStore.alerts.filter((item) => item.id !== alertId)
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

      pushToast('error', message)
    }
  }

  function syncAlertSession(isAuthenticated: boolean): void {
    if (!isAuthenticated) {
      clearAllAlertState(alertStore)

      return
    }
    bindAlertRealtime()
    void fetchAlerts()
  }

  return {
    bindAlertRealtime,
    bindAlertLifecycle: (): void => bindAlertAuthLifecycle(accountStore, syncAlertSession),
    fetchAlerts,
    syncAlertSession,
    createAlert,
    submitAlertForm,
    deleteAlert,
    ...createAlertUiActions(alertStore, marketStore, router),
  }
}
