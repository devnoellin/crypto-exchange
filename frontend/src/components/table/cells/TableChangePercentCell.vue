<script setup lang="ts">
import { computed } from 'vue'
import { formatSignedPercent } from '@/core/utils/format'

interface Props {
  percent: number
  isPill?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  isPill: true,
})

const displayClass = computed(() => {
  const isPositive = props.percent > 0
  const isNegative = props.percent < 0

  if (props.isPill) {
    if (isPositive) {
      return 'rounded bg-trade-buy-soft px-2 py-0.5 text-trade-buy border border-trade-buy/30'
    }

    if (isNegative) {
      return 'rounded bg-trade-sell-soft px-2 py-0.5 text-trade-sell border border-trade-sell/30'
    }

    return 'rounded bg-surface-elevated px-2 py-0.5 text-content-secondary border border-line'
  }

  if (isPositive) {
    return 'text-trade-buy'
  }

  if (isNegative) {
    return 'text-trade-sell'
  }

  return 'text-content-secondary'
})
</script>

<template>
  <span class="numeric inline-block font-semibold" :class="displayClass">
    {{ formatSignedPercent(props.percent) }}
  </span>
</template>
