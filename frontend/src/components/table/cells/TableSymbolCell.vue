<script setup lang="ts">
interface Props {
  baseAsset: string
  quoteAsset?: string
  subtitle?: string
}

const props = withDefaults(defineProps<Props>(), {
  quoteAsset: '',
  subtitle: '',
})

const ASSET_ACCENT_MAP: Record<string, string> = {
  BTC: 'from-status-warning/25 to-brand/20 text-status-warning-light border-status-warning/45',
  ETH: 'from-brand-blue/25 to-brand-light/25 text-brand-light border-brand-light/45',
  SOL: 'from-trade-buy-solid/25 to-brand-blue/20 text-trade-buy-light border-trade-buy-solid/45',
  BNB: 'from-status-warning/25 to-status-warning-deep/20 text-status-warning-light border-status-warning/40',
  DOGE: 'from-trade-sell-solid/25 to-status-warning/20 text-trade-sell-light border-trade-sell-solid/40',
  USDT: 'from-trade-buy-solid/25 to-brand/20 text-trade-buy-light border-trade-buy-solid/45',
}

function resolveBadgeClass(asset: string): string {
  return (
    ASSET_ACCENT_MAP[asset.toUpperCase()] ??
    'from-brand/25 to-brand-cyan/25 text-brand-cyan border-brand/40'
  )
}
</script>

<template>
  <div class="inline-flex items-center gap-2">
    <span
      class="flex h-6 w-6 shrink-0 items-center justify-center rounded-full border bg-gradient-to-br text-[10px] font-bold"
      :class="resolveBadgeClass(props.baseAsset)"
    >
      {{ props.baseAsset.slice(0, 2) }}
    </span>
    <div class="flex flex-col text-left leading-tight">
      <div class="flex items-baseline gap-0.5">
        <span class="font-semibold text-content-primary">{{ props.baseAsset }}</span>
        <span v-if="props.quoteAsset" class="text-[11px] text-content-muted">
          /{{ props.quoteAsset }}
        </span>
      </div>
      <span v-if="props.subtitle" class="text-[10px] text-content-muted">
        {{ props.subtitle }}
      </span>
    </div>
  </div>
</template>
