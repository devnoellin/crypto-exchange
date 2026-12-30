<script setup lang="ts">
import { onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { Search, Star } from 'lucide-vue-next'
import UiTable from '@/components/table/UiTable.vue'
import { useMarketOverviewAction } from './useMarketOverviewAction'
import { useMarketOverviewStore } from './useMarketOverviewStore'

const { t } = useI18n()
const overviewStore = useMarketOverviewStore()
const overviewAction = useMarketOverviewAction()

onMounted(() => {
  overviewAction.initializeOverview()
})
</script>

<template>
  <div class="mx-auto max-w-6xl space-y-5 p-6">
    <div class="flex flex-wrap items-center justify-between gap-4">
      <div>
        <h1 class="text-xl font-bold text-content-primary">{{ t('market.title') }}</h1>
        <p class="mt-1 text-xs text-content-secondary">{{ t('market.subtitle') }}</p>
      </div>

      <div class="flex flex-wrap items-center gap-2.5">
        <div class="inline-flex rounded-md border border-line bg-surface-card p-0.5">
          <button
            type="button"
            class="rounded px-3 py-1 text-xs font-medium transition-colors"
            :class="
              !overviewStore.isFavoritesOnly
                ? 'bg-brand text-white shadow-glow-blue'
                : 'text-content-secondary hover:text-content-primary'
            "
            @click="overviewAction.setFavoritesOnly(false)"
          >
            {{ t('market.allPairs') }}
          </button>
          <button
            type="button"
            class="inline-flex items-center gap-1 rounded px-3 py-1 text-xs font-medium transition-colors"
            :class="
              overviewStore.isFavoritesOnly
                ? 'bg-brand text-white shadow-glow-blue'
                : 'text-content-secondary hover:text-content-primary'
            "
            @click="overviewAction.setFavoritesOnly(true)"
          >
            <Star class="h-3 w-3" />
            {{ t('market.favorites') }}
          </button>
        </div>

        <div
          class="flex h-9 w-64 items-center gap-2 rounded-md border border-line bg-surface-card px-3 transition-colors focus-within:border-brand focus-within:ring-2 focus-within:ring-brand/40"
        >
          <Search class="h-4 w-4 text-content-muted" />
          <input
            type="search"
            :value="overviewStore.searchQuery"
            :placeholder="t('common.search')"
            class="w-full bg-transparent text-xs text-content-primary placeholder:text-content-muted focus-visible:outline-none"
            @input="overviewAction.handleSearchInput"
          />
        </div>
      </div>
    </div>

    <div class="tech-panel overflow-hidden">
      <UiTable
        :columns="overviewAction.marketColumns.value"
        :rows="overviewAction.filteredTickers.value"
        row-key="symbol"
        is-clickable
        is-exportable
        export-file-name="vertex-markets.csv"
        @row-click="overviewAction.navigateToTickerTrade"
      />
    </div>
  </div>
</template>
