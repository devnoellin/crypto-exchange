<script setup lang="ts">
import { Minus, Plus } from 'lucide-vue-next'

interface Props {
  modelValue: string
  prefixLabel?: string
  suffixUnit?: string
  placeholder?: string
  precision?: number
  isDisabled?: boolean
  hasError?: boolean
  hasStepper?: boolean
  step?: number
}

const props = withDefaults(defineProps<Props>(), {
  prefixLabel: '',
  suffixUnit: '',
  placeholder: '0.00',
  precision: undefined,
  isDisabled: false,
  hasError: false,
  hasStepper: false,
  step: 0,
})

const emit = defineEmits<{
  'update:modelValue': [value: string]
}>()

const DEFAULT_PRECISION = 4
const DECIMAL_BASE = 10
const MAX_AUTO_STEP_PRECISION = 4

function resolvePrecision(): number {
  return props.precision ?? DEFAULT_PRECISION
}

function sanitizeNumericInput(rawValue: string): string {
  const cleaned = rawValue.replace(/[^0-9.]/g, '')
  const dotParts = cleaned.split('.')

  if (dotParts.length <= 1) {
    return cleaned
  }

  const integerPart = dotParts[0] ?? ''
  const decimalPart = dotParts.slice(1).join('').slice(0, resolvePrecision())

  return `${integerPart}.${decimalPart}`
}

function handleInput(event: Event): void {
  const target = event.target as HTMLInputElement
  const sanitized = sanitizeNumericInput(target.value)

  if (target.value !== sanitized) {
    target.value = sanitized
  }

  emit('update:modelValue', sanitized)
}

function handleStep(direction: 1 | -1): void {
  if (props.isDisabled) {
    return
  }

  const precision = resolvePrecision()
  const autoStep = DECIMAL_BASE ** -Math.min(precision, MAX_AUTO_STEP_PRECISION)
  const effectiveStep = props.step > 0 ? props.step : autoStep
  const current = Number(props.modelValue) || 0
  const next = Math.max(0, current + direction * effectiveStep)

  emit('update:modelValue', next.toFixed(precision))
}
</script>

<template>
  <div
    class="flex h-9 items-center gap-1.5 rounded-md border bg-surface-elevated px-2.5 transition-colors"
    :class="[
      props.hasError
        ? 'border-trade-sell focus-within:border-trade-sell focus-within:ring-2 focus-within:ring-trade-sell/40'
        : 'border-line focus-within:border-brand focus-within:shadow-glow-blue focus-within:ring-2 focus-within:ring-brand/40',
      props.isDisabled ? 'opacity-60' : '',
    ]"
  >
    <span v-if="props.prefixLabel" class="shrink-0 text-xs text-content-muted">
      {{ props.prefixLabel }}
    </span>
    <input
      type="text"
      inputmode="decimal"
      :value="props.modelValue"
      :placeholder="props.placeholder"
      :disabled="props.isDisabled"
      class="numeric w-full bg-transparent text-right text-sm font-medium text-content-primary placeholder:text-content-muted focus-visible:outline-none disabled:cursor-not-allowed"
      @input="handleInput"
    />
    <span v-if="props.suffixUnit" class="shrink-0 text-xs font-medium text-content-secondary">
      {{ props.suffixUnit }}
    </span>
    <div v-if="props.hasStepper" class="ml-0.5 flex shrink-0 items-center gap-0.5">
      <button
        type="button"
        :disabled="props.isDisabled"
        class="flex h-5 w-5 items-center justify-center rounded border border-line bg-surface-card text-content-secondary transition-colors hover:border-line-bright hover:text-brand-cyan focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-cyan/70 disabled:opacity-40"
        @click="handleStep(-1)"
      >
        <Minus class="h-2.5 w-2.5" />
      </button>
      <button
        type="button"
        :disabled="props.isDisabled"
        class="flex h-5 w-5 items-center justify-center rounded border border-line bg-surface-card text-content-secondary transition-colors hover:border-line-bright hover:text-brand-cyan focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-cyan/70 disabled:opacity-40"
        @click="handleStep(1)"
      >
        <Plus class="h-2.5 w-2.5" />
      </button>
    </div>
  </div>
</template>
