import { computed, getCurrentInstance, watch } from 'vue'
import { useRouter, type Router } from 'vue-router'
import { walletApi } from '@/api/walletApi'
import { i18n } from '@/core/i18n'
import { onRealtimeEvent } from '@/core/realtime/realtimeClient'
import { pushToast } from '@/core/toast/toastService'
import { useAccountStore } from '@/modules/account/useAccountStore'
import type { WalletBalance } from '../wallet.types'
import { useWalletStore, type WalletViewTab } from './useWalletStore'
import { buildBalanceColumns, buildLedgerColumns } from './walletTableColumns'

export interface WalletDepositHooks {
  getDepositingAsset: () => string | null
  onDepositAsset: (asset: string) => void | Promise<void>
}

let isRealtimeBound = false
const translateKey = (key: string): string => i18n.global.t(key)

function upsertBalancesInStore(
  walletStore: ReturnType<typeof useWalletStore>,
  updatedItems: WalletBalance[],
): void {
  const nextMap = new Map<string, WalletBalance>()

  for (const existing of walletStore.balances) {
    nextMap.set(existing.asset.toUpperCase(), existing)
  }

  for (const item of updatedItems) {
    nextMap.set(item.asset.toUpperCase(), item)
  }

  walletStore.balances = Array.from(nextMap.values()).sort(
    (left, right) => right.estimatedUsdtValue - left.estimatedUsdtValue,
  )
}

async function loadWalletBalances(
  walletStore: ReturnType<typeof useWalletStore>,
  isAuthenticated: boolean,
): Promise<void> {
  if (!isAuthenticated) {
    walletStore.balances = []
    walletStore.ledgers = []

    return
  }

  walletStore.isLoading = true

  try {
    const items = await walletApi.fetchBalances()

    walletStore.balances = items
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)
  } finally {
    walletStore.isLoading = false
  }
}

async function loadWalletLedgers(
  walletStore: ReturnType<typeof useWalletStore>,
  isAuthenticated: boolean,
  asset?: string,
): Promise<void> {
  if (!isAuthenticated) {
    walletStore.ledgers = []

    return
  }

  walletStore.isLoadingLedgers = true

  try {
    const items = await walletApi.fetchLedgers(asset)

    walletStore.ledgers = items
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)
  } finally {
    walletStore.isLoadingLedgers = false
  }
}

function createWalletUiActions(
  walletStore: ReturnType<typeof useWalletStore>,
  router: Router | null,
) {
  return {
    setBalances: (items: WalletBalance[]): void => {
      walletStore.balances = items
    },
    upsertBalances: (items: WalletBalance[]): void => {
      upsertBalancesInStore(walletStore, items)
    },
    setActiveTab: (tab: WalletViewTab): void => {
      walletStore.activeTab = tab
    },
    handleTabChange: (nextTab: string): void => {
      walletStore.activeTab = nextTab as WalletViewTab
    },
    navigateToLogin: (): void => {
      if (router) {
        void router.push('/login')
      }
    },
    navigateToRegister: (): void => {
      if (router) {
        void router.push('/register')
      }
    },
  }
}

function createWalletViewDerived(
  walletStore: ReturnType<typeof useWalletStore>,
  depositHooks: WalletDepositHooks | undefined,
  router: Router | null,
) {
  const walletTabs = computed(() => [
    { key: 'balances', label: i18n.global.t('wallet.balancesTab') },
    {
      key: 'ledgers',
      label: i18n.global.t('wallet.ledgersTab'),
      badgeCount: walletStore.ledgers.length,
    },
  ])

  const balanceColumns = computed(() =>
    buildBalanceColumns(translateKey, {
      getDepositingAsset: () => depositHooks?.getDepositingAsset() ?? null,
      onDepositAsset: (asset) => {
        void depositHooks?.onDepositAsset(asset)
      },
      onNavigateTrade: (asset) => {
        if (router) {
          void router.push(`/trade/${asset}_USDT`)
        }
      },
    }),
  )

  const ledgerColumns = computed(() => buildLedgerColumns(translateKey))

  return {
    walletTabs,
    balanceColumns,
    ledgerColumns,
  }
}

export function useWalletAction(depositHooks?: WalletDepositHooks) {
  const router = getCurrentInstance() ? useRouter() : null
  const walletStore = useWalletStore()
  const accountStore = useAccountStore()

  function bindWalletRealtime(): void {
    if (isRealtimeBound) {
      return
    }

    isRealtimeBound = true
    onRealtimeEvent<WalletBalance[]>('BalanceUpdated', (updatedBalances) => {
      upsertBalancesInStore(walletStore, updatedBalances)
    })
  }

  async function fetchBalances(): Promise<void> {
    await loadWalletBalances(walletStore, accountStore.isAuthenticated)
  }

  async function fetchLedgers(asset?: string): Promise<void> {
    await loadWalletLedgers(walletStore, accountStore.isAuthenticated, asset)
  }

  function initializeWalletOverview(): void {
    bindWalletRealtime()
    void fetchBalances()
    void fetchLedgers()
  }

  function bindWalletTabSync(): void {
    watch(
      () => walletStore.activeTab,
      (tab) => {
        if (tab === 'ledgers') {
          void fetchLedgers()
        } else {
          void fetchBalances()
        }
      },
    )
  }

  return {
    ...createWalletViewDerived(walletStore, depositHooks, router),
    bindWalletRealtime,
    initializeWalletOverview,
    bindWalletTabSync,
    fetchBalances,
    fetchLedgers,
    ...createWalletUiActions(walletStore, router),
  }
}
