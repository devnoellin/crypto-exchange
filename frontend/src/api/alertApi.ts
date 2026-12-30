import { httpClient } from '@/core/http/httpClient'
import type { CreatePriceAlertPayload, PriceAlertRecord } from '@/modules/alert/alert.types'

export const alertApi = {
  fetchAlerts(): Promise<PriceAlertRecord[]> {
    return httpClient.get<PriceAlertRecord[]>('/alerts')
  },
  createAlert(payload: CreatePriceAlertPayload): Promise<PriceAlertRecord> {
    return httpClient.post<PriceAlertRecord>('/alerts', payload)
  },
  deleteAlert(alertId: string): Promise<{ deleted: boolean }> {
    return httpClient.delete<{ deleted: boolean }>(`/alerts/${alertId}`)
  },
}
