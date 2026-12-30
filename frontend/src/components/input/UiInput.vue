<script setup lang="ts">
interface Props {
  modelValue: string
  label?: string
  type?: 'text' | 'email' | 'password' | 'search'
  placeholder?: string
  errorMessage?: string
  isDisabled?: boolean
  autocomplete?: string
}

const props = withDefaults(defineProps<Props>(), {
  label: '',
  type: 'text',
  placeholder: '',
  errorMessage: '',
  isDisabled: false,
  autocomplete: 'off',
})

const emit = defineEmits<{
  'update:modelValue': [value: string]
}>()

function handleInput(event: Event): void {
  const target = event.target as HTMLInputElement

  emit('update:modelValue', target.value)
}
</script>

<template>
  <div class="flex flex-col gap-1.5">
    <label v-if="props.label" class="text-xs font-medium text-content-secondary">
      {{ props.label }}
    </label>
    <div
      class="flex h-10 items-center gap-2 rounded-md border bg-surface-elevated px-3 transition-colors"
      :class="
        props.errorMessage
          ? 'border-trade-sell focus-within:border-trade-sell focus-within:ring-2 focus-within:ring-trade-sell/40'
          : 'border-line focus-within:border-brand focus-within:shadow-glow-blue focus-within:ring-2 focus-within:ring-brand/40'
      "
    >
      <slot name="prefix" />
      <input
        :type="props.type"
        :value="props.modelValue"
        :placeholder="props.placeholder"
        :disabled="props.isDisabled"
        :autocomplete="props.autocomplete"
        class="w-full bg-transparent text-sm text-content-primary placeholder:text-content-muted focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50"
        @input="handleInput"
      />
      <slot name="suffix" />
    </div>
    <p v-if="props.errorMessage" class="text-xs text-trade-sell">
      {{ props.errorMessage }}
    </p>
  </div>
</template>
