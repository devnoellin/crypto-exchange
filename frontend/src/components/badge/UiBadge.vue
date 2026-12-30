<script setup lang="ts">
export type BadgeTone = 'brand' | 'cyan' | 'buy' | 'sell' | 'warning' | 'neutral'

interface Props {
  tone?: BadgeTone
  hasPulseDot?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  tone: 'neutral',
  hasPulseDot: false,
})

const TONE_CLASS_MAP: Record<BadgeTone, string> = {
  brand: 'bg-brand/15 text-brand-light border-brand/45',
  cyan: 'bg-brand-light/15 text-brand-light border-brand-light/40',
  buy: 'bg-trade-buy-soft text-trade-buy-light border-trade-buy-solid/45',
  sell: 'bg-trade-sell-soft text-trade-sell-light border-trade-sell-solid/45',
  warning: 'bg-status-warning-soft text-status-warning-light border-status-warning/45',
  neutral: 'bg-surface-elevated text-content-secondary border-line',
}

const DOT_CLASS_MAP: Record<BadgeTone, string> = {
  brand: 'bg-brand-blue',
  cyan: 'bg-brand-light',
  buy: 'bg-trade-buy-solid',
  sell: 'bg-trade-sell-solid',
  warning: 'bg-status-warning',
  neutral: 'bg-content-muted',
}
</script>

<template>
  <span
    class="inline-flex items-center gap-1.5 rounded border px-2 py-0.5 text-[11px] font-medium"
    :class="TONE_CLASS_MAP[props.tone]"
  >
    <span
      v-if="props.hasPulseDot"
      class="h-1.5 w-1.5 animate-pulse rounded-full"
      :class="DOT_CLASS_MAP[props.tone]"
    />
    <slot />
  </span>
</template>
