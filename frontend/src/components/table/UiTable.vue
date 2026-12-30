<script setup lang="ts" generic="TRow extends Record<string, any>">
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { ArrowDown, ArrowUp, ArrowUpDown, ChevronLeft, ChevronRight, Download } from 'lucide-vue-next'
import type { SortDirection, TableAlign, TableColumn } from './table.types'

interface Props {
  columns: TableColumn<TRow>[]
  rows: TRow[]
  rowKey: keyof TRow | ((row: TRow, index: number) => string)
  isLoading?: boolean
  isClickable?: boolean
  isCompact?: boolean
  emptyText?: string
  maxHeightClass?: string
  /** 設定大於 0 即自動啟用內建分頁器 */
  pageSize?: number
  /** 啟用一鍵匯出 UTF-8 CSV 報表 */
  isExportable?: boolean
  exportFileName?: string
}

const props = withDefaults(defineProps<Props>(), {
  isLoading: false,
  isClickable: false,
  isCompact: false,
  emptyText: '',
  maxHeightClass: '',
  pageSize: 0,
  isExportable: false,
  exportFileName: 'vertex-export.csv',
})

const emit = defineEmits<{
  'row-click': [row: TRow]
}>()

const { t } = useI18n()

const sortKey = ref<string | null>(null)
const sortDirection = ref<SortDirection>(null)
const currentPage = ref(1)

const ALIGN_CLASS_MAP: Record<TableAlign, string> = {
  left: 'text-left',
  center: 'text-center',
  right: 'text-right',
}

const sortedRows = computed<TRow[]>(() => {
  if (!sortKey.value || !sortDirection.value) {
    return props.rows
  }

  const targetColumn = props.columns.find((col) => col.key === sortKey.value)

  if (!targetColumn) {
    return props.rows
  }

  const factor = sortDirection.value === 'asc' ? 1 : -1

  return [...props.rows].sort((leftRow, rightRow) => {
    const leftVal = targetColumn.sortBy ? targetColumn.sortBy(leftRow) : leftRow[targetColumn.key]
    const rightVal = targetColumn.sortBy
      ? targetColumn.sortBy(rightRow)
      : rightRow[targetColumn.key]

    if (typeof leftVal === 'number' && typeof rightVal === 'number') {
      return (leftVal - rightVal) * factor
    }

    return String(leftVal ?? '').localeCompare(String(rightVal ?? '')) * factor
  })
})

const totalPages = computed(() => {
  if (props.pageSize <= 0) {
    return 1
  }

  return Math.max(1, Math.ceil(sortedRows.value.length / props.pageSize))
})

const displayedRows = computed<TRow[]>(() => {
  if (props.pageSize <= 0) {
    return sortedRows.value
  }

  const safePage = Math.min(currentPage.value, totalPages.value)
  const start = (safePage - 1) * props.pageSize

  return sortedRows.value.slice(start, start + props.pageSize)
})

watch(
  () => props.rows.length,
  () => {
    if (currentPage.value > totalPages.value) {
      currentPage.value = totalPages.value
    }
  },
)

function handleToggleSort(column: TableColumn<TRow>): void {
  if (!column.isSortable) {
    return
  }

  if (sortKey.value !== column.key) {
    sortKey.value = column.key
    sortDirection.value = 'desc'
    currentPage.value = 1

    return
  }

  if (sortDirection.value === 'desc') {
    sortDirection.value = 'asc'
  } else if (sortDirection.value === 'asc') {
    sortKey.value = null
    sortDirection.value = null
  } else {
    sortDirection.value = 'desc'
  }

  currentPage.value = 1
}

function resolveRowKey(row: TRow, index: number): string {
  if (typeof props.rowKey === 'function') {
    return props.rowKey(row, index)
  }

  return String(row[props.rowKey] ?? index)
}

function resolveAlignClass(column: TableColumn<TRow>): string {
  return ALIGN_CLASS_MAP[column.align ?? 'left']
}

function resolveCellValue(column: TableColumn<TRow>, row: TRow): unknown {
  if (column.formatter) {
    return column.formatter(row)
  }

  return row[column.key] ?? '--'
}

function resolveCellComponentProps(
  column: TableColumn<TRow>,
  row: TRow,
): Record<string, unknown> {
  if (column.getCellProps) {
    return column.getCellProps(row)
  }

  return {
    value: row[column.key],
    row,
  }
}

function handleRowClick(row: TRow): void {
  if (!props.isClickable) {
    return
  }

  emit('row-click', row)
}

function escapeCsvCell(raw: unknown): string {
  const text = String(raw ?? '')

  if (text.includes(',') || text.includes('"') || text.includes('\n')) {
    return `"${text.replace(/"/g, '""')}"`
  }

  return text
}

function handleExportCsv(): void {
  const exportableColumns = props.columns.filter((col) => col.key !== 'actions')
  const headerLine = exportableColumns.map((col) => escapeCsvCell(col.label)).join(',')
  const bodyLines = sortedRows.value.map((row) =>
    exportableColumns
      .map((col) => {
        const value = col.formatter ? col.formatter(row) : row[col.key]

        return escapeCsvCell(value)
      })
      .join(','),
  )

  // 加上 UTF-8 BOM，讓 Excel 開啟台灣繁體中文欄位不亂碼
  const csvContent = `\uFEFF${[headerLine, ...bodyLines].join('\n')}`
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')

  link.href = url
  link.download = props.exportFileName
  link.click()
  URL.revokeObjectURL(url)
}
</script>

