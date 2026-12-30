import { httpClient } from '@/core/http/httpClient'
import type { PortfolioAnalytics } from '@/modules/analytics/analytics.types'

export const analyticsApi = {
  fetchPortfolio(): Promise<PortfolioAnalytics> {
    return httpClient.get<PortfolioAnalytics>('/analytics/portfolio')
  },
}
