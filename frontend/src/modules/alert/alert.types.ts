export const TARGET_PRICE_INPUT_PRECISION = 4
export const ALERT_DISPLAY_PRECISION = 2

export type AlertCondition = 'Above' | 'Below'

export interface PriceAlertRecord {
  id: string
  symbol: string
  condition: AlertCondition
  targetPrice: number
  note: string
  isTriggered: boolean
  triggeredPrice: number | null
  createdAt: string
  triggeredAt: string | null
}

export interface CreatePriceAlertPayload {
  symbol: string
  condition: AlertCondition
  targetPrice: number
  note?: string
}
