<script setup lang="ts">
import { CheckCircle2, AlertCircle, Info, AlertTriangle, X } from 'lucide-vue-next'

export type UiToastVariant = 'success' | 'error' | 'info' | 'warning'

export interface UiToastItem {
  id: number
  variant: UiToastVariant
  message: string
}

interface Props {
  toasts: UiToastItem[]
}

defineProps<Props>()

const emit = defineEmits<{
  dismiss: [id: number]
}>()

const VARIANT_BORDER_MAP: Record<UiToastVariant, string> = {
  success: 'border-trade-buy-solid/50 bg-surface-elevated text-trade-buy-light',
  error: 'border-trade-sell-solid/55 bg-surface-elevated text-trade-sell-light',
  info: 'border-brand-light/50 bg-surface-elevated text-brand-light',
  warning: 'border-status-warning/50 bg-surface-elevated text-status-warning-light',
}

const ICON_MAP = {
  success: CheckCircle2,
  error: AlertCircle,
  info: Info,
  warning: AlertTriangle,
}
</script>

<template>
  <Teleport to="body">
    <div class="pointer-events-none fixed right-4 top-16 z-[70] flex w-80 flex-col gap-2">
      <div
        v-for="item in toasts"
        :key="item.id"
        class="pointer-events-auto flex items-start gap-2.5 rounded-md border px-3.5 py-2.5 shadow-panel backdrop-blur"
        :class="VARIANT_BORDER_MAP[item.variant]"
      >
        <component :is="ICON_MAP[item.variant]" class="mt-0.5 h-4 w-4 shrink-0" />
        <span class="flex-1 text-xs leading-5 text-content-primary">{{ item.message }}</span>
        <button
          type="button"
          class="text-content-muted hover:text-content-primary"
          @click="emit('dismiss', item.id)"
        >
          <X class="h-3.5 w-3.5" />
        </button>
      </div>
    </div>
  </Teleport>
</template>