<template>
  <div class="flex w-full flex-col">
    <!-- 選配工具列：一鍵匯出 CSV -->
    <div
      v-if="props.isExportable && props.rows.length > 0"
      class="flex items-center justify-end border-b border-line/60 bg-surface-card/70 px-3 py-1.5"
    >
      <button
        type="button"
        class="inline-flex items-center gap-1 rounded border border-line bg-surface-elevated px-2 py-1 text-[11px] font-medium text-content-secondary transition-colors hover:border-line-bright hover:text-brand-cyan"
        @click="handleExportCsv"
      >
        <Download class="h-3 w-3" />
        <span>CSV ({{ sortedRows.length }})</span>
      </button>
    </div>

    <div
      class="w-full overflow-x-auto"
      :class="props.maxHeightClass ? `overflow-y-auto ${props.maxHeightClass}` : ''"
    >
      <table class="w-full border-collapse text-xs">
        <thead class="sticky top-0 z-10 border-b border-line bg-surface-elevated/95 backdrop-blur">
          <tr>
            <th
              v-for="column in props.columns"
              :key="column.key"
              :style="column.width ? { width: column.width } : undefined"
              class="whitespace-nowrap font-medium text-content-muted"
              :class="[
                resolveAlignClass(column),
                props.isCompact ? 'px-2.5 py-2' : 'px-3.5 py-2.5',
              ]"
            >
              <button
                v-if="column.isSortable"
                type="button"
                class="inline-flex items-center gap-1 transition-colors hover:text-brand-cyan"
                :class="sortKey === column.key ? 'text-brand-cyan' : ''"
                @click="handleToggleSort(column)"
              >
                <slot :name="`header-${column.key}`" :column="column">
                  <span>{{ column.label }}</span>
                </slot>
                <ArrowUp
                  v-if="sortKey === column.key && sortDirection === 'asc'"
                  class="h-3 w-3"
                />
                <ArrowDown
                  v-else-if="sortKey === column.key && sortDirection === 'desc'"
                  class="h-3 w-3"
                />
                <ArrowUpDown v-else class="h-3 w-3 opacity-45" />
              </button>
              <slot v-else :name="`header-${column.key}`" :column="column">
                {{ column.label }}
              </slot>
            </th>
          </tr>
        </thead>

        <tbody class="divide-y divide-line/60">
          <!-- Loading Skeleton -->
          <template v-if="props.isLoading">
            <tr v-for="skeletonRow in 5" :key="`skeleton-${skeletonRow}`">
              <td
                v-for="column in props.columns"
                :key="column.key"
                :class="props.isCompact ? 'px-2.5 py-2' : 'px-3.5 py-3'"
              >
                <div class="h-3.5 animate-pulse rounded bg-surface-elevated" />
              </td>
            </tr>
          </template>

          <!-- Empty State -->
          <template v-else-if="displayedRows.length === 0">
            <tr>
              <td :colspan="props.columns.length" class="py-10 text-center text-content-muted">
                <slot name="empty">
                  {{ props.emptyText || t('common.empty') }}
                </slot>
              </td>
            </tr>
          </template>

          <!-- Data Rows -->
          <template v-else>
            <tr
              v-for="(row, index) in displayedRows"
              :key="resolveRowKey(row, index)"
              class="transition-colors hover:bg-surface-hover/70"
              :class="props.isClickable ? 'cursor-pointer' : ''"
              @click="handleRowClick(row)"
            >
              <td
                v-for="column in props.columns"
                :key="column.key"
                class="whitespace-nowrap"
                :class="[
                  resolveAlignClass(column),
                  column.isNumeric ? 'numeric' : '',
                  props.isCompact ? 'px-2.5 py-2' : 'px-3.5 py-2.5',
                ]"
              >
                <slot
                  :name="`cell-${column.key}`"
                  :row="row"
                  :value="row[column.key]"
                  :column="column"
                >
                  <component
                    :is="column.cellComponent"
                    v-if="column.cellComponent"
                    v-bind="resolveCellComponentProps(column, row)"
                  />
                  <span v-else class="text-content-primary">
                    {{ resolveCellValue(column, row) }}
                  </span>
                </slot>
              </td>
            </tr>
          </template>
        </tbody>
      </table>
    </div>

    <!-- 內建分頁列 -->
    <div
      v-if="props.pageSize > 0 && totalPages > 1"
      class="flex items-center justify-between border-t border-line px-3.5 py-2 text-[11px] text-content-secondary"
    >
      <span class="numeric">
        {{ sortedRows.length }} rows · {{ currentPage }} / {{ totalPages }}
      </span>
      <div class="flex items-center gap-1">
        <button
          type="button"
          :disabled="currentPage <= 1"
          class="inline-flex h-6 w-6 items-center justify-center rounded border border-line bg-surface-elevated text-content-primary transition-colors hover:border-line-bright disabled:cursor-not-allowed disabled:opacity-40"
          @click="currentPage -= 1"
        >
          <ChevronLeft class="h-3.5 w-3.5" />
        </button>
        <button
          type="button"
          :disabled="currentPage >= totalPages"
          class="inline-flex h-6 w-6 items-center justify-center rounded border border-line bg-surface-elevated text-content-primary transition-colors hover:border-line-bright disabled:cursor-not-allowed disabled:opacity-40"
          @click="currentPage += 1"
        >
          <ChevronRight class="h-3.5 w-3.5" />
        </button>
      </div>
    </div>
  </div>
</template>
