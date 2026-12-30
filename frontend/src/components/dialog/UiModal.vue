<script setup lang="ts">
import { onMounted, onUnmounted, useId } from 'vue'
import { useI18n } from 'vue-i18n'
import { X } from 'lucide-vue-next'

interface Props {
  isOpen: boolean
  title: string
  subtitle?: string
  maxWidthClass?: string
}

const props = withDefaults(defineProps<Props>(), {
  subtitle: '',
  maxWidthClass: 'max-w-md',
})

const emit = defineEmits<{
  close: []
}>()

const { t } = useI18n()
const titleId = useId()

function handleKeydown(event: KeyboardEvent): void {
  if (event.key === 'Escape' && props.isOpen) {
    emit('close')
  }
}

onMounted(() => {
  window.addEventListener('keydown', handleKeydown)
})

onUnmounted(() => {
  window.removeEventListener('keydown', handleKeydown)
})
</script>

<template>
  <Teleport to="body">
    <div
      v-if="props.isOpen"
      class="fixed inset-0 z-50 flex items-center justify-center bg-black/75 p-4 backdrop-blur-sm"
      @click.self="emit('close')"
    >
      <div
        role="dialog"
        aria-modal="true"
        :aria-labelledby="titleId"
        class="w-full rounded-lg border border-line-bright bg-surface-card shadow-panel"
        :class="props.maxWidthClass"
      >
        <div class="flex items-start justify-between border-b border-line px-5 py-4">
          <div>
            <h3 :id="titleId" class="text-base font-semibold text-content-primary">
              {{ props.title }}
            </h3>
            <p v-if="props.subtitle" class="mt-0.5 text-xs text-content-secondary">
              {{ props.subtitle }}
            </p>
          </div>
          <button
            type="button"
            :aria-label="t('common.close')"
            class="rounded p-1 text-content-muted transition-colors hover:bg-surface-elevated hover:text-content-primary focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-cyan/70"
            @click="emit('close')"
          >
            <X class="h-4 w-4" />
          </button>
        </div>

        <div class="px-5 py-4">
          <slot />
        </div>

        <div v-if="$slots.footer" class="border-t border-line px-5 py-3">
          <slot name="footer" />
        </div>
      </div>
    </div>
  </Teleport>
</template>
