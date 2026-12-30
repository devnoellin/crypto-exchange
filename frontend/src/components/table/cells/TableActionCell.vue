<script setup lang="ts">
import UiButton, { type ButtonVariant } from '@/components/button/UiButton.vue'

export interface TableRowAction {
  key: string
  label: string
  variant?: ButtonVariant
  isLoading?: boolean
  isDisabled?: boolean
  onClick: () => void
}

interface Props {
  actions: TableRowAction[]
}

const props = defineProps<Props>()

function handleActionClick(action: TableRowAction, event: MouseEvent): void {
  event.stopPropagation()
  action.onClick()
}
</script>

<template>
  <div class="inline-flex items-center justify-end gap-1.5">
    <UiButton
      v-for="action in props.actions"
      :key="action.key"
      :variant="action.variant ?? 'secondary'"
      size="xs"
      :is-loading="action.isLoading"
      :is-disabled="action.isDisabled"
      @click="handleActionClick(action, $event)"
    >
      {{ action.label }}
    </UiButton>
  </div>
</template>
