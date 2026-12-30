<script setup lang="ts">
import { computed } from 'vue'
import { formatPrice } from '@/core/utils/format'

export type PriceTone = 'neutral' | 'buy' | 'sell' | 'cyan'

interface Props {
  value: number
  precision?: number
  prefix?: string
  suffix?: string
  tone?: PriceTone
}

const props = withDefaults(defineProps<Props>(), {
  precision: 2,
  prefix: '',
  suffix: '',
  tone: 'neutral',
})

const TONE_CLASS_MAP: Record<PriceTone, string> = {
  neutral: 'text-content-primary',
  buy: 'text-trade-buy',
  sell: 'text-trade-sell',
  cyan: 'text-brand-cyan',
}

const formattedText = computed(() => {
  return `${props.prefix}${formatPrice(props.value, props.precision)}${props.suffix}`
})
</script>

<template>
  <span class="numeric font-medium" :class="TONE_CLASS_MAP[props.tone]">
    {{ formattedText }}
  </span>
</template>
