<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { Search, Star } from 'lucide-vue-next'
import { formatPrice, formatSignedPercent } from '@/core/utils/format'
import { useMarketAction } from './useMarketAction'
import { useMarketStore } from './useMarketStore'

const { t } = useI18n()
const marketStore = useMarketStore()
const marketAction = useMarketAction()
</script>

<template>
  <section class="tech-panel flex flex-col overflow-hidden">
    <div class="space-y-2 border-b border-line p-2.5">
      <div
        class="flex h-8 items-center gap-2 rounded border border-line bg-surface-elevated px-2.5 transition-colors focus-within:border-brand focus-within:ring-2 focus-within:ring-brand/40"
      >
        <Search class="h-3.5 w-3.5 text-content-muted" />
        <input
          type="search"
          data-hotkey-target="pair-search"
          :value="marketStore.searchQuery"
          :placeholder="t('common.search')"
          class="w-full bg-transparent text-xs text-content-primary placeholder:text-content-muted focus-visible:outline-none"
          @input="marketAction.handleSearchInput"
        />
      </div>

      <div class="flex items-center gap-1.5">
        <button
          type="button"
          class="rounded px-2 py-0.5 text-[11px] font-medium transition-colors"
          :class="
            !marketStore.isFavoritesOnly
              ? 'bg-brand/20 text-brand-cyan'
              : 'text-content-muted hover:text-content-primary'
          "
          @click="marketAction.setFavoritesOnly(false)"
        >
          {{ t('market.allPairs') }}
        </button>
        <button
          type="button"
          class="inline-flex items-center gap-1 rounded px-2 py-0.5 text-[11px] font-medium transition-colors"
          :class="
            marketStore.isFavoritesOnly
              ? 'bg-brand/20 text-brand-cyan'
              : 'text-content-muted hover:text-content-primary'
          "
          @click="marketAction.setFavoritesOnly(true)"
        >
          <Star class="h-3 w-3 fill-status-warning text-status-warning" />
          {{ t('market.favorites') }} ({{ marketStore.favoriteSymbols.length }})
        </button>
      </div>
    </div>

    <div class="grid grid-cols-3 px-3 py-1.5 text-[11px] text-content-muted">
      <span>{{ t('market.pair') }}</span>
      <span class="text-right">{{ t('market.lastPrice') }}</span>
      <span class="text-right">{{ t('market.change24h') }}</span>
    </div>

    <div class="max-h-52 overflow-y-auto">
      <div
        v-for="ticker in marketStore.filteredTickers"
        :key="ticker.symbol"
        role="button"
        tabindex="0"
        class="grid w-full cursor-pointer grid-cols-3 items-center px-3 py-2 text-xs transition-colors hover:bg-surface-hover"
        :class="ticker.symbol === marketStore.activeSymbol ? 'bg-brand/15' : ''"
        @click="marketAction.navigateToSymbolTrade(ticker.symbol)"
      >
        <div class="flex items-center gap-1.5 text-left">
          <button
            type="button"
            class="shrink-0 p-0.5 transition-transform hover:scale-110"
            @click="marketAction.handleToggleFavoriteClick(ticker.symbol, $event)"
          >
            <Star
              class="h-3 w-3"
              :class="
                marketAction.isFavoriteSymbol(ticker.symbol)
                  ? 'fill-status-warning text-status-warning'
                  : 'text-content-muted hover:text-content-secondary'
              "
            />
          </button>
          <div>
            <span class="font-semibold text-content-primary">{{ ticker.baseAsset }}</span>
            <span class="text-[10px] text-content-muted">/{{ ticker.quoteAsset }}</span>
          </div>
        </div>
        <span class="numeric text-right text-content-primary">
          {{ formatPrice(ticker.lastPrice, ticker.pricePrecision) }}
        </span>
        <span
          class="numeric text-right font-medium"
          :class="ticker.priceChangePercent24h >= 0 ? 'text-trade-buy' : 'text-trade-sell'"
        >
          {{ formatSignedPercent(ticker.priceChangePercent24h) }}
        </span>
      </div>
    </div>
  </section>
</template>
