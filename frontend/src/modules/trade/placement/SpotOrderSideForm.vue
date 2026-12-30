<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import UiButton from '@/components/button/UiButton.vue'
import UiNumberInput from '@/components/input/UiNumberInput.vue'
import UiSlider from '@/components/input/UiSlider.vue'
import type { OrderSide, OrderType } from '@/core/types/tradeTypes'
import { DEFAULT_PRICE_PRECISION, formatPrice, formatQuantity } from '@/core/utils/format'

interface Props {
  side: OrderSide
  orderType: OrderType
  baseAsset: string
  quoteAsset: string
  pricePrecision: number
  qtyPrecision: number
  priceStep: number
  availableAmount: number
  stopPrice: string
  price: string
  quantity: string
  percent: number
  estimatedTotal: number
  estimatedFee: number
  isBalanceExceeded: boolean
  isAuthenticated: boolean
  isSubmitting: boolean
}

const props = defineProps<Props>()

const emit = defineEmits<{
  submit: []
  'go-login': []
  'update:stopPrice': [value: string]
  'update:price': [value: string]
  'update:quantity': [value: string]
  'update:percent': [value: number]
}>()

const { t } = useI18n()

const isBuy = computed(() => props.side === 'Buy')
const hotkeyTarget = computed(() => (isBuy.value ? 'buy-quantity' : 'sell-quantity'))
const sliderAccent = computed<'buy' | 'sell'>(() => (isBuy.value ? 'buy' : 'sell'))
const availableDisplayText = computed(() =>
  isBuy.value
    ? `${formatPrice(props.availableAmount, DEFAULT_PRICE_PRECISION)} ${props.quoteAsset}`
    : `${formatQuantity(props.availableAmount, props.qtyPrecision)} ${props.baseAsset}`,
)
const estimatedFeeDisplayText = computed(() =>
  isBuy.value
    ? `${formatQuantity(props.estimatedFee, props.qtyPrecision)} ${props.baseAsset}`
    : `${formatPrice(props.estimatedFee, DEFAULT_PRICE_PRECISION)} ${props.quoteAsset}`,
)
const isTotalBoxErrorHighlighted = computed(() => isBuy.value && props.isBalanceExceeded)
const submitButtonLabel = computed(() =>
  isBuy.value
    ? t('trade.submitBuy', { asset: props.baseAsset })
    : t('trade.submitSell', { asset: props.baseAsset }),
)
</script>

<template>
  <form class="flex flex-col gap-2.5" @submit.prevent="emit('submit')">
    <div class="flex items-center justify-between text-[11px]">
      <span class="text-content-muted">{{ t('trade.available') }}</span>
      <span class="numeric font-medium text-content-primary">
        {{ availableDisplayText }}
      </span>
    </div>

    <UiNumberInput
      v-if="props.orderType === 'StopLimit'"
      :model-value="props.stopPrice"
      :prefix-label="t('trade.stopPrice')"
      :suffix-unit="props.quoteAsset"
      :precision="props.pricePrecision"
      @update:model-value="emit('update:stopPrice', $event)"
    />

    <UiNumberInput
      v-if="props.orderType !== 'Market'"
      :model-value="props.price"
      :prefix-label="t('trade.price')"
      :suffix-unit="props.quoteAsset"
      :precision="props.pricePrecision"
      has-stepper
      :step="props.priceStep"
      @update:model-value="emit('update:price', $event)"
    />
    <div
      v-else
      class="flex h-9 items-center justify-between rounded-md border border-line bg-surface-base/70 px-3 text-xs text-content-muted"
    >
      <span>{{ t('trade.price') }}</span>
      <span>{{ t('trade.marketPriceHint') }}</span>
    </div>

    <div :data-hotkey-target="hotkeyTarget">
      <UiNumberInput
        :model-value="props.quantity"
        :prefix-label="t('trade.amount')"
        :suffix-unit="props.baseAsset"
        :precision="props.qtyPrecision"
        :has-error="props.isBalanceExceeded"
        @update:model-value="emit('update:quantity', $event)"
      />
    </div>

    <UiSlider
      :model-value="props.percent"
      :accent="sliderAccent"
      :is-disabled="!props.isAuthenticated"
      @update:model-value="emit('update:percent', $event)"
    />

    <div
      class="flex h-8 items-center justify-between rounded border px-2.5 text-xs"
      :class="
        isTotalBoxErrorHighlighted
          ? 'border-trade-sell/60 bg-trade-sell-soft/40'
          : 'border-line/70 bg-surface-base/50'
      "
    >
      <span class="text-content-muted">{{ t('trade.total') }}</span>
      <span
        class="numeric font-medium"
        :class="isTotalBoxErrorHighlighted ? 'text-trade-sell' : 'text-content-primary'"
      >
        {{ formatPrice(props.estimatedTotal, DEFAULT_PRICE_PRECISION) }} {{ props.quoteAsset }}
      </span>
    </div>

    <div class="flex items-center justify-between text-[10px]">
      <span v-if="props.isBalanceExceeded" class="text-trade-sell">
        {{ t('errors.INSUFFICIENT_BALANCE') }}
      </span>
      <span v-else class="text-content-muted">{{ t('trade.estimatedFee') }}</span>
      <span class="numeric text-content-secondary">
        {{ estimatedFeeDisplayText }}
      </span>
    </div>

    <UiButton
      v-if="props.isAuthenticated"
      type="submit"
      :variant="sliderAccent"
      size="md"
      is-block
      :is-loading="props.isSubmitting"
    >
      {{ submitButtonLabel }}
    </UiButton>
    <UiButton v-else variant="secondary" size="md" is-block @click="emit('go-login')">
      {{ t('trade.loginToTrade') }}
    </UiButton>
  </form>
</template>
