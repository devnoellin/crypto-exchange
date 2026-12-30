import { computed, watch } from 'vue'
import { gridBotApi } from '@/api/gridBotApi'
import { i18n } from '@/core/i18n'
import { pushToast } from '@/core/toast/toastService'
import { useAccountStore } from '@/modules/account/useAccountStore'
import { useMarketAction } from '@/modules/market/ticker/useMarketAction'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import { useWalletAction } from '@/modules/wallet/overview/useWalletAction'
import { useWalletStore } from '@/modules/wallet/overview/useWalletStore'
import {
  GRID_PRICE_PRECISION,
  MIN_GRID_COUNT,
  MIN_GRID_INVESTMENT_USDT,
  RECOMMENDED_LOWER_MULTIPLIER,
  RECOMMENDED_UPPER_MULTIPLIER,
  buildGridBotColumns,
  calculateGridPreview,
} from './gridBotTableColumns'
import { useGridBotStore } from './useGridBotStore'
import type { GridBotRecord } from './gridBot.types'

const translateKey = (key: string): string => i18n.global.t(key)

interface ValidatedGridPayload {
  symbol: string
  lowerPrice: number
  upperPrice: number
  gridCount: number
  investmentUsdt: number
}

function upsertGridBotRecord(
  gridBotStore: ReturnType<typeof useGridBotStore>,
  bot: GridBotRecord,
): void {
  const index = gridBotStore.bots.findIndex((item) => item.id === bot.id)

  if (index >= 0) {
    gridBotStore.bots.splice(index, 1, bot)
  } else {
    gridBotStore.bots.unshift(bot)
  }
}

function validateGridForm(gridBotStore: ReturnType<typeof useGridBotStore>): ValidatedGridPayload | null {
  const lowerPrice = Number(gridBotStore.lowerPrice)
  const upperPrice = Number(gridBotStore.upperPrice)
  const gridCount = Math.round(Number(gridBotStore.gridCount))
  const investmentUsdt = Number(gridBotStore.investmentUsdt)

  const isInvalid =
    !Number.isFinite(lowerPrice) ||
    !Number.isFinite(upperPrice) ||
    upperPrice <= lowerPrice ||
    gridCount < MIN_GRID_COUNT ||
    investmentUsdt < MIN_GRID_INVESTMENT_USDT

  if (isInvalid) {
    pushToast('warning', i18n.global.t('errors.VALIDATION_ERROR'))

    return null
  }

  return {
    symbol: gridBotStore.selectedSymbol,
    lowerPrice,
    upperPrice,
    gridCount,
    investmentUsdt,
  }
}

async function submitGridBotCreation(
  payload: ValidatedGridPayload,
  gridBotStore: ReturnType<typeof useGridBotStore>,
  walletAction: ReturnType<typeof useWalletAction>,
): Promise<void> {
  gridBotStore.isCreating = true

  try {
    const created = await gridBotApi.createBot(payload)

    upsertGridBotRecord(gridBotStore, created)
    await walletAction.fetchBalances()
    pushToast(
      'success',
      i18n.global.t('gridBot.createSuccess', { symbol: created.symbol.replace('_', '/') }),
    )
  } catch (error) {
    const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

    pushToast('error', message)
  } finally {
    gridBotStore.isCreating = false
  }
}

function createGridBotDerivedGetters(
  gridBotStore: ReturnType<typeof useGridBotStore>,
  marketStore: ReturnType<typeof useMarketStore>,
  walletStore: ReturnType<typeof useWalletStore>,
) {
  const selectedTicker = computed(() =>
    marketStore.tickers.find((item) => item.symbol === gridBotStore.selectedSymbol),
  )

  const selectedPricePrecision = computed(
    () => selectedTicker.value?.pricePrecision ?? GRID_PRICE_PRECISION,
  )

  const availableUsdt = computed(() => walletStore.availableByAssetMap.get('USDT') ?? 0)

  const gridPreview = computed(() =>
    calculateGridPreview(gridBotStore.lowerPrice, gridBotStore.upperPrice, gridBotStore.gridCount),
  )

  return {
    selectedTicker,
    selectedPricePrecision,
    availableUsdt,
    gridPreview,
  }
}

