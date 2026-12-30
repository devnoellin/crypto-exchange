<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import UiBadge from '@/components/badge/UiBadge.vue'

interface Props {
  side: string
}

const props = defineProps<Props>()
const { t } = useI18n()

function isBuySide(): boolean {
  return props.side.toLowerCase() === 'buy'
}
</script>

<template>
  <UiBadge :tone="isBuySide() ? 'buy' : 'sell'">
    {{ isBuySide() ? t('trade.buy') : t('trade.sell') }}
  </UiBadge>
</template>
