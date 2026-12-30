<script setup lang="ts">
import { onUnmounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { formatCompactVolume, formatPrice, formatSignedPercent } from '@/core/utils/format'
import { useMarketAction } from './useMarketAction'
import { useMarketStore } from './useMarketStore'

const { t } = useI18n()
const marketStore = useMarketStore()
const marketAction = useMarketAction()

marketAction.bindDocumentTitleSync()

onUnmounted(() => {
  marketAction.resetDocumentTitle()
})
</script>

<template>
  <div
    v-if="marketStore.activeTicker"
    class="tech-panel flex flex-wrap items-center gap-x-6 gap-y-2 px-4 py-2.5"
  >
    <div class="flex items-center gap-2.5 border-r border-line pr-5">
      <div
        class="flex h-8 w-8 items-center justify-center rounded-md border border-brand/40 bg-brand/15 text-xs font-bold text-brand-cyan shadow-glow-blue"
      >
        {{ marketStore.activeTicker.baseAsset.slice(0, 3) }}
      </div>
      <div>
        <div class="flex items-baseline gap-1">
          <span class="text-base font-bold text-content-primary">{{ marketStore.activeTicker.baseAsset }}</span>
          <span class="text-xs text-content-muted">/{{ marketStore.activeTicker.quoteAsset }}</span>
        </div>
        <span class="text-[10px] uppercase tracking-wider text-brand-cyan">
          {{ t('trade.spot') }}
        </span>
      </div>
    </div>

    <div class="flex flex-col rounded px-1.5 py-0.5" :class="marketStore.priceFlashClass">
      <span class="numeric text-lg font-bold leading-tight" :class="marketStore.priceColorClass">
        {{ formatPrice(marketStore.lastPrice, marketStore.pricePrecision) }}
      </span>
      <span class="numeric text-[11px] text-content-muted">
        ≈ ${{ formatPrice(marketStore.lastPrice, marketStore.pricePrecision) }}
      </span>
    </div>

    <div class="flex flex-col text-xs">
      <span class="text-[11px] text-content-muted">{{ t('market.change24h') }}</span>
      <span class="numeric font-medium" :class="marketStore.changeColorClass">
        {{ formatPrice(marketStore.activeTicker.priceChange24h, marketStore.pricePrecision) }}
        ({{ formatSignedPercent(marketStore.activeTicker.priceChangePercent24h) }})
      </span>
    </div>

    <div class="flex flex-col text-xs">
      <span class="text-[11px] text-content-muted">{{ t('market.high24h') }}</span>
      <span class="numeric font-medium text-content-primary">
        {{ formatPrice(marketStore.activeTicker.high24h, marketStore.pricePrecision) }}
      </span>
    </div>

    <div class="flex flex-col text-xs">
      <span class="text-[11px] text-content-muted">{{ t('market.low24h') }}</span>
      <span class="numeric font-medium text-content-primary">
        {{ formatPrice(marketStore.activeTicker.low24h, marketStore.pricePrecision) }}
      </span>
    </div>

    <div class="flex flex-col text-xs">
      <span class="text-[11px] text-content-muted">
        {{ t('market.volume24h') }} ({{ marketStore.activeTicker.baseAsset }})
      </span>
      <span class="numeric font-medium text-content-primary">
        {{ formatCompactVolume(marketStore.activeTicker.volume24h) }}
      </span>
    </div>

    <div class="flex flex-col text-xs">
      <span class="text-[11px] text-content-muted">{{ t('market.quoteVolume24h') }}</span>
      <span class="numeric font-medium text-content-primary">
        {{ formatCompactVolume(marketStore.activeTicker.quoteVolume24h) }}
      </span>
    </div>
  </div>
</template>
