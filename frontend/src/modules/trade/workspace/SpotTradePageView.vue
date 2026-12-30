<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { Keyboard } from 'lucide-vue-next'
import UiButton from '@/components/button/UiButton.vue'
import UiModal from '@/components/dialog/UiModal.vue'
import UiTabs from '@/components/tab/UiTabs.vue'
import KlineChartView from '@/modules/klineChart/KlineChartView.vue'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import MarketPairsSidebarView from '@/modules/market/ticker/MarketPairsSidebarView.vue'
import MarketTickerBarView from '@/modules/market/ticker/MarketTickerBarView.vue'
import RecentTradesView from '@/modules/market/ticker/RecentTradesView.vue'
import OrderBookView from '@/modules/orderBook/ladder/OrderBookView.vue'
import OrderManagementPanelView from '@/modules/order/OrderManagementPanelView.vue'
import SpotOrderFormView from '../placement/SpotOrderFormView.vue'
import { useTradeWorkspaceAction } from './useTradeWorkspaceAction'
import { useTradeWorkspaceStore } from './useTradeWorkspaceStore'
import { useTradingHotkeys } from './useTradingHotkeys'

const { t } = useI18n()
const marketStore = useMarketStore()
const workspaceStore = useTradeWorkspaceStore()
const workspaceAction = useTradeWorkspaceAction()

useTradingHotkeys(workspaceAction.hotkeyHandlers)
workspaceAction.bindWorkspaceLifecycle()
</script>

<template>
  <div class="mx-auto flex max-w-[1680px] flex-col gap-2 p-2.5 pb-20 xl:pb-3">
    <!-- 頂部 24h 交易對行情橫幅 + 快捷鍵提示入口 -->
    <div class="flex items-stretch gap-2">
      <div class="min-w-0 flex-1">
        <MarketTickerBarView />
      </div>
      <button
        type="button"
        class="tech-panel hidden shrink-0 items-center gap-1.5 px-3 text-xs text-content-secondary transition-colors hover:border-line-bright hover:text-brand-cyan xl:inline-flex"
        :title="t('hotkeys.title')"
        @click="workspaceAction.openHotkeyHelp()"
      >
        <Keyboard class="h-4 w-4" />
        <span class="numeric text-[11px]">?</span>
      </button>
    </div>

    <!-- 桌機寬螢幕：經典三欄高密度量化交易工作站 -->
    <div class="hidden grid-cols-12 gap-2 xl:grid">
      <div class="col-span-3">
        <OrderBookView @select-price="workspaceAction.prefillOrderPrice" />
      </div>

      <div class="col-span-6 flex flex-col gap-2">
        <KlineChartView />
        <SpotOrderFormView />
      </div>

      <div class="col-span-3 flex flex-col gap-2">
        <MarketPairsSidebarView />
        <RecentTradesView />
      </div>
    </div>

    <!-- 行動與平板 RWD 檢視：精簡頁籤切換圖表/盤口/成交/幣對 -->
    <div class="flex flex-col gap-2 xl:hidden">
      <div class="tech-panel px-2 pt-1.5">
        <UiTabs
          :model-value="workspaceStore.activeMobileTab"
          :items="workspaceAction.mobileTabs.value"
          @update:model-value="workspaceAction.handleMobileTabChange"
        />
      </div>

      <KlineChartView v-if="workspaceStore.activeMobileTab === 'chart'" />
      <OrderBookView
        v-else-if="workspaceStore.activeMobileTab === 'orderbook'"
        @select-price="workspaceAction.prefillOrderPrice"
      />
      <RecentTradesView v-else-if="workspaceStore.activeMobileTab === 'trades'" />
      <MarketPairsSidebarView v-else />
    </div>

    <!-- 底部委託與成交管理面板 -->
    <OrderManagementPanelView :active-symbol="workspaceAction.currentSymbol.value" />

    <!-- 行動端底部固定買入/賣出快捷列 -->
    <div
      class="fixed inset-x-0 bottom-0 z-30 flex items-center gap-2 border-t border-line bg-surface-card/95 p-2.5 backdrop-blur xl:hidden"
    >
      <UiButton variant="buy" size="md" is-block @click="workspaceAction.openMobileDrawer('Buy')">
        {{ t('trade.submitBuy', { asset: marketStore.baseAsset }) }}
      </UiButton>
      <UiButton variant="sell" size="md" is-block @click="workspaceAction.openMobileDrawer('Sell')">
        {{ t('trade.submitSell', { asset: marketStore.baseAsset }) }}
      </UiButton>
    </div>

    <!-- 行動端下單快捷抽屜彈窗 -->
    <UiModal
      :is-open="workspaceStore.mobileDrawerSide !== null"
      :title="
        workspaceStore.mobileDrawerSide === 'Buy'
          ? t('trade.submitBuy', { asset: marketStore.baseAsset })
          : t('trade.submitSell', { asset: marketStore.baseAsset })
      "
      @close="workspaceAction.closeMobileDrawer()"
    >
      <SpotOrderFormView
        v-if="workspaceStore.mobileDrawerSide"
        :only-side="workspaceStore.mobileDrawerSide"
        @submitted="workspaceAction.closeMobileDrawer()"
      />
    </UiModal>

    <!-- 交易員鍵盤快捷鍵說明彈窗 -->
    <UiModal
      :is-open="workspaceStore.isHotkeyHelpOpen"
      :title="t('hotkeys.title')"
      :subtitle="t('hotkeys.subtitle')"
      @close="workspaceAction.closeHotkeyHelp()"
    >
      <div class="space-y-2.5 text-xs">
        <div
          class="flex items-center justify-between rounded border border-line bg-surface-elevated px-3 py-2"
        >
          <span class="text-content-secondary">{{ t('hotkeys.searchPair') }}</span>
          <kbd class="numeric rounded border border-line-bright bg-surface-base px-2 py-0.5 text-brand-cyan">/</kbd>
        </div>
        <div
          class="flex items-center justify-between rounded border border-line bg-surface-elevated px-3 py-2"
        >
          <span class="text-content-secondary">{{ t('hotkeys.focusBuy') }}</span>
          <kbd class="numeric rounded border border-line-bright bg-surface-base px-2 py-0.5 text-trade-buy">B</kbd>
        </div>
        <div
          class="flex items-center justify-between rounded border border-line bg-surface-elevated px-3 py-2"
        >
          <span class="text-content-secondary">{{ t('hotkeys.focusSell') }}</span>
          <kbd class="numeric rounded border border-line-bright bg-surface-base px-2 py-0.5 text-trade-sell">S</kbd>
        </div>
        <div
          class="flex items-center justify-between rounded border border-line bg-surface-elevated px-3 py-2"
        >
          <span class="text-content-secondary">{{ t('hotkeys.toggleHelp') }}</span>
          <kbd class="numeric rounded border border-line-bright bg-surface-base px-2 py-0.5 text-brand-cyan">?</kbd>
        </div>
        <div
          class="flex items-center justify-between rounded border border-line bg-surface-elevated px-3 py-2"
        >
          <span class="text-content-secondary">{{ t('hotkeys.closeModal') }}</span>
          <kbd class="numeric rounded border border-line-bright bg-surface-base px-2 py-0.5 text-content-primary">ESC</kbd>
        </div>
      </div>
    </UiModal>
  </div>
</template>
