<script setup lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import UiTabs from '@/components/tab/UiTabs.vue'
import { KLINE_INTERVALS } from '@/core/config/appConfig'
import { formatPrice, formatQuantity } from '@/core/utils/format'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import DepthChartView from '@/modules/orderBook/depthChart/DepthChartView.vue'
import { useKlineChart } from './useKlineChart'
import { useKlineChartAction } from './useKlineChartAction'
import { useKlineChartStore } from './useKlineChartStore'

const { t } = useI18n()
const marketStore = useMarketStore()
const klineChartStore = useKlineChartStore()
const klineChartAction = useKlineChartAction()

const chartContainerRef = ref<HTMLElement | null>(null)

useKlineChart(chartContainerRef)

const chartModeTabs = computed(() => [
  { key: 'kline', label: t('market.klineTab') },
  { key: 'depth', label: t('market.depthTab') },
])
</script>

<template>
  <section class="tech-panel flex flex-col overflow-hidden">
    <div class="flex flex-wrap items-center justify-between gap-2 border-b border-line px-3 py-2">
      <div class="flex flex-wrap items-center gap-1">
        <template v-if="klineChartStore.activeChartMode === 'kline'">
          <button
            v-for="interval in KLINE_INTERVALS"
            :key="interval"
            type="button"
            class="numeric rounded px-2 py-1 text-[11px] font-medium transition-all"
            :class="
              klineChartStore.activeInterval === interval
                ? 'bg-brand/25 text-brand-cyan shadow-glow-cyan'
                : 'text-content-secondary hover:bg-surface-elevated hover:text-content-primary'
            "
            @click="klineChartAction.changeKlineInterval(interval)"
          >
            {{ interval }}
          </button>

          <span class="mx-1 h-3.5 w-px bg-line" />

          <button
            type="button"
            class="numeric rounded px-1.5 py-0.5 text-[10px] font-medium transition-opacity"
            :class="klineChartStore.maVisibility.ma7 ? 'bg-brand-cyan/15 text-brand-cyan' : 'text-content-muted opacity-55'"
            @click="klineChartAction.toggleKlineIndicator('ma7')"
          >
            MA7
          </button>
          <button
            type="button"
            class="numeric rounded px-1.5 py-0.5 text-[10px] font-medium transition-opacity"
            :class="klineChartStore.maVisibility.ma25 ? 'bg-brand/20 text-brand' : 'text-content-muted opacity-55'"
            @click="klineChartAction.toggleKlineIndicator('ma25')"
          >
            MA25
          </button>
          <button
            type="button"
            class="numeric rounded px-1.5 py-0.5 text-[10px] font-medium transition-opacity"
            :class="klineChartStore.maVisibility.ma99 ? 'bg-purple-500/20 text-purple-400' : 'text-content-muted opacity-55'"
            @click="klineChartAction.toggleKlineIndicator('ma99')"
          >
            MA99
          </button>
          <button
            type="button"
            class="numeric rounded px-1.5 py-0.5 text-[10px] font-medium transition-opacity"
            :class="klineChartStore.maVisibility.ema ? 'bg-brand/25 text-brand-light' : 'text-content-muted opacity-55'"
            @click="klineChartAction.toggleKlineIndicator('ema')"
          >
            EMA
          </button>
          <button
            type="button"
            class="numeric rounded px-1.5 py-0.5 text-[10px] font-medium transition-opacity"
            :class="klineChartStore.maVisibility.boll ? 'bg-brand-cyan/20 text-brand-cyan' : 'text-content-muted opacity-55'"
            @click="klineChartAction.toggleKlineIndicator('boll')"
          >
            BOLL
          </button>
        </template>
      </div>

      <UiTabs
        :model-value="klineChartStore.activeChartMode"
        :items="chartModeTabs"
        variant="pill"
        @update:model-value="klineChartAction.handleModeTabChange"
      />
    </div>

    <template v-if="klineChartStore.activeChartMode === 'kline'">
      <!-- 十字準星即時 OHLCV + MA 讀數列 -->
      <div
        v-if="klineChartStore.klineReadoutBar"
        class="numeric flex flex-wrap items-center gap-x-3 gap-y-1 border-b border-line/60 bg-surface-card/90 px-3 py-1 text-[10px]"
      >
        <span class="text-content-muted">
          O <strong class="text-content-primary">{{ formatPrice(klineChartStore.klineReadoutBar.open, marketStore.pricePrecision) }}</strong>
        </span>
        <span class="text-content-muted">
          H <strong class="text-trade-buy">{{ formatPrice(klineChartStore.klineReadoutBar.high, marketStore.pricePrecision) }}</strong>
        </span>
        <span class="text-content-muted">
          L <strong class="text-trade-sell">{{ formatPrice(klineChartStore.klineReadoutBar.low, marketStore.pricePrecision) }}</strong>
        </span>
        <span class="text-content-muted">
          C <strong class="text-content-primary">{{ formatPrice(klineChartStore.klineReadoutBar.close, marketStore.pricePrecision) }}</strong>
        </span>
        <span class="text-content-muted">
          V <strong class="text-content-secondary">{{ formatQuantity(klineChartStore.klineReadoutBar.volume, marketStore.qtyPrecision) }}</strong>
        </span>
        <span v-if="klineChartStore.maVisibility.ma7 && klineChartStore.latestMaValues.ma7 !== null" class="text-brand-cyan">
          MA(7): {{ formatPrice(klineChartStore.latestMaValues.ma7, marketStore.pricePrecision) }}
        </span>
        <span v-if="klineChartStore.maVisibility.ma25 && klineChartStore.latestMaValues.ma25 !== null" class="text-brand">
          MA(25): {{ formatPrice(klineChartStore.latestMaValues.ma25, marketStore.pricePrecision) }}
        </span>
        <span v-if="klineChartStore.maVisibility.ma99 && klineChartStore.latestMaValues.ma99 !== null" class="text-purple-400">
          MA(99): {{ formatPrice(klineChartStore.latestMaValues.ma99, marketStore.pricePrecision) }}
        </span>
      </div>

      <div ref="chartContainerRef" class="h-[344px] w-full" />
    </template>

    <DepthChartView v-else />
  </section>
</template>
