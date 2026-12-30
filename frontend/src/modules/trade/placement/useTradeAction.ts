import { watch } from 'vue'
import { useAccountStore } from '@/modules/account/useAccountStore'
import type { TickerItem } from '@/modules/market/market.types'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { useOrderAction } from '@/modules/order/useOrderAction'
import { useWalletAction } from '@/modules/wallet/overview/useWalletAction'
import { useWalletStore } from '@/modules/wallet/overview/useWalletStore'
import { useLargeOrderConfirmAction } from '../confirm/useLargeOrderConfirmAction'
import { calculateFlooredQuantity } from '../tradeCalculators'
import type { OrderSide, OrderType } from '../trade.types'
import { executeSpotOrder, type SpotOrderExecutionDeps } from './tradeOrderExecution'
import { useTradeDerived } from './useTradeDerived'
import { useTradeStore } from './useTradeStore'

function applyBuyPercentToStore(
  percent: number,
  tradeStore: ReturnType<typeof useTradeStore>,
  ticker: TickerItem | null,
  walletStore: ReturnType<typeof useWalletStore>,
): void {
  tradeStore.buyPercent = percent
  if (!ticker || percent <= 0) {
    tradeStore.buyQuantity = ''

    return
  }

  const availableQuote = walletStore.availableByAssetMap.get(ticker.quoteAsset.toUpperCase()) ?? 0
  const referencePrice =
    tradeStore.orderType === 'Market'
      ? ticker.lastPrice
      : Number(tradeStore.buyPrice) || ticker.lastPrice

  if (referencePrice <= 0 || availableQuote <= 0) {
    tradeStore.buyQuantity = ''

    return
  }

  const rawQuantity = (availableQuote * (percent / 100)) / referencePrice

  tradeStore.buyQuantity = calculateFlooredQuantity(rawQuantity, ticker.quantityPrecision)
}

function applySellPercentToStore(
  percent: number,
  tradeStore: ReturnType<typeof useTradeStore>,
  ticker: TickerItem | null,
  walletStore: ReturnType<typeof useWalletStore>,
): void {
  tradeStore.sellPercent = percent
  const availableBase = ticker
    ? (walletStore.availableByAssetMap.get(ticker.baseAsset.toUpperCase()) ?? 0)
    : 0

  if (!ticker || percent <= 0 || availableBase <= 0) {
    tradeStore.sellQuantity = ''

    return
  }

  const rawQuantity = availableBase * (percent / 100)

  tradeStore.sellQuantity = calculateFlooredQuantity(rawQuantity, ticker.quantityPrecision)
}

function createOrderFormInputActions(tradeStore: ReturnType<typeof useTradeStore>) {
  return {
    setOrderType: (type: OrderType): void => {
      tradeStore.orderType = type
    },
    handleOrderTypeTabChange: (key: string): void => {
      tradeStore.orderType = key as OrderType
    },
    setBuyStopPrice: (value: string): void => {
      tradeStore.buyStopPrice = value
    },
    setBuyPrice: (value: string): void => {
      tradeStore.buyPrice = value
    },
    setBuyQuantity: (value: string): void => {
      tradeStore.buyQuantity = value
    },
    setSellStopPrice: (value: string): void => {
      tradeStore.sellStopPrice = value
    },
    setSellPrice: (value: string): void => {
      tradeStore.sellPrice = value
    },
    setSellQuantity: (value: string): void => {
      tradeStore.sellQuantity = value
    },
  }
}

export function useTradeAction() {
  const tradeStore = useTradeStore()
  const accountStore = useAccountStore()
  const marketStore = useMarketStore()
  const walletStore = useWalletStore()
  const walletAction = useWalletAction()
  const orderAction = useOrderAction()
  const largeOrderConfirmAction = useLargeOrderConfirmAction()
  const derived = useTradeDerived()
  const executionDeps: SpotOrderExecutionDeps = {
    tradeStore,
    accountStore,
    marketStore,
    walletAction,
    orderAction,
    largeOrderConfirmAction,
  }

  function prefillPrice(price: number, precision = marketStore.pricePrecision): void {
    if (!Number.isFinite(price) || price <= 0) {
      return
    }

    const formatted = price.toFixed(precision)

    tradeStore.buyPrice = formatted
    tradeStore.sellPrice = formatted
    if (!tradeStore.buyStopPrice) {
      tradeStore.buyStopPrice = formatted
    }
    if (!tradeStore.sellStopPrice) {
      tradeStore.sellStopPrice = formatted
    }
  }

  function bindTickerPriceSync(): void {
    watch(
      () => [marketStore.activeSymbol, marketStore.activeTicker?.lastPrice] as const,
      ([currentSymbol, latestPrice], previousValues) => {
        if (typeof latestPrice !== 'number' || latestPrice <= 0) {
          return
        }

        const previousSymbol = previousValues?.[0]

        if (previousSymbol !== currentSymbol || !tradeStore.buyPrice) {
          prefillPrice(latestPrice, marketStore.pricePrecision)
        }
      },
      { immediate: true },
    )
  }

  return {
    ...derived,
    prefillPrice,
    bindTickerPriceSync,
    applyBuyPercent: (percent: number): void =>
      applyBuyPercentToStore(percent, tradeStore, marketStore.activeTicker, walletStore),
    applySellPercent: (percent: number): void =>
      applySellPercentToStore(percent, tradeStore, marketStore.activeTicker, walletStore),
    submitSpotOrder: (side: OrderSide, onSuccess?: () => void): Promise<boolean> =>
      executeSpotOrder(side, false, executionDeps, onSuccess),
    ...createOrderFormInputActions(tradeStore),
  }
}
