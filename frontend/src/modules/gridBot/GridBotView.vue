<script setup lang="ts">
import { onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { Bot, Sparkles } from 'lucide-vue-next'
import UiBadge from '@/components/badge/UiBadge.vue'
import UiButton from '@/components/button/UiButton.vue'
import UiNumberInput from '@/components/input/UiNumberInput.vue'
import UiDropdown from '@/components/select/UiDropdown.vue'
import UiTable from '@/components/table/UiTable.vue'
import { formatPrice } from '@/core/utils/format'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { GRID_PRICE_PRECISION } from './gridBotTableColumns'
import { useGridBotStore } from './useGridBotStore'
import { useGridBotAction } from './useGridBotAction'

const { t } = useI18n()
const router = useRouter()
const accountStore = useAccountStore()
const marketStore = useMarketStore()
const gridBotStore = useGridBotStore()
const gridBotAction = useGridBotAction()

gridBotAction.bindGridBotSymbolSync()

onMounted(() => {
  void gridBotAction.initializeGridBotPage()
})
</script>

<template>
  <div class="mx-auto max-w-6xl space-y-5 p-6">
    <div>
      <h1 class="text-xl font-bold text-content-primary">{{ t('gridBot.title') }}</h1>
      <p class="mt-1 text-xs text-content-secondary">{{ t('gridBot.subtitle') }}</p>
    </div>

    <div class="grid gap-5 lg:grid-cols-12">
      <!-- 建立區間策略表單 -->
      <section class="tech-panel space-y-4 p-5 lg:col-span-4">
        <div class="flex items-center justify-between border-b border-line pb-3">
          <div class="flex items-center gap-2 text-sm font-semibold text-brand-cyan">
            <Bot class="h-4 w-4" />
            <span>{{ t('gridBot.createPanel') }}</span>
          </div>
          <UiDropdown
            :model-value="gridBotStore.selectedSymbol"
            :options="marketStore.tickerPairDropdownOptions"
            @update:model-value="gridBotAction.setSelectedSymbol"
          />
        </div>

        <div class="flex items-center justify-between text-xs">
          <span class="text-content-muted">{{ t('trade.available') }}</span>
          <span class="numeric font-medium text-content-primary">
            {{ formatPrice(gridBotAction.availableUsdt.value, GRID_PRICE_PRECISION) }} USDT
          </span>
        </div>

        <UiButton variant="secondary" size="xs" is-block @click="gridBotAction.applyRecommendedRange()">
          <Sparkles class="h-3.5 w-3.5 text-brand-cyan" />
          {{ t('gridBot.autoRange') }}
        </UiButton>

        <div class="space-y-3">
          <UiNumberInput
            :model-value="gridBotStore.lowerPrice"
            :prefix-label="t('gridBot.lowerPrice')"
            suffix-unit="USDT"
            :precision="gridBotAction.selectedPricePrecision.value"
            @update:model-value="gridBotAction.setLowerPrice"
          />

          <UiNumberInput
            :model-value="gridBotStore.upperPrice"
            :prefix-label="t('gridBot.upperPrice')"
            suffix-unit="USDT"
            :precision="gridBotAction.selectedPricePrecision.value"
            @update:model-value="gridBotAction.setUpperPrice"
          />

          <UiNumberInput
            :model-value="gridBotStore.gridCount"
            :prefix-label="t('gridBot.gridCount')"
            :precision="0"
            @update:model-value="gridBotAction.setGridCount"
          />

          <UiNumberInput
            :model-value="gridBotStore.investmentUsdt"
            :prefix-label="t('gridBot.investment')"
            suffix-unit="USDT"
            :precision="GRID_PRICE_PRECISION"
            @update:model-value="gridBotAction.setInvestmentUsdt"
          />
        </div>

        <div class="space-y-1.5 rounded-md border border-line bg-surface-elevated p-3 text-xs">
          <div class="flex justify-between">
            <span class="text-content-muted">{{ t('gridBot.gridStepPreview') }}</span>
            <span class="numeric text-content-primary">
              {{ formatPrice(gridBotAction.gridPreview.value.step, gridBotAction.selectedPricePrecision.value) }} USDT
            </span>
          </div>
          <div class="flex justify-between">
            <span class="text-content-muted">{{ t('gridBot.estProfitPerGrid') }}</span>
            <span class="numeric font-semibold text-trade-buy">
              ~{{ gridBotAction.gridPreview.value.estProfitPercent.toFixed(GRID_PRICE_PRECISION) }}%
            </span>
          </div>
        </div>

        <UiButton
          v-if="accountStore.isAuthenticated"
          variant="primary"
          size="md"
          is-block
          :is-loading="gridBotStore.isCreating"
          @click="gridBotAction.createBot()"
        >
          {{ t('gridBot.launchBot') }}
        </UiButton>
        <UiButton v-else variant="secondary" size="md" is-block @click="router.push('/login')">
          {{ t('trade.loginToTrade') }}
        </UiButton>
      </section>

      <!-- 量化策略運行列表 UiTable -->
      <section class="tech-panel flex flex-col overflow-hidden lg:col-span-8">
        <div class="border-b border-line px-4 py-3 text-xs font-semibold text-brand-cyan">
          {{ t('gridBot.activeBotsPanel') }}
        </div>
        <UiTable
          :columns="gridBotAction.botColumns.value"
          :rows="gridBotStore.bots"
          row-key="id"
          :is-loading="gridBotStore.isLoading"
        >
          <template #cell-status="{ row }">
            <UiBadge :tone="row.status === 'Running' ? 'buy' : 'neutral'" :has-pulse-dot="row.status === 'Running'">
              {{ row.status === 'Running' ? t('gridBot.statusRunning') : t('gridBot.statusStopped') }}
            </UiBadge>
          </template>
        </UiTable>
      </section>
    </div>
  </div>
</template>
