import TableActionCell, { type TableRowAction } from '@/components/table/cells/TableActionCell.vue'
import TablePriceCell from '@/components/table/cells/TablePriceCell.vue'
import TableSymbolCell from '@/components/table/cells/TableSymbolCell.vue'
import type { TableColumn } from '@/components/table/table.types'
import { formatPrice } from '@/core/utils/format'
import type { GridBotRecord } from './gridBot.types'

export const MIN_GRID_COUNT = 3
export const MIN_GRID_INVESTMENT_USDT = 100
export const GRID_PROFIT_EFFICIENCY = 0.85
export const RECOMMENDED_LOWER_MULTIPLIER = 0.95
export const RECOMMENDED_UPPER_MULTIPLIER = 1.05
export const GRID_PRICE_PRECISION = 2
export const GRID_PROFIT_PRECISION = 4

type Translator = (key: string) => string

interface BotActionHandlers {
  getStoppingBotId: () => string | null
  onStopBot: (botId: string) => void
}

export function splitSymbol(symbol: string): { baseAsset: string; quoteAsset: string } {
  const [baseAsset = symbol, quoteAsset = 'USDT'] = symbol.split('_')

  return { baseAsset, quoteAsset }
}

export function calculateGridPreview(
  rawLower: string,
  rawUpper: string,
  rawGridCount: string,
): { step: number; estProfitPercent: number } {
  const lower = Number(rawLower)
  const upper = Number(rawUpper)
  const grids = Number(rawGridCount)

  if (!Number.isFinite(lower) || !Number.isFinite(upper) || upper <= lower || grids < MIN_GRID_COUNT) {
    return { step: 0, estProfitPercent: 0 }
  }

  const step = (upper - lower) / grids
  const estProfitPercent = (step / lower) * 100 * GRID_PROFIT_EFFICIENCY

  return { step, estProfitPercent }
}

export function buildBotActions(
  row: GridBotRecord,
  t: Translator,
  handlers: BotActionHandlers,
): TableRowAction[] {
  if (row.status !== 'Running') {
    return []
  }

  return [
    {
      key: 'stop',
      label: t('gridBot.stopBot'),
      variant: 'danger',
      isLoading: handlers.getStoppingBotId() === row.id,
      onClick: () => handlers.onStopBot(row.id),
    },
  ]
}

export function buildGridBotColumns(
  t: Translator,
  handlers: BotActionHandlers,
): TableColumn<GridBotRecord>[] {
  return [
    {
      key: 'symbol',
      label: t('market.pair'),
      cellComponent: TableSymbolCell,
      getCellProps: (row) => splitSymbol(row.symbol),
    },
    {
      key: 'range',
      label: t('gridBot.range'),
      align: 'right',
      isNumeric: true,
      formatter: (row) =>
        `${formatPrice(row.lowerPrice, GRID_PRICE_PRECISION)} ~ ${formatPrice(row.upperPrice, GRID_PRICE_PRECISION)}`,
    },
    {
      key: 'grids',
      label: t('gridBot.grids'),
      align: 'right',
      isNumeric: true,
      formatter: (row) => `${row.gridCount} (${formatPrice(row.gridStep, GRID_PRICE_PRECISION)})`,
    },
    {
      key: 'investmentUsdt',
      label: t('gridBot.investment'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.investmentUsdt,
        precision: GRID_PRICE_PRECISION,
        suffix: ' USDT',
      }),
    },
    {
      key: 'completedArbitrages',
      label: t('gridBot.arbitrages'),
      align: 'right',
      isNumeric: true,
      formatter: (row) => String(row.completedArbitrages),
    },
    {
      key: 'realizedProfitUsdt',
      label: t('gridBot.profit'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.realizedProfitUsdt,
        precision: GRID_PROFIT_PRECISION,
        prefix: '+$',
        tone: 'buy',
      }),
    },
    {
      key: 'status',
      label: t('order.status'),
    },
    {
      key: 'actions',
      label: t('common.action'),
      align: 'right',
      cellComponent: TableActionCell,
      getCellProps: (row) => ({ actions: buildBotActions(row, t, handlers) }),
    },
  ]
}
