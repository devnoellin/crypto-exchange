import { computed } from 'vue'
import { i18n } from '@/core/i18n'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { useWalletStore } from '@/modules/wallet/overview/useWalletStore'
import {
  calculateBuyEstimatedFee,
  calculateEstimatedOrderTotal,
  calculatePriceStep,
  calculateSellEstimatedFee,
} from '../tradeCalculators'
import { useTradeStore } from './useTradeStore'

function createOrderTypeTabs() {
  return computed(() => [
    { key: 'Limit', label: i18n.global.t('trade.limit') },
    { key: 'Market', label: i18n.global.t('trade.market') },
    { key: 'StopLimit', label: i18n.global.t('trade.stopLimit') },
  ])
}

/**
 * 組合跨模組下單衍生指標（可用餘額、預估成交額、手續費、餘額不足提示與價格步進）。
 * 由 useTradeAction 統一對外暴露，維持 useTradeStore 零跨模組依賴。
 */
export function useTradeDerived() {
  const tradeStore = useTradeStore()
  const accountStore = useAccountStore()
  const marketStore = useMarketStore()
  const walletStore = useWalletStore()

  const availableQuote = computed(
    () => walletStore.availableByAssetMap.get(marketStore.quoteAsset.toUpperCase()) ?? 0,
  )
  const availableBase = computed(
    () => walletStore.availableByAssetMap.get(marketStore.baseAsset.toUpperCase()) ?? 0,
  )

  const estimatedBuyTotal = computed(() =>
    calculateEstimatedOrderTotal(
      tradeStore.orderType,
      tradeStore.buyQuantity,
      tradeStore.buyPrice,
      marketStore.activeTicker?.lastPrice ?? 0,
    ),
  )

  const estimatedSellTotal = computed(() =>
    calculateEstimatedOrderTotal(
      tradeStore.orderType,
      tradeStore.sellQuantity,
      tradeStore.sellPrice,
      marketStore.activeTicker?.lastPrice ?? 0,
    ),
  )

  const isBuyBalanceExceeded = computed(
    () => accountStore.isAuthenticated && estimatedBuyTotal.value > availableQuote.value,
  )

  const isSellBalanceExceeded = computed(() => {
    const quantity = Number(tradeStore.sellQuantity)

    return accountStore.isAuthenticated && Number.isFinite(quantity) && quantity > availableBase.value
  })

  const estimatedBuyFee = computed(() => calculateBuyEstimatedFee(tradeStore.buyQuantity))
  const estimatedSellFee = computed(() => calculateSellEstimatedFee(estimatedSellTotal.value))
  const priceStep = computed(() => calculatePriceStep(marketStore.pricePrecision))

  return {
    orderTypeTabs: createOrderTypeTabs(),
    availableQuote,
    availableBase,
    estimatedBuyTotal,
    estimatedSellTotal,
    isBuyBalanceExceeded,
    isSellBalanceExceeded,
    estimatedBuyFee,
    estimatedSellFee,
    priceStep,
  }
}
