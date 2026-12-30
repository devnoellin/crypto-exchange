import { computed } from 'vue'
import { analyticsApi } from '@/api/analyticsApi'
import { i18n } from '@/core/i18n'
import { pushToast } from '@/core/toast/toastService'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { buildPositionColumns } from './analyticsTableColumns'
import { useAnalyticsStore } from './useAnalyticsStore'

const translateKey = (key: string): string => i18n.global.t(key)

export function useAnalyticsAction() {
  const analyticsStore = useAnalyticsStore()
  const accountStore = useAccountStore()
  const positionColumns = computed(() => buildPositionColumns(translateKey))

  async function fetchPortfolioAnalytics(): Promise<void> {
    if (!accountStore.isAuthenticated) {
      analyticsStore.report = null

      return
    }

    analyticsStore.isLoading = true

    try {
      const report = await analyticsApi.fetchPortfolio()

      analyticsStore.report = report
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

      pushToast('error', message)
    } finally {
      analyticsStore.isLoading = false
    }
  }

  return {
    positionColumns,
    fetchPortfolioAnalytics,
  }
}