function createGridBotUiActions(gridBotStore: ReturnType<typeof useGridBotStore>) {
  return {
    setSelectedSymbol: (symbol: string): void => {
      gridBotStore.selectedSymbol = symbol
    },
    setLowerPrice: (value: string): void => {
      gridBotStore.lowerPrice = value
    },
    setUpperPrice: (value: string): void => {
      gridBotStore.upperPrice = value
    },
    setGridCount: (value: string): void => {
      gridBotStore.gridCount = value
    },
    setInvestmentUsdt: (value: string): void => {
      gridBotStore.investmentUsdt = value
    },
  }
}

async function loadGridBotPageData(deps: {
  accountStore: ReturnType<typeof useAccountStore>
  marketAction: ReturnType<typeof useMarketAction>
  walletAction: ReturnType<typeof useWalletAction>
  applyRecommendedRange: () => void
  fetchBots: () => Promise<void>
}): Promise<void> {
  await deps.marketAction.fetchTickers()
  deps.applyRecommendedRange()
  if (deps.accountStore.isAuthenticated) {
    await Promise.all([deps.walletAction.fetchBalances(), deps.fetchBots()])
  }
}

function bindGridBotSymbolWatcher(
  gridBotStore: ReturnType<typeof useGridBotStore>,
  applyRecommendedRange: () => void,
): void {
  watch(
    () => gridBotStore.selectedSymbol,
    () => {
      applyRecommendedRange()
    },
  )
}

function createGridBotColumns(
  gridBotStore: ReturnType<typeof useGridBotStore>,
  stopBot: (botId: string) => Promise<void>,
) {
  return computed(() =>
    buildGridBotColumns(translateKey, {
      getStoppingBotId: () => gridBotStore.stoppingBotId,
      onStopBot: (botId) => {
        void stopBot(botId)
      },
    }),
  )
}

export function useGridBotAction() {
  const gridBotStore = useGridBotStore()
  const accountStore = useAccountStore()
  const marketStore = useMarketStore()
  const marketAction = useMarketAction()
  const walletStore = useWalletStore()
  const walletAction = useWalletAction()
  const derived = createGridBotDerivedGetters(gridBotStore, marketStore, walletStore)

  async function fetchBots(): Promise<void> {
    if (!accountStore.isAuthenticated) {
      gridBotStore.bots = []

      return
    }

    gridBotStore.isLoading = true

    try {
      const items = await gridBotApi.fetchBots()

      gridBotStore.bots = items
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

      pushToast('error', message)
    } finally {
      gridBotStore.isLoading = false
    }
  }

  function applyRecommendedRange(): void {
    const ticker = derived.selectedTicker.value

    if (!ticker) {
      return
    }

    gridBotStore.lowerPrice = (ticker.lastPrice * RECOMMENDED_LOWER_MULTIPLIER).toFixed(
      ticker.pricePrecision,
    )
    gridBotStore.upperPrice = (ticker.lastPrice * RECOMMENDED_UPPER_MULTIPLIER).toFixed(
      ticker.pricePrecision,
    )
  }

  async function createBot(): Promise<void> {
    if (!accountStore.isAuthenticated) {
      pushToast('warning', i18n.global.t('trade.loginToTrade'))

      return
    }

    const payload = validateGridForm(gridBotStore)

    if (!payload) {
      return
    }

    await submitGridBotCreation(payload, gridBotStore, walletAction)
  }

  async function stopBot(botId: string): Promise<void> {
    gridBotStore.stoppingBotId = botId

    try {
      const stopped = await gridBotApi.stopBot(botId)

      upsertGridBotRecord(gridBotStore, stopped)
      await walletAction.fetchBalances()
      pushToast('success', i18n.global.t('gridBot.stopSuccess'))
    } catch (error) {
      const message = error instanceof Error ? error.message : i18n.global.t('errors.INTERNAL_ERROR')

      pushToast('error', message)
    } finally {
      gridBotStore.stoppingBotId = null
    }
  }

  return {
    ...derived,
    botColumns: createGridBotColumns(gridBotStore, stopBot),
    bindGridBotSymbolSync: (): void => bindGridBotSymbolWatcher(gridBotStore, applyRecommendedRange),
    initializeGridBotPage: (): Promise<void> =>
      loadGridBotPageData({
        accountStore,
        marketAction,
        walletAction,
        applyRecommendedRange,
        fetchBots,
      }),
    fetchBots,
    applyRecommendedRange,
    createBot,
    stopBot,
    ...createGridBotUiActions(gridBotStore),
  }
}
