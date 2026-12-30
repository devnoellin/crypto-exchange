import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { computeDonutSegments, computeEquityCurveGeometry } from './analyticsChartGeometry'
import type { PortfolioAnalytics } from './analytics.types'

export const useAnalyticsStore = defineStore('analytics', () => {
  const report = ref<PortfolioAnalytics | null>(null)
  const isLoading = ref(false)

  const donutSegments = computed(() => computeDonutSegments(report.value?.positions ?? []))
  const equityCurveGeometry = computed(() =>
    computeEquityCurveGeometry(report.value?.equityCurve ?? []),
  )

  return {
    report,
    isLoading,
    donutSegments,
    equityCurveGeometry,
  }
})
