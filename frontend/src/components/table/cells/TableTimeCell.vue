<script setup lang="ts">
import { computed } from 'vue'
import { formatDateTime, formatTimeOnly } from '@/core/utils/format'

interface Props {
  timestamp: string
  isTimeOnly?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  isTimeOnly: false,
})

const formatted = computed(() => {
  if (props.isTimeOnly) {
    return formatTimeOnly(props.timestamp)
  }

  return formatDateTime(props.timestamp)
})
</script>

<template>
  <span class="numeric text-content-secondary">
    {{ formatted }}
  </span>
</template>
