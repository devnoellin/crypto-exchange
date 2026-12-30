<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { ArrowDownToLine } from 'lucide-vue-next'
import UiButton from '@/components/button/UiButton.vue'
import UiModal from '@/components/dialog/UiModal.vue'
import { DEPOSIT_PRESET_OPTIONS } from '../walletPresets'
import { useDepositAction } from './useDepositAction'
import { useDepositStore } from './useDepositStore'

const { t } = useI18n()
const depositStore = useDepositStore()
const depositAction = useDepositAction()
</script>

<template>
  <UiModal
    :is-open="depositStore.isDepositModalOpen"
    :title="t('wallet.depositTitle')"
    :subtitle="t('wallet.depositDesc')"
    @close="depositAction.closeDepositModal()"
  >
    <div class="grid grid-cols-2 gap-3">
      <div
        v-for="option in DEPOSIT_PRESET_OPTIONS"
        :key="option.asset"
        class="flex flex-col justify-between rounded-md border border-line bg-surface-elevated p-3"
      >
        <div class="flex items-center justify-between">
          <span class="text-xs font-semibold text-content-primary">{{ option.asset }}</span>
          <ArrowDownToLine class="h-3.5 w-3.5 text-brand-cyan" />
        </div>
        <div class="numeric my-2 text-sm font-bold text-brand-cyan">+{{ option.label }}</div>
        <UiButton
          variant="secondary"
          size="xs"
          is-block
          :is-loading="depositStore.depositingAsset === option.asset"
          @click="depositAction.submitDeposit(option.asset, option.amount)"
        >
          {{ t('wallet.depositAsset') }}
        </UiButton>
      </div>
    </div>
  </UiModal>
</template>
