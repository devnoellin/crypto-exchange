<script setup lang="ts">
import { onMounted, onUnmounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { Bell, Plus, Trash2 } from 'lucide-vue-next'
import UiBadge from '@/components/badge/UiBadge.vue'
import UiButton from '@/components/button/UiButton.vue'
import UiInput from '@/components/input/UiInput.vue'
import UiNumberInput from '@/components/input/UiNumberInput.vue'
import UiDropdown from '@/components/select/UiDropdown.vue'
import { formatPrice } from '@/core/utils/format'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { ALERT_DISPLAY_PRECISION, TARGET_PRICE_INPUT_PRECISION } from './alert.types'
import { useAlertStore } from './useAlertStore'
import { useAlertAction } from './useAlertAction'

const { t } = useI18n()
const accountStore = useAccountStore()
const marketStore = useMarketStore()
const alertStore = useAlertStore()
const alertAction = useAlertAction()

const containerRef = ref<HTMLElement | null>(null)

alertAction.bindAlertLifecycle()

onMounted(() => {
  alertAction.bindOutsideClick(containerRef)
})

onUnmounted(() => {
  alertAction.unbindOutsideClick()
})
</script>

<template>
  <div v-if="accountStore.isAuthenticated" ref="containerRef" class="relative">
    <button
      type="button"
      class="relative inline-flex h-8 w-8 items-center justify-center rounded-md border border-line bg-surface-elevated text-content-secondary transition-colors hover:border-line-bright hover:text-brand-cyan"
      :title="t('alert.title')"
      @click="alertAction.toggleDropdown"
    >
      <Bell class="h-4 w-4" />
      <span
        v-if="alertStore.unreadCount > 0"
        class="numeric absolute -right-1 -top-1 flex h-4 min-w-[16px] items-center justify-center rounded-full bg-brand-cyan px-1 text-[10px] font-bold text-surface-base shadow-glow-cyan"
      >
        {{ alertStore.unreadCount }}
      </span>
    </button>

    <div
      v-if="alertStore.isDropdownOpen"
      class="absolute right-0 z-50 mt-2 w-80 rounded-lg border border-line-bright bg-surface-card p-3.5 shadow-panel"
    >
      <div class="mb-3 flex items-center justify-between border-b border-line pb-2">
        <span class="text-xs font-semibold text-brand-cyan">{{ t('alert.title') }}</span>
        <UiBadge tone="cyan">{{ alertStore.activeAlerts.length }}</UiBadge>
      </div>

      <!-- 快速新增警報 -->
      <div class="mb-3 space-y-2 rounded-md border border-line bg-surface-elevated/70 p-2.5">
        <div class="flex items-center justify-between gap-2">
          <UiDropdown
            :model-value="alertStore.form.selectedSymbol"
            :options="marketStore.symbolOptions"
            align="left"
            @update:model-value="alertAction.setSelectedSymbol"
          />
          <div class="inline-flex rounded border border-line bg-surface-base p-0.5 text-[10px]">
            <button
              type="button"
              class="rounded px-2 py-0.5 font-medium"
              :class="alertStore.form.condition === 'Above' ? 'bg-trade-buy text-surface-base' : 'text-content-muted'"
              @click="alertAction.setCondition('Above')"
            >
              {{ t('alert.conditionAbove') }}
            </button>
            <button
              type="button"
              class="rounded px-2 py-0.5 font-medium"
              :class="alertStore.form.condition === 'Below' ? 'bg-trade-sell text-white' : 'text-content-muted'"
              @click="alertAction.setCondition('Below')"
            >
              {{ t('alert.conditionBelow') }}
            </button>
          </div>
        </div>

        <UiNumberInput
          :model-value="alertStore.form.targetPrice"
          :prefix-label="t('alert.targetPrice')"
          suffix-unit="USDT"
          :precision="TARGET_PRICE_INPUT_PRECISION"
          @update:model-value="alertAction.setTargetPrice"
        />

        <UiInput
          :model-value="alertStore.form.note"
          :placeholder="t('alert.notePlaceholder')"
          @update:model-value="alertAction.setNote"
        />

        <UiButton
          variant="primary"
          size="xs"
          is-block
          :is-loading="alertStore.isSubmitting"
          @click="alertAction.submitAlertForm"
        >
          <Plus class="h-3.5 w-3.5" />
          {{ t('alert.addButton') }}
        </UiButton>
      </div>

      <!-- 警報清單 -->
      <div class="max-h-60 space-y-1.5 overflow-y-auto">
        <div
          v-if="alertStore.alerts.length === 0"
          class="py-6 text-center text-xs text-content-muted"
        >
          {{ t('alert.empty') }}
        </div>

        <div
          v-for="item in alertStore.alerts"
          :key="item.id"
          class="flex items-center justify-between gap-2 rounded border px-2.5 py-2 text-xs transition-colors hover:bg-surface-hover"
          :class="
            item.isTriggered
              ? 'border-brand-cyan/40 bg-brand-cyan/10'
              : 'border-line bg-surface-elevated/50'
          "
        >
          <button
            type="button"
            class="min-w-0 flex-1 text-left"
            @click="alertAction.jumpToSymbolTrade(item.symbol)"
          >
            <div class="flex items-center gap-1.5">
              <span class="font-semibold text-content-primary">
                {{ item.symbol.replace('_', '/') }}
              </span>
              <span
                class="numeric text-[11px] font-medium"
                :class="item.condition === 'Above' ? 'text-trade-buy' : 'text-trade-sell'"
              >
                {{ item.condition === 'Above' ? '≥' : '≤' }}
                {{ formatPrice(item.targetPrice, ALERT_DISPLAY_PRECISION) }}
              </span>
              <UiBadge v-if="item.isTriggered" tone="cyan">{{ t('alert.triggeredBadge') }}</UiBadge>
            </div>
            <div v-if="item.note" class="truncate text-[10px] text-content-muted">
              {{ item.note }}
            </div>
          </button>

          <button
            type="button"
            class="rounded p-1 text-content-muted hover:text-trade-sell"
            @click="alertAction.deleteAlert(item.id)"
          >
            <Trash2 class="h-3.5 w-3.5" />
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
