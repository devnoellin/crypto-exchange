export interface WalletBalance {
  asset: string
  available: number
  locked: number
  total: number
  estimatedUsdtValue: number
}

export type WalletLedgerType =
  | 'InitialGrant'
  | 'Deposit'
  | 'OrderFreeze'
  | 'OrderUnfreeze'
  | 'TradeDebit'
  | 'TradeCredit'
  | 'TradeFee'
  | 'GridBotFreeze'
  | 'GridBotUnfreeze'
  | 'GridBotProfit'

export interface WalletLedgerRecord {
  id: string
  asset: string
  transactionType: WalletLedgerType
  amount: number
  availableAfter: number
  lockedAfter: number
  referenceId: string
  createdAt: string
}

export interface DepositPayload {
  asset: string
  amount?: number
}
