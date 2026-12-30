import { httpClient } from '@/core/http/httpClient'
import type { DepositPayload, WalletBalance, WalletLedgerRecord } from '@/modules/wallet/wallet.types'

const DEFAULT_WALLET_LEDGERS_LIMIT = 80

export const walletApi = {
  fetchBalances(): Promise<WalletBalance[]> {
    return httpClient.get<WalletBalance[]>('/wallets/balances')
  },
  fetchLedgers(asset?: string, limit = DEFAULT_WALLET_LEDGERS_LIMIT): Promise<WalletLedgerRecord[]> {
    return httpClient.get<WalletLedgerRecord[]>('/wallets/ledgers', {
      ...(asset ? { asset } : {}),
      limit,
    })
  },
  depositAssets(payload: DepositPayload): Promise<WalletBalance> {
    return httpClient.post<WalletBalance>('/wallets/deposit', payload)
  },
}
