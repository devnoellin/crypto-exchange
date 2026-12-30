<script setup lang="ts">
interface Props {
  modelValue: number
  accent?: 'brand' | 'buy' | 'sell'
  isDisabled?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  accent: 'brand',
  isDisabled: false,
})

const emit = defineEmits<{
  'update:modelValue': [value: number]
}>()

const PERCENT_MIN = 0
const PERCENT_QUARTER = 25
const PERCENT_HALF = 50
const PERCENT_THREE_QUARTERS = 75
const PERCENT_MAX = 100
const PERCENT_STOPS = [
  PERCENT_MIN,
  PERCENT_QUARTER,
  PERCENT_HALF,
  PERCENT_THREE_QUARTERS,
  PERCENT_MAX,
] as const

const FILL_CLASS_MAP: Record<'brand' | 'buy' | 'sell', string> = {
  brand: 'bg-gradient-to-r from-brand to-brand-light',
  buy: 'bg-gradient-to-r from-trade-buy-deep to-trade-buy-solid',
  sell: 'bg-gradient-to-r from-trade-sell-deep to-trade-sell-solid',
}

const NODE_CLASS_MAP: Record<'brand' | 'buy' | 'sell', string> = {
  brand: 'bg-brand-blue border-brand-light/80',
  buy: 'bg-trade-buy-solid border-trade-buy-light/80',
  sell: 'bg-trade-sell-solid border-trade-sell-light/80',
}

function handleRangeInput(event: Event): void {
  const target = event.target as HTMLInputElement

  emit('update:modelValue', Number(target.value))
}

function handleSelectStop(stop: number): void {
  if (props.isDisabled) {
    return
  }

  emit('update:modelValue', stop)
}
</script>

<template>
  <div class="flex flex-col gap-1.5 py-1" :class="props.isDisabled ? 'opacity-45' : ''">
    <div class="relative flex h-4 items-center">
      <div class="h-1 w-full overflow-hidden rounded-full bg-surface-elevated">
        <div
          class="h-full transition-all duration-100"
          :class="FILL_CLASS_MAP[props.accent]"
          :style="{ width: `${props.modelValue}%` }"
        />
      </div>
      <div class="pointer-events-none absolute inset-x-0 flex items-center justify-between">
        <span
          v-for="stop in PERCENT_STOPS"
          :key="stop"
          class="h-2.5 w-2.5 rotate-45 border transition-colors"
          :class="
            props.modelValue >= stop
              ? NODE_CLASS_MAP[props.accent]
              : 'border-line-bright bg-surface-card'
          "
        />
      </div>
      <input
        type="range"
        min="0"
        max="100"
        step="1"
        :value="props.modelValue"
        :disabled="props.isDisabled"
        class="absolute inset-0 h-full w-full cursor-pointer opacity-0 disabled:cursor-not-allowed"
        @input="handleRangeInput"
      />
    </div>
    <div class="flex items-center justify-between">
      <button
        v-for="stop in PERCENT_STOPS"
        :key="stop"
        type="button"
        :disabled="props.isDisabled"
        class="numeric text-[10px] transition-colors"
        :class="
          props.modelValue === stop
            ? 'font-semibold text-brand-cyan'
            : 'text-content-muted hover:text-content-secondary'
        "
        @click="handleSelectStop(stop)"
      >
        {{ stop }}%
      </button>
    </div>
  </div>
</template>
