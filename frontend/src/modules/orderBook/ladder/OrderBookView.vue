<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import UiDropdown from '@/components/select/UiDropdown.vue'
import { formatPrice, formatQuantity } from '@/core/utils/format'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { computeBarWidth } from '../orderBookUtils'
import { useOrderBookAction } from './useOrderBookAction'
import { useOrderBookStore } from './useOrderBookStore'

const emit = defineEmits<{
  selectPrice: [price: number]
}>()

const { t } = useI18n()
const marketStore = useMarketStore()
const orderBookStore = useOrderBookStore()
const orderBookAction = useOrderBookAction()

orderBookAction.bindTickSizeSync()
</script>

<template>
  <section class="tech-panel flex h-full flex-col overflow-hidden">
    <div class="flex flex-wrap items-center justify-between gap-1.5 border-b border-line px-3 py-2">
      <div class="flex items-center gap-1">
        <button
          type="button"
          class="rounded px-1.5 py-0.5 text-[10px] transition-colors"
          :class="
            orderBookStore.orderBookDisplayMode === 'all'
              ? 'bg-brand/25 text-brand-cyan'
              : 'text-content-muted hover:text-content-primary'
          "
          @click="orderBookAction.setOrderBookMode('all')"
        >
          {{ t('market.allMode') }}
        </button>
        <button
          type="button"
          class="rounded px-1.5 py-0.5 text-[10px] transition-colors"
          :class="
            orderBookStore.orderBookDisplayMode === 'bids'
              ? 'bg-trade-buy-soft text-trade-buy'
              : 'text-content-muted hover:text-content-primary'
          "
          @click="orderBookAction.setOrderBookMode('bids')"
        >
          {{ t('market.bidsOnly') }}
        </button>
        <button
          type="button"
          class="rounded px-1.5 py-0.5 text-[10px] transition-colors"
          :class="
            orderBookStore.orderBookDisplayMode === 'asks'
              ? 'bg-trade-sell-soft text-trade-sell'
              : 'text-content-muted hover:text-content-primary'
          "
          @click="orderBookAction.setOrderBookMode('asks')"
        >
          {{ t('market.asksOnly') }}
        </button>
      </div>

      <UiDropdown
        :model-value="orderBookStore.selectedTickSize"
        :options="orderBookAction.tickSizeOptions.value"
        @update:model-value="orderBookAction.setOrderBookTickSize"
      />
    </div>

    <div class="grid grid-cols-3 px-3 py-1.5 text-[11px] text-content-muted">
      <span>{{ t('market.price') }} ({{ marketStore.quoteAsset }})</span>
      <span class="text-right">{{ t('market.amount') }} ({{ marketStore.baseAsset }})</span>
      <span class="text-right">{{ t('market.total') }}</span>
    </div>

    <!-- 賣盤 Asks -->
    <div
      v-if="orderBookStore.orderBookDisplayMode !== 'bids'"
      class="flex min-h-0 flex-1 flex-col overflow-hidden"
      :class="orderBookStore.orderBookDisplayMode === 'all' ? 'justify-end' : 'justify-start'"
    >
      <button
        v-for="level in orderBookAction.displayAsks.value"
        :key="`ask-${level.price}`"
        type="button"
        class="relative grid min-h-[22px] max-h-[28px] flex-1 grid-cols-3 items-center px-3 text-[11px] transition-colors hover:bg-surface-hover/70"
        @click="emit('selectPrice', level.price)"
      >
        <span
          class="pointer-events-none absolute inset-y-[1.5px] right-1 rounded-[2px] bg-gradient-to-l from-trade-sell-solid/25 via-trade-sell-solid/[0.12] to-transparent transition-[width] duration-150"
          :style="{ width: computeBarWidth(level.total, orderBookAction.maxAskDepthTotal.value) }"
        />
        <span class="numeric relative z-10 text-left font-medium text-trade-sell">
          {{ formatPrice(level.price, orderBookAction.orderBookDisplayDecimals.value) }}
        </span>
        <span class="numeric relative z-10 text-right text-content-primary">
          {{ formatQuantity(level.quantity, marketStore.qtyPrecision) }}
        </span>
        <span class="numeric relative z-10 text-right text-content-secondary">
          {{ formatQuantity(level.total, marketStore.qtyPrecision) }}
        </span>
      </button>
    </div>

    <!-- 中間最新成交價列（含跳價微閃動畫） -->
    <div
      class="flex shrink-0 items-center justify-between border-y border-line bg-surface-elevated/70 px-3 py-2"
      :class="marketStore.priceFlashClass"
    >
      <button
        type="button"
        class="numeric text-base font-bold transition-colors hover:opacity-80"
        :class="orderBookAction.spreadColorClass.value"
        @click="emit('selectPrice', marketStore.lastPrice)"
      >
        {{ formatPrice(marketStore.lastPrice, marketStore.pricePrecision) }}
      </button>
      <span class="numeric text-[11px] text-content-muted">
        ${{ formatPrice(marketStore.lastPrice, marketStore.pricePrecision) }}
      </span>
    </div>

    <!-- 買盤 Bids -->
    <div
      v-if="orderBookStore.orderBookDisplayMode !== 'asks'"
      class="flex min-h-0 flex-1 flex-col justify-start overflow-hidden"
    >
      <button
        v-for="level in orderBookAction.displayBids.value"
        :key="`bid-${level.price}`"
        type="button"
        class="relative grid min-h-[22px] max-h-[28px] flex-1 grid-cols-3 items-center px-3 text-[11px] transition-colors hover:bg-surface-hover/70"
        @click="emit('selectPrice', level.price)"
      >
        <span
          class="pointer-events-none absolute inset-y-[1.5px] right-1 rounded-[2px] bg-gradient-to-l from-trade-buy-solid/25 via-trade-buy-solid/[0.12] to-transparent transition-[width] duration-150"
          :style="{ width: computeBarWidth(level.total, orderBookAction.maxBidDepthTotal.value) }"
        />
        <span class="numeric relative z-10 text-left font-medium text-trade-buy">
          {{ formatPrice(level.price, orderBookAction.orderBookDisplayDecimals.value) }}
        </span>
        <span class="numeric relative z-10 text-right text-content-primary">
          {{ formatQuantity(level.quantity, marketStore.qtyPrecision) }}
        </span>
        <span class="numeric relative z-10 text-right text-content-secondary">
          {{ formatQuantity(level.total, marketStore.qtyPrecision) }}
        </span>
      </button>
    </div>

    <!-- 盤口買賣力道比例條 -->
    <div class="border-t border-line bg-surface-elevated/60 px-3 py-2">
      <div class="mb-1 flex items-center justify-between text-[10px]">
        <span class="numeric font-semibold text-trade-buy">
          B {{ orderBookAction.bidAskRatio.value.bidPercent }}%
        </span>
        <span class="text-content-muted">
          {{ t('market.bidPressure') }} / {{ t('market.askPressure') }}
        </span>
        <span class="numeric font-semibold text-trade-sell">
          {{ orderBookAction.bidAskRatio.value.askPercent }}% S
        </span>
      </div>
      <div class="flex h-1.5 w-full overflow-hidden rounded-full bg-surface-base">
        <div
          class="bg-trade-buy transition-all duration-300"
          :style="{ width: `${orderBookAction.bidAskRatio.value.bidPercent}%` }"
        />
        <div
          class="bg-trade-sell transition-all duration-300"
          :style="{ width: `${orderBookAction.bidAskRatio.value.askPercent}%` }"
        />
      </div>
    </div>
  </section>
</template>
