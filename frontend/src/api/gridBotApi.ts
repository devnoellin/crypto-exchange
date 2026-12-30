import { httpClient } from '@/core/http/httpClient'
import type { CreateGridBotPayload, GridBotRecord } from '@/modules/gridBot/gridBot.types'

export const gridBotApi = {
  fetchBots(): Promise<GridBotRecord[]> {
    return httpClient.get<GridBotRecord[]>('/grid-bots')
  },
  createBot(payload: CreateGridBotPayload): Promise<GridBotRecord> {
    return httpClient.post<GridBotRecord>('/grid-bots', payload)
  },
  stopBot(botId: string): Promise<GridBotRecord> {
    return httpClient.post<GridBotRecord>(`/grid-bots/${botId}/stop`)
  },
}
