<script setup lang="ts">
import { onMounted, onUnmounted, ref } from 'vue'
import { ChevronDown } from 'lucide-vue-next'

export interface DropdownOption {
  value: string
  label: string
  description?: string
}

interface Props {
  modelValue: string
  options: DropdownOption[]
  align?: 'left' | 'right'
}

const props = withDefaults(defineProps<Props>(), {
  align: 'right',
})

const emit = defineEmits<{
  'update:modelValue': [value: string]
}>()

const isOpen = ref(false)
const containerRef = ref<HTMLElement | null>(null)

function getSelectedLabel(): string {
  const matched = props.options.find((option) => option.value === props.modelValue)

  return matched?.label ?? props.modelValue
}

function handleToggle(): void {
  isOpen.value = !isOpen.value
}

function handleSelect(value: string): void {
  emit('update:modelValue', value)
  isOpen.value = false
}

function handleOutsideClick(event: MouseEvent): void {
  if (!containerRef.value) {
    return
  }

  if (!containerRef.value.contains(event.target as Node)) {
    isOpen.value = false
  }
}

onMounted(() => {
  document.addEventListener('click', handleOutsideClick)
})

onUnmounted(() => {
  document.removeEventListener('click', handleOutsideClick)
})
</script>

<template>
  <div ref="containerRef" class="relative inline-block">
    <button
      type="button"
      class="inline-flex h-8 items-center gap-1.5 rounded-md border border-line bg-surface-elevated px-2.5 text-xs font-medium text-content-primary transition-colors hover:border-line-bright hover:bg-surface-hover"
      @click="handleToggle"
    >
      <span>{{ getSelectedLabel() }}</span>
      <ChevronDown class="h-3.5 w-3.5 text-content-secondary" />
    </button>

    <div
      v-if="isOpen"
      class="absolute z-40 mt-1.5 min-w-[140px] rounded-md border border-line-bright bg-surface-elevated py-1 shadow-panel"
      :class="props.align === 'right' ? 'right-0' : 'left-0'"
    >
      <button
        v-for="option in props.options"
        :key="option.value"
        type="button"
        class="flex w-full items-center justify-between px-3 py-1.5 text-left text-xs transition-colors hover:bg-surface-hover"
        :class="
          option.value === props.modelValue
            ? 'font-semibold text-brand-cyan'
            : 'text-content-primary'
        "
        @click="handleSelect(option.value)"
      >
        <span>{{ option.label }}</span>
        <span v-if="option.description" class="text-[11px] text-content-muted">
          {{ option.description }}
        </span>
      </button>
    </div>
  </div>
</template>
