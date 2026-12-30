import TableChangePercentCell from '@/components/table/cells/TableChangePercentCell.vue'
import TablePriceCell from '@/components/table/cells/TablePriceCell.vue'
import TableSymbolCell from '@/components/table/cells/TableSymbolCell.vue'
import type { TableColumn } from '@/components/table/table.types'
import type { AssetPositionPnl } from './analytics.types'

export const USDT_DISPLAY_PRECISION = 2
export const CRYPTO_HOLDING_PRECISION = 5
const PERCENT_DISPLAY_PRECISION = 1

type Translator = (key: string) => string

function buildPositionPnlColumns(t: Translator): TableColumn<AssetPositionPnl>[] {
  return [
    {
      key: 'unrealizedPnlUsdt',
      label: t('analytics.unrealizedPnl'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.unrealizedPnlUsdt,
        precision: USDT_DISPLAY_PRECISION,
        prefix: row.unrealizedPnlUsdt >= 0 ? '+$' : '$',
        tone: row.unrealizedPnlUsdt >= 0 ? 'buy' : 'sell',
      }),
    },
    {
      key: 'unrealizedPnlPercent',
      label: 'ROI',
      align: 'right',
      cellComponent: TableChangePercentCell,
      getCellProps: (row) => ({ percent: row.unrealizedPnlPercent }),
    },
    {
      key: 'allocationPercent',
      label: t('analytics.allocation'),
      align: 'right',
      isNumeric: true,
      formatter: (row) => `${row.allocationPercent.toFixed(PERCENT_DISPLAY_PRECISION)}%`,
    },
  ]
}

export function buildPositionColumns(t: Translator): TableColumn<AssetPositionPnl>[] {
  return [
    {
      key: 'asset',
      label: t('wallet.asset'),
      cellComponent: TableSymbolCell,
      getCellProps: (row) => ({ baseAsset: row.asset }),
    },
    {
      key: 'holdingQuantity',
      label: t('analytics.holdingQty'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.holdingQuantity,
        precision: row.asset === 'USDT' ? USDT_DISPLAY_PRECISION : CRYPTO_HOLDING_PRECISION,
      }),
    },
    {
      key: 'averageEntryPrice',
      label: t('analytics.avgEntry'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.averageEntryPrice,
        precision: USDT_DISPLAY_PRECISION,
        prefix: '$',
      }),
    },
    {
      key: 'currentPrice',
      label: t('analytics.currentPrice'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.currentPrice,
        precision: USDT_DISPLAY_PRECISION,
        prefix: '$',
        tone: 'cyan',
      }),
    },
    {
      key: 'marketValueUsdt',
      label: t('analytics.marketValue'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.marketValueUsdt,
        precision: USDT_DISPLAY_PRECISION,
        prefix: '$',
      }),
    },
    ...buildPositionPnlColumns(t),
  ]
}
