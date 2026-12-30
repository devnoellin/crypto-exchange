import TableActionCell from '@/components/table/cells/TableActionCell.vue'
import TableChangePercentCell from '@/components/table/cells/TableChangePercentCell.vue'
import TablePriceCell from '@/components/table/cells/TablePriceCell.vue'
import TableSymbolCell from '@/components/table/cells/TableSymbolCell.vue'
import type { TableColumn } from '@/components/table/table.types'
import { formatCompactVolume } from '@/core/utils/format'
import type { TickerItem } from '../market.types'

type Translator = (key: string) => string

export function buildMarketsTableColumns(
  t: Translator,
  onNavigateTrade: (row: TickerItem) => void,
): TableColumn<TickerItem>[] {
  return [
    {
      key: 'symbol',
      label: t('market.pair'),
      cellComponent: TableSymbolCell,
      getCellProps: (row) => ({
        baseAsset: row.baseAsset,
        quoteAsset: row.quoteAsset,
        subtitle: 'Spot',
      }),
    },
    {
      key: 'lastPrice',
      label: t('market.lastPrice'),
      align: 'right',
      isNumeric: true,
      isSortable: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.lastPrice,
        precision: row.pricePrecision,
        prefix: '$',
        tone: row.priceChangePercent24h >= 0 ? 'buy' : 'sell',
      }),
    },
    {
      key: 'priceChangePercent24h',
      label: t('market.change24h'),
      align: 'right',
      isSortable: true,
      cellComponent: TableChangePercentCell,
      getCellProps: (row) => ({ percent: row.priceChangePercent24h }),
    },
    {
      key: 'high24h',
      label: t('market.high24h'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.high24h, precision: row.pricePrecision }),
    },
    {
      key: 'low24h',
      label: t('market.low24h'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.low24h, precision: row.pricePrecision }),
    },
    {
      key: 'quoteVolume24h',
      label: t('market.quoteVolume24h'),
      align: 'right',
      isNumeric: true,
      isSortable: true,
      formatter: (row) => `$${formatCompactVolume(row.quoteVolume24h)}`,
    },
    {
      key: 'actions',
      label: t('common.action'),
      align: 'right',
      cellComponent: TableActionCell,
      getCellProps: (row) => ({
        actions: [
          {
            key: 'trade',
            label: t('market.tradeNow'),
            variant: 'primary',
            onClick: () => onNavigateTrade(row),
          },
        ],
      }),
    },
  ]
}
