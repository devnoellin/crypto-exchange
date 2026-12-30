export const PRESET_DEPOSIT_USDT = 10_000
export const PRESET_DEPOSIT_BTC = 0.2
export const PRESET_DEPOSIT_ETH = 2
export const PRESET_DEPOSIT_SOL = 20
export const PRESET_DEPOSIT_BNB = 10
export const PRESET_DEPOSIT_DOGE = 5_000
export const DEFAULT_FALLBACK_DEPOSIT_AMOUNT = 1_000

export interface DepositPresetOption {
  asset: string
  amount: number
  label: string
}

export const DEPOSIT_PRESET_OPTIONS: readonly DepositPresetOption[] = [
  { asset: 'USDT', amount: PRESET_DEPOSIT_USDT, label: '10,000 USDT' },
  { asset: 'BTC', amount: PRESET_DEPOSIT_BTC, label: '0.2 BTC' },
  { asset: 'ETH', amount: PRESET_DEPOSIT_ETH, label: '2 ETH' },
  { asset: 'SOL', amount: PRESET_DEPOSIT_SOL, label: '20 SOL' },
  { asset: 'BNB', amount: PRESET_DEPOSIT_BNB, label: '10 BNB' },
  { asset: 'DOGE', amount: PRESET_DEPOSIT_DOGE, label: '5,000 DOGE' },
]

export const DEFAULT_DEPOSIT_AMOUNTS: Record<string, number> = {
  USDT: PRESET_DEPOSIT_USDT,
  BTC: PRESET_DEPOSIT_BTC,
  ETH: PRESET_DEPOSIT_ETH,
  SOL: PRESET_DEPOSIT_SOL,
  BNB: PRESET_DEPOSIT_BNB,
  DOGE: PRESET_DEPOSIT_DOGE,
}
