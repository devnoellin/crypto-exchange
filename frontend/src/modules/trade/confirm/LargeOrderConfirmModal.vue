<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { ShieldAlert } from 'lucide-vue-next'
import UiBadge from '@/components/badge/UiBadge.vue'
import UiButton from '@/components/button/UiButton.vue'
import UiModal from '@/components/dialog/UiModal.vue'
import { formatPrice, formatQuantity } from '@/core/utils/format'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { DEFAULT_PRICE_PRECISION } from '../tradeCalculators'
import { useLargeOrderConfirmAction } from './useLargeOrderConfirmAction'
import { useLargeOrderConfirmStore } from './useLargeOrderConfirmStore'

const { t } = useI18n()
const marketStore = useMarketStore()
const confirmStore = useLargeOrderConfirmStore()
const confirmAction = useLargeOrderConfirmAction()
</script>

<template>
  <UiModal
    :is-open="confirmStore.isConfirmModalOpen"
    :title="t('trade.confirmOrderTitle')"
    @close="confirmAction.cancelPendingConfirmation()"
  >
    <div v-if="confirmStore.pendingConfirmation" class="space-y-3 text-xs">
      <div
        class="flex items-start gap-2 rounded border border-status-warning/45 bg-status-warning-soft p-2.5 text-status-warning-light"
      >
        <ShieldAlert class="mt-0.5 h-4 w-4 shrink-0 text-status-warning" />
        <span>{{ t('trade.confirmOrderDesc') }}</span>
      </div>

      <div class="space-y-2 rounded-md border border-line bg-surface-elevated p-3">
        <div class="flex justify-between">
          <span class="text-content-muted">{{ t('order.pair') }}</span>
          <span class="font-semibold text-content-primary">
            {{ confirmStore.pendingConfirmation.symbol.replace('_', '/') }}
          </span>
        </div>
        <div class="flex justify-between">
          <span class="text-content-muted">{{ t('order.side') }}</span>
          <UiBadge :tone="confirmStore.pendingConfirmation.side === 'Buy' ? 'buy' : 'sell'">
            {{
              confirmStore.pendingConfirmation.side === 'Buy' ? t('trade.buy') : t('trade.sell')
            }}
          </UiBadge>
        </div>
        <div v-if="confirmStore.pendingConfirmation.stopPrice" class="flex justify-between">
          <span class="text-content-muted">{{ t('trade.stopPrice') }}</span>
          <span class="numeric text-brand-cyan">
            {{
              formatPrice(
                confirmStore.pendingConfirmation.stopPrice,
                marketStore.pricePrecision,
              )
            }}
            {{ marketStore.quoteAsset }}
          </span>
        </div>
        <div class="flex justify-between">
          <span class="text-content-muted">{{ t('trade.price') }}</span>
          <span class="numeric text-content-primary">
            {{
              confirmStore.pendingConfirmation.price
                ? `${formatPrice(confirmStore.pendingConfirmation.price, marketStore.pricePrecision)} ${marketStore.quoteAsset}`
                : t('trade.market')
            }}
          </span>
        </div>
        <div class="flex justify-between">
          <span class="text-content-muted">{{ t('trade.amount') }}</span>
          <span class="numeric text-content-primary">
            {{ formatQuantity(confirmStore.pendingConfirmation.quantity, marketStore.qtyPrecision) }}
            {{ marketStore.baseAsset }}
          </span>
        </div>
        <div class="flex justify-between border-t border-line pt-2">
          <span class="text-content-muted">{{ t('trade.total') }}</span>
          <span class="numeric font-bold text-brand-cyan">
            {{
              formatPrice(
                confirmStore.pendingConfirmation.estimatedTotalUsdt,
                DEFAULT_PRICE_PRECISION,
              )
            }}
            {{ marketStore.quoteAsset }}
          </span>
        </div>
        <div class="flex justify-between">
          <span class="text-content-muted">{{ t('trade.estimatedFee') }}</span>
          <span class="numeric text-content-secondary">
            {{ confirmStore.pendingConfirmation.estimatedFeeText }}
          </span>
        </div>
      </div>
    </div>

    <template #footer>
      <div class="flex justify-end gap-2">
        <UiButton variant="secondary" size="sm" @click="confirmAction.cancelPendingConfirmation()">
          {{ t('common.cancel') }}
        </UiButton>
        <UiButton
          :variant="confirmStore.pendingConfirmation?.side === 'Buy' ? 'buy' : 'sell'"
          size="sm"
          @click="confirmAction.confirmPendingOrder()"
        >
          {{ t('trade.confirmSubmit') }}
        </UiButton>
      </div>
    </template>
  </UiModal>
</template>
