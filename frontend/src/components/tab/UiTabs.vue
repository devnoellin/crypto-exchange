<script setup lang="ts">
export interface TabOption {
  key: string
  label: string
  badgeCount?: number
}

interface Props {
  modelValue: string
  items: TabOption[]
  variant?: 'underline' | 'pill'
}

const props = withDefaults(defineProps<Props>(), {
  variant: 'underline',
})

const emit = defineEmits<{
  'update:modelValue': [key: string]
}>()

function handleSelect(key: string): void {
  emit('update:modelValue', key)
}
</script>

<template>
  <div
    v-if="props.variant === 'underline'"
    class="flex items-center gap-4 border-b border-line px-1"
  >
    <button
      v-for="item in props.items"
      :key="item.key"
      type="button"
      class="relative pb-2.5 pt-1 text-xs font-medium transition-colors"
      :class="
        props.modelValue === item.key
          ? 'text-brand-cyan'
          : 'text-content-secondary hover:text-content-primary'
      "
      @click="handleSelect(item.key)"
    >
      <span>{{ item.label }}</span>
      <span
        v-if="item.badgeCount !== undefined && item.badgeCount > 0"
        class="numeric ml-1 rounded bg-brand/20 px-1.5 py-0.5 text-[10px] text-brand-cyan"
      >
        {{ item.badgeCount }}
      </span>
      <span
        v-if="props.modelValue === item.key"
        class="absolute bottom-0 left-0 right-0 h-0.5 rounded-full bg-gradient-to-r from-brand to-brand-light shadow-glow-blue"
      />
    </button>
  </div>

  <div v-else class="inline-flex rounded-md border border-line bg-surface-base p-0.5">
    <button
      v-for="item in props.items"
      :key="item.key"
      type="button"
      class="rounded px-3 py-1 text-xs font-medium transition-all"
      :class="
        props.modelValue === item.key
          ? 'bg-brand text-white shadow-glow-blue'
          : 'text-content-secondary hover:text-content-primary'
      "
      @click="handleSelect(item.key)"
    >
      {{ item.label }}
    </button>
  </div>
</template>
