<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { ArrowDownToLine } from 'lucide-vue-next'
import SpotOrderSideForm from './SpotOrderSideForm.vue'
import UiTabs from '@/components/tab/UiTabs.vue'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { useDepositAction } from '@/modules/wallet/deposit/useDepositAction'
import LargeOrderConfirmModal from '../confirm/LargeOrderConfirmModal.vue'
import type { OrderSide } from '../trade.types'
import { useTradeAction } from './useTradeAction'
import { useTradeStore } from './useTradeStore'

interface Props {
  /** 行動端底部抽屜可傳入 'Buy' 或 'Sell' 只顯示單邊下單表單 */
  onlySide?: OrderSide | null
}

const props = withDefaults(defineProps<Props>(), {
  onlySide: null,
})

const emit = defineEmits<{
  submitted: []
}>()

const { t } = useI18n()
const router = useRouter()
const accountStore = useAccountStore()
const marketStore = useMarketStore()
const depositAction = useDepositAction()
const tradeStore = useTradeStore()
const tradeAction = useTradeAction()

tradeAction.bindTickerPriceSync()
</script>

<template>
  <section class="tech-panel flex flex-col p-3.5">
    <div class="mb-3 flex items-center justify-between border-b border-line pb-1">
      <UiTabs
        :model-value="tradeStore.orderType"
        :items="tradeAction.orderTypeTabs.value"
        @update:model-value="tradeAction.handleOrderTypeTabChange"
      />

      <button
        v-if="accountStore.isAuthenticated"
        type="button"
        class="mb-1 inline-flex items-center gap-1 rounded border border-brand-cyan/40 bg-brand-cyan/10 px-2 py-0.5 text-[11px] font-medium text-brand-cyan transition-colors hover:bg-brand-cyan/20 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-cyan/70"
        @click="depositAction.openDepositModal()"
      >
        <ArrowDownToLine class="h-3 w-3" />
        <span>{{ t('nav.deposit') }}</span>
      </button>
    </div>

    <div class="grid gap-4" :class="props.onlySide ? 'grid-cols-1' : 'md:grid-cols-2'">
      <SpotOrderSideForm
        v-if="props.onlySide === null || props.onlySide === 'Buy'"
        side="Buy"
        :order-type="tradeStore.orderType"
        :base-asset="marketStore.baseAsset"
        :quote-asset="marketStore.quoteAsset"
        :price-precision="marketStore.pricePrecision"
        :qty-precision="marketStore.qtyPrecision"
        :price-step="tradeAction.priceStep.value"
        :available-amount="tradeAction.availableQuote.value"
        :stop-price="tradeStore.buyStopPrice"
        :price="tradeStore.buyPrice"
        :quantity="tradeStore.buyQuantity"
        :percent="tradeStore.buyPercent"
        :estimated-total="tradeAction.estimatedBuyTotal.value"
        :estimated-fee="tradeAction.estimatedBuyFee.value"
        :is-balance-exceeded="tradeAction.isBuyBalanceExceeded.value"
        :is-authenticated="accountStore.isAuthenticated"
        :is-submitting="tradeStore.isSubmittingBuy"
        @update:stop-price="tradeAction.setBuyStopPrice"
        @update:price="tradeAction.setBuyPrice"
        @update:quantity="tradeAction.setBuyQuantity"
        @update:percent="tradeAction.applyBuyPercent"
        @submit="tradeAction.submitSpotOrder('Buy', () => emit('submitted'))"
        @go-login="router.push('/login')"
      />

      <SpotOrderSideForm
        v-if="props.onlySide === null || props.onlySide === 'Sell'"
        side="Sell"
        :order-type="tradeStore.orderType"
        :base-asset="marketStore.baseAsset"
        :quote-asset="marketStore.quoteAsset"
        :price-precision="marketStore.pricePrecision"
        :qty-precision="marketStore.qtyPrecision"
        :price-step="tradeAction.priceStep.value"
        :available-amount="tradeAction.availableBase.value"
        :stop-price="tradeStore.sellStopPrice"
        :price="tradeStore.sellPrice"
        :quantity="tradeStore.sellQuantity"
        :percent="tradeStore.sellPercent"
        :estimated-total="tradeAction.estimatedSellTotal.value"
        :estimated-fee="tradeAction.estimatedSellFee.value"
        :is-balance-exceeded="tradeAction.isSellBalanceExceeded.value"
        :is-authenticated="accountStore.isAuthenticated"
        :is-submitting="tradeStore.isSubmittingSell"
        @update:stop-price="tradeAction.setSellStopPrice"
        @update:price="tradeAction.setSellPrice"
        @update:quantity="tradeAction.setSellQuantity"
        @update:percent="tradeAction.applySellPercent"
        @submit="tradeAction.submitSpotOrder('Sell', () => emit('submitted'))"
        @go-login="router.push('/login')"
      />
    </div>

    <!-- 大額下單（>= 10,000 USDT）二次確認保護彈窗 -->
    <LargeOrderConfirmModal />
  </section>
</template>
