import { walletApi } from '@/api/walletApi'
import { i18n } from '@/core/i18n'
import { pushToast } from '@/core/toast/toastService'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useWalletAction } from '../overview/useWalletAction'
import { useWalletStore } from '../overview/useWalletStore'
import { DEFAULT_DEPOSIT_AMOUNTS, DEFAULT_FALLBACK_DEPOSIT_AMOUNT } from '../walletPresets'
import { useDepositStore } from './useDepositStore'

function resolveDefaultDepositAmount(asset: string): number {
  return DEFAULT_DEPOSIT_AMOUNTS[asset.toUpperCase()] ?? DEFAULT_FALLBACK_DEPOSIT_AMOUNT
}

async function executeDepositRequest(
  asset: string,
  amount: number,
  depositStore: ReturnType<typeof useDepositStore>,
  walletStore: ReturnType<typeof useWalletStore>,
  walletAction: ReturnType<typeof useWalletAction>,
): Promise<void> {
  depositStore.selectedAsset = asset
  depositStore.amountDraft = String(amount)
  depositStore.depositingAsset = asset

  try {
    const updated = await walletApi.depositAssets({ asset, amount })

    walletAction.upsertBalances([updated])
    await walletAction.fetchBalances()
    if (walletStore.activeTab === 'ledgers') {
      await walletAction.fetchLedgers()
    }

    pushToast('success', i18n.global.t('wallet.depositSuccess', { amount, asset }))
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)
  } finally {
    depositStore.depositingAsset = null
  }
}

export function useDepositAction() {
  const depositStore = useDepositStore()
  const accountStore = useAccountStore()
  const walletStore = useWalletStore()
  const walletAction = useWalletAction()

  function openDepositModal(asset?: string): void {
    if (asset) {
      const normalized = asset.toUpperCase()

      depositStore.selectedAsset = normalized
      depositStore.amountDraft = String(resolveDefaultDepositAmount(normalized))
    }

    depositStore.isDepositModalOpen = true
  }

  function closeDepositModal(): void {
    depositStore.isDepositModalOpen = false
  }

  function selectPreset(asset: string, amount: number): void {
    depositStore.selectedAsset = asset.toUpperCase()
    depositStore.amountDraft = String(amount)
  }

  function setAmountDraft(value: string): void {
    depositStore.amountDraft = value
  }

  function setDepositingAsset(asset: string | null): void {
    depositStore.depositingAsset = asset
  }

  function getDepositingAsset(): string | null {
    return depositStore.depositingAsset
  }

  async function submitDeposit(asset?: string, customAmount?: number): Promise<void> {
    if (!accountStore.isAuthenticated) {
      pushToast('warning', i18n.global.t('trade.loginToTrade'))

      return
    }

    const normalizedAsset = (asset ?? depositStore.selectedAsset).toUpperCase()
    const amount = customAmount ?? resolveDefaultDepositAmount(normalizedAsset)

    await executeDepositRequest(normalizedAsset, amount, depositStore, walletStore, walletAction)
  }

  return {
    openDepositModal,
    closeDepositModal,
    selectPreset,
    setAmountDraft,
    setDepositingAsset,
    getDepositingAsset,
    submitDeposit,
  }
}
