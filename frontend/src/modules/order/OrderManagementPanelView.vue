<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import UiButton from '@/components/button/UiButton.vue'
import UiModal from '@/components/dialog/UiModal.vue'
import UiTabs from '@/components/tab/UiTabs.vue'
import UiTable from '@/components/table/UiTable.vue'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useOrderStore } from './useOrderStore'
import { useOrderAction } from './useOrderAction'

interface Props {
  activeSymbol: string
}

const props = defineProps<Props>()
const { t } = useI18n()
const router = useRouter()
const accountStore = useAccountStore()
const orderStore = useOrderStore()
const orderAction = useOrderAction()

orderAction.bindOrderLifecycle(() => props.activeSymbol)
</script>

<template>
  <section class="tech-panel flex flex-col overflow-hidden">
    <div class="flex flex-wrap items-center justify-between gap-2 border-b border-line px-3 pt-2">
      <UiTabs
        :model-value="orderStore.activeTab"
        :items="orderAction.tabs.value"
        @update:model-value="orderAction.handleTabChange"
      />

      <div class="mb-2 flex items-center gap-3">
        <UiButton
          v-if="orderAction.canCancelAllOpenOrders.value"
          variant="danger"
          size="xs"
          :is-loading="orderStore.isCancellingAll"
          @click="orderAction.openCancelAllModal()"
        >
          {{ t('order.cancelAll') }}
        </UiButton>

        <label class="flex cursor-pointer items-center gap-1.5 text-xs text-content-secondary">
          <input
            type="checkbox"
            :checked="orderStore.isOnlyCurrentSymbol"
            class="rounded border-line bg-surface-elevated accent-brand"
            @change="orderAction.handleToggleFilter"
          />
          <span>{{ t('order.onlyCurrentSymbol') }}</span>
        </label>
      </div>
    </div>

    <div
      v-if="!accountStore.isAuthenticated"
      class="flex flex-col items-center justify-center gap-3 py-10 text-xs text-content-secondary"
    >
      <span>{{ t('order.loginPrompt') }}</span>
      <div class="flex gap-2">
        <UiButton variant="primary" size="sm" @click="router.push('/login')">
          {{ t('nav.login') }}
        </UiButton>
        <UiButton variant="secondary" size="sm" @click="router.push('/register')">
          {{ t('nav.register') }}
        </UiButton>
      </div>
    </div>

    <div v-else>
      <UiTable
        v-if="orderStore.activeTab === 'open'"
        :columns="orderAction.openOrderColumns.value"
        :rows="orderStore.openOrders"
        row-key="id"
        is-compact
        max-height-class="max-h-72"
        :is-loading="orderStore.isLoading"
      />
      <UiTable
        v-else-if="orderStore.activeTab === 'history'"
        :columns="orderAction.historyOrderColumns.value"
        :rows="orderStore.orderHistory"
        row-key="id"
        is-compact
        :page-size="10"
        is-exportable
        export-file-name="vertex-order-history.csv"
        max-height-class="max-h-72"
        :is-loading="orderStore.isLoading"
      />
      <UiTable
        v-else
        :columns="orderAction.userTradeColumns.value"
        :rows="orderStore.userTrades"
        row-key="id"
        is-compact
        :page-size="10"
        is-exportable
        export-file-name="vertex-trade-history.csv"
        max-height-class="max-h-72"
        :is-loading="orderStore.isLoading"
      />
    </div>

    <UiModal
      :is-open="orderStore.isCancelAllModalOpen"
      :title="t('order.cancelAllTitle')"
      @close="orderAction.closeCancelAllModal()"
    >
      <p class="text-xs leading-6 text-content-secondary">
        {{ t('order.cancelAllConfirmDesc') }}
      </p>
      <template #footer>
        <div class="flex justify-end gap-2">
          <UiButton variant="secondary" size="sm" @click="orderAction.closeCancelAllModal()">
            {{ t('common.cancel') }}
          </UiButton>
          <UiButton
            variant="danger"
            size="sm"
            :is-loading="orderStore.isCancellingAll"
            @click="orderAction.confirmCancelAllOrders(props.activeSymbol)"
          >
            {{ t('common.confirm') }}
          </UiButton>
        </div>
      </template>
    </UiModal>
  </section>
</template>
