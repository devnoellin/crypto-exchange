<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { formatPrice, formatQuantity, formatTimeOnly } from '@/core/utils/format'
import { useMarketStore } from './useMarketStore'

const { t } = useI18n()
const marketStore = useMarketStore()
</script>

<template>
  <section class="tech-panel flex flex-1 flex-col overflow-hidden">
    <div class="border-b border-line px-3 py-2">
      <h2 class="text-xs font-semibold text-content-primary">{{ t('market.recentTrades') }}</h2>
    </div>

    <div class="grid grid-cols-3 px-3 py-1.5 text-[11px] text-content-muted">
      <span>{{ t('market.price') }} ({{ marketStore.quoteAsset }})</span>
      <span class="text-right">{{ t('market.amount') }} ({{ marketStore.baseAsset }})</span>
      <span class="text-right">{{ t('market.time') }}</span>
    </div>

    <div class="max-h-72 flex-1 overflow-y-auto">
      <div
        v-for="trade in marketStore.recentTrades"
        :key="trade.id"
        class="grid grid-cols-3 items-center px-3 py-[3px] text-[11px] hover:bg-surface-hover/50"
      >
        <span
          class="numeric font-medium"
          :class="trade.side.toLowerCase() === 'buy' ? 'text-trade-buy' : 'text-trade-sell'"
        >
          {{ formatPrice(trade.price, marketStore.pricePrecision) }}
        </span>
        <span class="numeric text-right text-content-primary">
          {{ formatQuantity(trade.quantity, marketStore.qtyPrecision) }}
        </span>
        <span class="numeric text-right text-content-muted">
          {{ formatTimeOnly(trade.executedAt) }}
        </span>
      </div>
    </div>
  </section>
</template>
