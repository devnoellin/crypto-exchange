<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import UiBadge, { type BadgeTone } from '@/components/badge/UiBadge.vue'

interface Props {
  status: string
}

const props = defineProps<Props>()
const { t } = useI18n()

const STATUS_TONE_MAP: Record<string, BadgeTone> = {
  Open: 'cyan',
  PartiallyFilled: 'warning',
  PendingTrigger: 'brand',
  Filled: 'buy',
  Cancelled: 'neutral',
}

const badgeTone = computed<BadgeTone>(() => STATUS_TONE_MAP[props.status] ?? 'neutral')

const statusLabel = computed(() => {
  const key = `order.statusMap.${props.status}`

  return t(key)
})
</script>

<template>
  <UiBadge :tone="badgeTone">
    {{ statusLabel }}
  </UiBadge>
</template>
