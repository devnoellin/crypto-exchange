import TableActionCell from '@/components/table/cells/TableActionCell.vue'
import TablePriceCell from '@/components/table/cells/TablePriceCell.vue'
import TableProgressCell from '@/components/table/cells/TableProgressCell.vue'
import TableSideCell from '@/components/table/cells/TableSideCell.vue'
import TableStatusCell from '@/components/table/cells/TableStatusCell.vue'
import TableSymbolCell from '@/components/table/cells/TableSymbolCell.vue'
import TableTimeCell from '@/components/table/cells/TableTimeCell.vue'
import type { TableColumn } from '@/components/table/table.types'
import { formatOrderTriggerLabel, formatOrderTypeLabel, splitOrderSymbol } from './orderFormatters'
import type { OrderRecord, UserTradeRecord } from './order.types'

export const ORDER_PRICE_PRECISION = 2
export const ORDER_QUANTITY_PRECISION = 4
export const USDT_FEE_PRECISION = 4
export const ASSET_FEE_PRECISION = 6

type Translator = (key: string) => string

interface OpenOrderColumnHandlers {
  getCancellingOrderId: () => string | null
  onCancelOrder: (orderId: string) => void
}

function buildOrderIdentityColumns(t: Translator): TableColumn<OrderRecord>[] {
  return [
    {
      key: 'createdAt',
      label: t('order.time'),
      cellComponent: TableTimeCell,
      getCellProps: (row) => ({ timestamp: row.createdAt }),
    },
    {
      key: 'symbol',
      label: t('order.pair'),
      cellComponent: TableSymbolCell,
      getCellProps: (row) => splitOrderSymbol(row.symbol),
    },
    {
      key: 'type',
      label: t('order.type'),
      formatter: (row) => formatOrderTypeLabel(row.type, t),
    },
    {
      key: 'side',
      label: t('order.side'),
      cellComponent: TableSideCell,
      getCellProps: (row) => ({ side: row.side }),
    },
  ]
}

export function buildOpenOrderColumns(
  t: Translator,
  handlers: OpenOrderColumnHandlers,
): TableColumn<OrderRecord>[] {
  return [
    ...buildOrderIdentityColumns(t),
    {
      key: 'stopPrice',
      label: t('order.triggerCondition'),
      align: 'right',
      isNumeric: true,
      formatter: (row) => formatOrderTriggerLabel(row),
    },
    {
      key: 'price',
      label: t('order.price'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.price, precision: ORDER_PRICE_PRECISION }),
    },
    {
      key: 'quantity',
      label: t('order.amount'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.quantity, precision: ORDER_QUANTITY_PRECISION }),
    },
    {
      key: 'progress',
      label: t('order.progress'),
      align: 'right',
      cellComponent: TableProgressCell,
      getCellProps: (row) => ({ filled: row.filledQuantity, total: row.quantity }),
    },
    {
      key: 'status',
      label: t('order.status'),
      cellComponent: TableStatusCell,
      getCellProps: (row) => ({ status: row.status }),
    },
    {
      key: 'actions',
      label: t('common.action'),
      align: 'right',
      cellComponent: TableActionCell,
      getCellProps: (row) => ({
        actions: [
          {
            key: 'cancel',
            label: t('order.cancelOrder'),
            variant: 'danger',
            isLoading: handlers.getCancellingOrderId() === row.id,
            onClick: () => handlers.onCancelOrder(row.id),
          },
        ],
      }),
    },
  ]
}

export function buildHistoryOrderColumns(t: Translator): TableColumn<OrderRecord>[] {
  return [
    ...buildOrderIdentityColumns(t),
    {
      key: 'averagePrice',
      label: t('order.avgPrice'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.averagePrice > 0 ? row.averagePrice : row.price,
        precision: ORDER_PRICE_PRECISION,
      }),
    },
    {
      key: 'filledQuantity',
      label: t('order.filled'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.filledQuantity, precision: ORDER_QUANTITY_PRECISION }),
    },
    {
      key: 'quantity',
      label: t('order.amount'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.quantity, precision: ORDER_QUANTITY_PRECISION }),
    },
    {
      key: 'status',
      label: t('order.status'),
      cellComponent: TableStatusCell,
      getCellProps: (row) => ({ status: row.status }),
    },
  ]
}

export function buildUserTradeColumns(t: Translator): TableColumn<UserTradeRecord>[] {
  return [
    {
      key: 'executedAt',
      label: t('order.time'),
      cellComponent: TableTimeCell,
      getCellProps: (row) => ({ timestamp: row.executedAt }),
    },
    {
      key: 'symbol',
      label: t('order.pair'),
      cellComponent: TableSymbolCell,
      getCellProps: (row) => splitOrderSymbol(row.symbol),
    },
    {
      key: 'side',
      label: t('order.side'),
      cellComponent: TableSideCell,
      getCellProps: (row) => ({ side: row.side }),
    },
    {
      key: 'price',
      label: t('order.price'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.price, precision: ORDER_PRICE_PRECISION }),
    },
    {
      key: 'quantity',
      label: t('order.amount'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.quantity, precision: ORDER_QUANTITY_PRECISION }),
    },
    {
      key: 'quoteTotal',
      label: t('order.total'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.quoteTotal,
        precision: ORDER_PRICE_PRECISION,
        suffix: ' USDT',
        tone: 'cyan',
      }),
    },
    {
      key: 'fee',
      label: t('order.fee'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.fee,
        precision: row.feeAsset === 'USDT' ? USDT_FEE_PRECISION : ASSET_FEE_PRECISION,
        suffix: ` ${row.feeAsset}`,
      }),
    },
  ]
}
