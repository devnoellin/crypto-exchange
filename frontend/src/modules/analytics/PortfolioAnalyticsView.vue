<script setup lang="ts">
import { onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { BarChart3, RefreshCw } from 'lucide-vue-next'
import UiButton from '@/components/button/UiButton.vue'
import UiTable from '@/components/table/UiTable.vue'
import { formatPrice } from '@/core/utils/format'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { USDT_DISPLAY_PRECISION } from './analyticsTableColumns'
import { useAnalyticsStore } from './useAnalyticsStore'
import { useAnalyticsAction } from './useAnalyticsAction'

const { t } = useI18n()
const router = useRouter()
const accountStore = useAccountStore()
const analyticsStore = useAnalyticsStore()
const analyticsAction = useAnalyticsAction()

onMounted(() => {
  analyticsAction.fetchPortfolioAnalytics()
})
</script>

<template>
  <div class="mx-auto max-w-6xl space-y-5 p-6">
    <div class="flex flex-wrap items-center justify-between gap-4">
      <div>
        <h1 class="text-xl font-bold text-content-primary">{{ t('analytics.title') }}</h1>
        <p class="mt-1 text-xs text-content-secondary">{{ t('analytics.subtitle') }}</p>
      </div>
      <UiButton
        v-if="accountStore.isAuthenticated"
        variant="secondary"
        size="sm"
        :is-loading="analyticsStore.isLoading"
        @click="analyticsAction.fetchPortfolioAnalytics()"
      >
        <RefreshCw class="h-3.5 w-3.5" />
        Refresh
      </UiButton>
    </div>

    <template v-if="accountStore.isAuthenticated && analyticsStore.report">
      <!-- 4 KPI 科技卡片 -->
      <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div class="tech-panel p-4">
          <div class="text-xs text-content-muted">{{ t('analytics.totalEquity') }}</div>
          <div class="numeric mt-1.5 text-2xl font-bold text-brand-cyan">
            ${{ formatPrice(analyticsStore.report.totalEquityUsdt, USDT_DISPLAY_PRECISION) }}
          </div>
          <div class="mt-1 text-[11px] text-content-secondary">
            {{ t('analytics.totalTrades', { count: analyticsStore.report.totalTradesCount }) }}
          </div>
        </div>

        <div class="tech-panel p-4">
          <div class="text-xs text-content-muted">{{ t('analytics.unrealizedPnl') }}</div>
          <div
            class="numeric mt-1.5 text-2xl font-bold"
            :class="analyticsStore.report.totalUnrealizedPnlUsdt >= 0 ? 'text-trade-buy' : 'text-trade-sell'"
          >
            {{ analyticsStore.report.totalUnrealizedPnlUsdt >= 0 ? '+' : '' }}${{
              formatPrice(analyticsStore.report.totalUnrealizedPnlUsdt, USDT_DISPLAY_PRECISION)
            }}
          </div>
        </div>

        <div class="tech-panel p-4">
          <div class="text-xs text-content-muted">{{ t('analytics.realizedPnl') }}</div>
          <div
            class="numeric mt-1.5 text-2xl font-bold"
            :class="analyticsStore.report.totalRealizedPnlUsdt >= 0 ? 'text-trade-buy' : 'text-trade-sell'"
          >
            {{ analyticsStore.report.totalRealizedPnlUsdt >= 0 ? '+' : '' }}${{
              formatPrice(analyticsStore.report.totalRealizedPnlUsdt, USDT_DISPLAY_PRECISION)
            }}
          </div>
        </div>

        <div class="tech-panel p-4">
          <div class="text-xs text-content-muted">{{ t('analytics.winRateAndFees') }}</div>
          <div class="numeric mt-1.5 text-2xl font-bold text-content-primary">
            {{ analyticsStore.report.winRatePercent.toFixed(1) }}%
          </div>
          <div class="numeric mt-1 text-[11px] text-content-secondary">
            Fees: ${{ formatPrice(analyticsStore.report.totalFeesPaidUsdt, USDT_DISPLAY_PRECISION) }}
          </div>
        </div>
      </div>

      <!-- 圖表區：資產配置環形圖 + 權益曲線 -->
      <div class="grid gap-4 lg:grid-cols-12">
        <div class="tech-panel flex flex-col justify-between p-5 lg:col-span-5">
          <h2 class="mb-4 text-xs font-semibold text-brand-cyan">
            {{ t('analytics.allocationChart') }}
          </h2>
          <div class="flex flex-wrap items-center justify-around gap-4">
            <svg viewBox="0 0 144 144" class="h-36 w-36 -rotate-90">
              <circle cx="72" cy="72" r="56" fill="none" stroke="#102145" stroke-width="16" />
              <circle
                v-for="segment in analyticsStore.donutSegments"
                :key="segment.asset"
                cx="72"
                cy="72"
                r="56"
                fill="none"
                :stroke="segment.color"
                stroke-width="16"
                :stroke-dasharray="segment.dashArray"
                :stroke-dashoffset="segment.dashOffset"
              />
            </svg>

            <div class="space-y-2">
              <div
                v-for="segment in analyticsStore.donutSegments"
                :key="`legend-${segment.asset}`"
                class="flex items-center justify-between gap-4 text-xs"
              >
                <div class="flex items-center gap-2">
                  <span
                    class="h-2.5 w-2.5 rounded-full"
                    :style="{ backgroundColor: segment.color }"
                  />
                  <span class="font-medium text-content-primary">{{ segment.asset }}</span>
                </div>
                <span class="numeric text-content-secondary">{{ segment.percent.toFixed(1) }}%</span>
              </div>
            </div>
          </div>
        </div>

        <div class="tech-panel flex flex-col justify-between p-5 lg:col-span-7">
          <h2 class="mb-3 text-xs font-semibold text-brand-cyan">
            {{ t('analytics.equityCurveChart') }}
          </h2>
          <svg
            v-if="analyticsStore.equityCurveGeometry"
            :viewBox="`0 0 ${analyticsStore.equityCurveGeometry.width} ${analyticsStore.equityCurveGeometry.height}`"
            class="h-44 w-full"
          >
            <defs>
              <linearGradient id="vertexEquityFill" x1="0" y1="0" x2="0" y2="1">
                <stop offset="0%" stop-color="#3B74CC" stop-opacity="0.30" />
                <stop offset="100%" stop-color="#3B74CC" stop-opacity="0.02" />
              </linearGradient>
            </defs>
            <path :d="analyticsStore.equityCurveGeometry.areaPath" fill="url(#vertexEquityFill)" />
            <path :d="analyticsStore.equityCurveGeometry.linePath" fill="none" stroke="#7BA4E0" stroke-width="2" />
            <g v-for="coord in analyticsStore.equityCurveGeometry.coords" :key="coord.label">
              <circle :cx="coord.x" :cy="coord.y" r="3.5" fill="#255EB8" stroke="#7BA4E0" stroke-width="1.5" />
              <text
                :x="coord.x"
                :y="analyticsStore.equityCurveGeometry.height - 4"
                text-anchor="middle"
                fill="#64748B"
                font-size="10"
                font-family="JetBrains Mono, monospace"
              >
                {{ coord.label }}
              </text>
            </g>
          </svg>
        </div>
      </div>

      <!-- 持倉成本與盈虧明細 UiTable -->
      <div class="tech-panel overflow-hidden">
        <div class="border-b border-line px-4 py-3 text-xs font-semibold text-brand-cyan">
          {{ t('analytics.positionsTable') }}
        </div>
        <UiTable
          :columns="analyticsAction.positionColumns.value"
          :rows="analyticsStore.report.positions"
          row-key="asset"
          :is-loading="analyticsStore.isLoading"
        />
      </div>
    </template>

    <div
      v-else-if="!accountStore.isAuthenticated"
      class="tech-panel flex flex-col items-center gap-4 p-12 text-center"
    >
      <BarChart3 class="h-10 w-10 text-brand-cyan" />
      <p class="text-sm text-content-secondary">{{ t('trade.loginToTrade') }}</p>
      <div class="flex gap-3">
        <UiButton variant="primary" @click="router.push('/login')">{{ t('nav.login') }}</UiButton>
        <UiButton variant="secondary" @click="router.push('/register')">
          {{ t('nav.register') }}
        </UiButton>
      </div>
    </div>
  </div>
</template>
