<script setup lang="ts">
import { computed } from 'vue'

interface Props {
  filled: number
  total: number
}

const props = defineProps<Props>()

const percentage = computed(() => {
  if (props.total <= 0) {
    return 0
  }

  return Math.min(100, Math.round((props.filled / props.total) * 100))
})
</script>

<template>
  <div class="inline-flex min-w-[92px] items-center gap-2">
    <div class="h-1.5 flex-1 overflow-hidden rounded-full bg-surface-elevated">
      <div
        class="h-full rounded-full bg-gradient-to-r from-brand to-brand-light transition-all"
        :style="{ width: `${percentage}%` }"
      />
    </div>
    <span class="numeric w-8 text-right text-[11px] text-content-secondary">
      {{ percentage }}%
    </span>
  </div>
</template>
