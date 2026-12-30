<script setup lang="ts">
import { computed } from 'vue'

export type ButtonVariant = 'primary' | 'buy' | 'sell' | 'secondary' | 'ghost' | 'danger'
export type ButtonSize = 'xs' | 'sm' | 'md' | 'lg'

interface Props {
  variant?: ButtonVariant
  size?: ButtonSize
  type?: 'button' | 'submit' | 'reset'
  isLoading?: boolean
  isDisabled?: boolean
  isBlock?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  variant: 'primary',
  size: 'md',
  type: 'button',
  isLoading: false,
  isDisabled: false,
  isBlock: false,
})

const VARIANT_CLASS_MAP: Record<ButtonVariant, string> = {
  primary:
    'bg-gradient-to-r from-brand to-brand-blue text-white hover:brightness-105 shadow-glow-blue border border-brand-light/30',
  buy: 'bg-gradient-to-r from-trade-buy-deep to-trade-buy-solid text-white font-semibold hover:brightness-105 shadow-glow-green border border-trade-buy-light/25',
  sell: 'bg-gradient-to-r from-trade-sell-deep to-trade-sell-solid text-white font-semibold hover:brightness-105 shadow-glow-red border border-trade-sell-light/25',
  secondary:
    'bg-surface-elevated text-content-primary hover:bg-surface-hover border border-line hover:border-line-bright',
  ghost:
    'bg-transparent text-content-secondary hover:text-content-primary hover:bg-surface-elevated border border-transparent',
  danger:
    'bg-trade-sell-soft text-trade-sell-light hover:bg-gradient-to-r hover:from-trade-sell-deep hover:to-trade-sell-solid hover:text-white border border-trade-sell-solid/40',
}

const SIZE_CLASS_MAP: Record<ButtonSize, string> = {
  xs: 'h-6 px-2 text-xs rounded',
  sm: 'h-8 px-3 text-xs rounded',
  md: 'h-9 px-4 text-sm rounded-md',
  lg: 'h-11 px-5 text-sm rounded-md',
}

const buttonClasses = computed(() => [
  'inline-flex items-center justify-center gap-1.5 font-medium transition-all duration-150 select-none',
  'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-cyan/70 focus-visible:ring-offset-1 focus-visible:ring-offset-surface-base disabled:opacity-45 disabled:cursor-not-allowed',
  VARIANT_CLASS_MAP[props.variant],
  SIZE_CLASS_MAP[props.size],
  props.isBlock ? 'w-full' : '',
])
</script>

<template>
  <button :type="props.type" :disabled="props.isDisabled || props.isLoading" :class="buttonClasses">
    <span
      v-if="props.isLoading"
      class="h-3.5 w-3.5 animate-spin rounded-full border-2 border-current border-t-transparent"
    />
    <slot />
  </button>
</template>
