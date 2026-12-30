<script setup lang="ts">
import { onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { ArrowDownToLine, Wallet } from 'lucide-vue-next'
import UiBadge from '@/components/badge/UiBadge.vue'
import UiButton from '@/components/button/UiButton.vue'
import UiTabs from '@/components/tab/UiTabs.vue'
import UiTable from '@/components/table/UiTable.vue'
import { formatPrice } from '@/core/utils/format'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useDepositAction } from '../deposit/useDepositAction'
import { useWalletAction } from './useWalletAction'
import { useWalletStore } from './useWalletStore'
import { LEDGER_TONE_MAP, USDT_BALANCE_PRECISION } from './walletTableColumns'

const { t } = useI18n()
const accountStore = useAccountStore()
const walletStore = useWalletStore()
const depositAction = useDepositAction()
const walletAction = useWalletAction({
  getDepositingAsset: depositAction.getDepositingAsset,
  onDepositAsset: depositAction.submitDeposit,
})

walletAction.bindWalletTabSync()

onMounted(() => {
  walletAction.initializeWalletOverview()
})
</script>

<template>
  <div class="mx-auto max-w-6xl space-y-5 p-6">
    <div class="flex flex-wrap items-center justify-between gap-4">
      <div>
        <h1 class="text-xl font-bold text-content-primary">{{ t('wallet.title') }}</h1>
        <p class="mt-1 text-xs text-content-secondary">{{ t('wallet.subtitle') }}</p>
      </div>
      <UiButton
        v-if="accountStore.isAuthenticated"
        variant="primary"
        @click="depositAction.openDepositModal()"
      >
        <ArrowDownToLine class="h-4 w-4" />
        {{ t('wallet.depositButton') }}
      </UiButton>
    </div>

    <div
      v-if="accountStore.isAuthenticated"
      class="tech-panel flex flex-wrap items-center justify-between gap-4 border-line-bright bg-gradient-to-r from-surface-card via-surface-elevated to-surface-card p-6"
    >
      <div>
        <div class="text-xs text-content-secondary">{{ t('wallet.totalEstimated') }}</div>
        <div class="numeric mt-1 text-3xl font-bold text-brand-cyan">
          ${{ formatPrice(walletStore.totalEstimatedUsdt, USDT_BALANCE_PRECISION) }}
        </div>
      </div>
      <div class="text-xs text-content-muted">
        {{ t('account.securityHint') }}
      </div>
    </div>

    <div v-if="accountStore.isAuthenticated" class="tech-panel overflow-hidden">
      <div class="border-b border-line px-3 pt-2">
        <UiTabs
          :model-value="walletStore.activeTab"
          :items="walletAction.walletTabs.value"
          @update:model-value="walletAction.handleTabChange"
        />
      </div>

      <UiTable
        v-if="walletStore.activeTab === 'balances'"
        :columns="walletAction.balanceColumns.value"
        :rows="walletStore.balances"
        row-key="asset"
        :is-loading="walletStore.isLoading"
      />

      <UiTable
        v-else
        :columns="walletAction.ledgerColumns.value"
        :rows="walletStore.ledgers"
        row-key="id"
        :page-size="15"
        is-exportable
        export-file-name="vertex-wallet-ledgers.csv"
        :is-loading="walletStore.isLoadingLedgers"
      >
        <template #cell-transactionType="{ row }">
          <UiBadge :tone="LEDGER_TONE_MAP[row.transactionType]">
            {{ t(`wallet.ledgerTypeMap.${row.transactionType}`) }}
          </UiBadge>
        </template>
      </UiTable>
    </div>

    <div v-else class="tech-panel flex flex-col items-center gap-4 p-12 text-center">
      <Wallet class="h-10 w-10 text-brand-cyan" />
      <p class="text-sm text-content-secondary">{{ t('trade.loginToTrade') }}</p>
      <div class="flex gap-3">
        <UiButton variant="primary" @click="walletAction.navigateToLogin()">
          {{ t('nav.login') }}
        </UiButton>
        <UiButton variant="secondary" @click="walletAction.navigateToRegister()">
          {{ t('nav.register') }}
        </UiButton>
      </div>
    </div>
  </div>
</template>
