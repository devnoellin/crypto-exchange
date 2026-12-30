import type { BadgeTone } from '@/components/badge/UiBadge.vue'
import TableActionCell, { type TableRowAction } from '@/components/table/cells/TableActionCell.vue'
import TablePriceCell from '@/components/table/cells/TablePriceCell.vue'
import TableSymbolCell from '@/components/table/cells/TableSymbolCell.vue'
import TableTimeCell from '@/components/table/cells/TableTimeCell.vue'
import type { TableColumn } from '@/components/table/table.types'
import type { WalletBalance, WalletLedgerRecord, WalletLedgerType } from '../wallet.types'

export const USDT_BALANCE_PRECISION = 2
export const CRYPTO_BALANCE_PRECISION = 5
export const CRYPTO_LEDGER_AMOUNT_PRECISION = 6
export const LEDGER_REF_PREVIEW_LENGTH = 18

export const LEDGER_TONE_MAP: Record<WalletLedgerType, BadgeTone> = {
  InitialGrant: 'cyan',
  Deposit: 'brand',
  OrderFreeze: 'warning',
  OrderUnfreeze: 'neutral',
  TradeDebit: 'sell',
  TradeCredit: 'buy',
  TradeFee: 'neutral',
  GridBotFreeze: 'warning',
  GridBotUnfreeze: 'neutral',
  GridBotProfit: 'buy',
}

const OUTFLOW_LEDGER_TYPES = new Set<WalletLedgerType>([
  'TradeDebit',
  'TradeFee',
  'OrderFreeze',
  'GridBotFreeze',
])

type Translator = (key: string) => string

export interface WalletRowActionHandlers {
  getDepositingAsset: () => string | null
  onDepositAsset: (asset: string) => void
  onNavigateTrade: (asset: string) => void
}

export function buildRowActions(
  row: WalletBalance,
  t: Translator,
  handlers: WalletRowActionHandlers,
): TableRowAction[] {
  const actions: TableRowAction[] = [
    {
      key: 'deposit',
      label: t('wallet.depositAsset'),
      variant: 'secondary',
      isLoading: handlers.getDepositingAsset() === row.asset,
      onClick: () => handlers.onDepositAsset(row.asset),
    },
  ]

  if (row.asset !== 'USDT') {
    actions.push({
      key: 'trade',
      label: t('wallet.goTrade'),
      variant: 'primary',
      onClick: () => handlers.onNavigateTrade(row.asset),
    })
  }

  return actions
}

export function buildBalanceColumns(
  t: Translator,
  handlers: WalletRowActionHandlers,
): TableColumn<WalletBalance>[] {
  const getPrecision = (asset: string): number =>
    asset === 'USDT' ? USDT_BALANCE_PRECISION : CRYPTO_BALANCE_PRECISION

  return [
    {
      key: 'asset',
      label: t('wallet.asset'),
      cellComponent: TableSymbolCell,
      getCellProps: (row) => ({ baseAsset: row.asset }),
    },
    {
      key: 'available',
      label: t('wallet.available'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.available, precision: getPrecision(row.asset) }),
    },
    {
      key: 'locked',
      label: t('wallet.locked'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.locked,
        precision: getPrecision(row.asset),
        tone: row.locked > 0 ? 'cyan' : 'neutral',
      }),
    },
    {
      key: 'total',
      label: t('wallet.total'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({ value: row.total, precision: getPrecision(row.asset) }),
    },
    {
      key: 'estimatedUsdtValue',
      label: t('wallet.usdtValue'),
      align: 'right',
      isNumeric: true,
      isSortable: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.estimatedUsdtValue,
        precision: USDT_BALANCE_PRECISION,
        prefix: '$',
        tone: 'buy',
      }),
    },
    {
      key: 'actions',
      label: t('common.action'),
      align: 'right',
      cellComponent: TableActionCell,
      getCellProps: (row) => ({ actions: buildRowActions(row, t, handlers) }),
    },
  ]
}

export function buildLedgerColumns(t: Translator): TableColumn<WalletLedgerRecord>[] {
  return [
    {
      key: 'createdAt',
      label: t('order.time'),
      cellComponent: TableTimeCell,
      getCellProps: (row) => ({ timestamp: row.createdAt }),
    },
    {
      key: 'asset',
      label: t('wallet.asset'),
      cellComponent: TableSymbolCell,
      getCellProps: (row) => ({ baseAsset: row.asset }),
    },
    {
      key: 'transactionType',
      label: t('wallet.ledgerType'),
    },
    {
      key: 'amount',
      label: t('wallet.ledgerAmount'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => {
        const isOutflow = OUTFLOW_LEDGER_TYPES.has(row.transactionType)

        return {
          value: row.amount,
          precision: row.asset === 'USDT' ? USDT_BALANCE_PRECISION : CRYPTO_LEDGER_AMOUNT_PRECISION,
          prefix: isOutflow ? '-' : '+',
          tone: isOutflow ? 'sell' : 'buy',
        }
      },
    },
    {
      key: 'availableAfter',
      label: t('wallet.ledgerBalanceAfter'),
      align: 'right',
      isNumeric: true,
      cellComponent: TablePriceCell,
      getCellProps: (row) => ({
        value: row.availableAfter,
        precision: row.asset === 'USDT' ? USDT_BALANCE_PRECISION : CRYPTO_BALANCE_PRECISION,
      }),
    },
    {
      key: 'referenceId',
      label: t('wallet.ledgerRef'),
      align: 'right',
      isNumeric: true,
      formatter: (row) => row.referenceId.slice(0, LEDGER_REF_PREVIEW_LENGTH),
    },
  ]
}
