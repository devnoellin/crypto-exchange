<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { formatPrice, formatQuantity } from '@/core/utils/format'
import { useMarketStore } from '@/modules/market/ticker/useMarketStore'
import {
  DEPTH_PAD_BOTTOM,
  DEPTH_PAD_LEFT,
  DEPTH_PAD_RIGHT,
  DEPTH_PAD_TOP,
  DEPTH_SVG_HEIGHT,
  DEPTH_SVG_WIDTH,
} from './depthChartGeometry'
import { useDepthChartAction } from './useDepthChartAction'
import { useDepthChartStore } from './useDepthChartStore'

const { t } = useI18n()
const marketStore = useMarketStore()
const depthChartStore = useDepthChartStore()
const depthChartAction = useDepthChartAction()
</script>

<template>
  <div class="relative flex h-[370px] w-full flex-col justify-between bg-surface-card p-3">
    <div class="flex flex-wrap items-center justify-between gap-2 text-[11px]">
      <div class="flex items-center gap-4">
        <span class="inline-flex items-center gap-1.5 text-trade-buy">
          <span class="h-2 w-2 rounded-full bg-trade-buy" />
          {{ t('market.cumulativeBids') }}
        </span>
        <span class="inline-flex items-center gap-1.5 text-trade-sell">
          <span class="h-2 w-2 rounded-full bg-trade-sell" />
          {{ t('market.cumulativeAsks') }}
        </span>
      </div>

      <div
        v-if="depthChartStore.hoveredDepthPoint"
        class="numeric flex items-center gap-3 text-content-primary"
      >
        <span>
          {{ t('market.price') }}:
          <strong
            :class="
              depthChartStore.hoveredDepthPoint.side === 'bid'
                ? 'text-trade-buy'
                : 'text-trade-sell'
            "
          >
            {{ formatPrice(depthChartStore.hoveredDepthPoint.price, marketStore.pricePrecision) }}
            {{ marketStore.quoteAsset }}
          </strong>
        </span>
        <span>
          {{ t('market.total') }}:
          <strong class="text-brand-cyan">
            {{ formatQuantity(depthChartStore.hoveredDepthPoint.total, marketStore.qtyPrecision) }}
            {{ marketStore.baseAsset }}
          </strong>
        </span>
      </div>
    </div>

    <svg
      v-if="depthChartAction.depthChartGeometry.value"
      :viewBox="`0 0 ${DEPTH_SVG_WIDTH} ${DEPTH_SVG_HEIGHT}`"
      class="h-full w-full select-none"
      preserveAspectRatio="none"
      @mousemove="depthChartAction.handleDepthChartPointerMove"
      @mouseleave="depthChartAction.clearHoveredDepth"
    >
      <defs>
        <linearGradient id="vertexBidFill" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stop-color="#47A378" stop-opacity="0.30" />
          <stop offset="100%" stop-color="#47A378" stop-opacity="0.02" />
        </linearGradient>
        <linearGradient id="vertexAskFill" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stop-color="#CF6260" stop-opacity="0.30" />
          <stop offset="100%" stop-color="#CF6260" stop-opacity="0.02" />
        </linearGradient>
      </defs>

      <!-- 背景水平參考線 -->
      <line
        v-for="row in 4"
        :key="`grid-${row}`"
        :x1="DEPTH_PAD_LEFT"
        :x2="DEPTH_SVG_WIDTH - DEPTH_PAD_RIGHT"
        :y1="DEPTH_PAD_TOP + ((DEPTH_SVG_HEIGHT - DEPTH_PAD_TOP - DEPTH_PAD_BOTTOM) / 4) * row"
        :y2="DEPTH_PAD_TOP + ((DEPTH_SVG_HEIGHT - DEPTH_PAD_TOP - DEPTH_PAD_BOTTOM) / 4) * row"
        stroke="rgba(29, 58, 114, 0.55)"
        stroke-dasharray="3 3"
      />

      <!-- 買盤與賣盤深度曲線 -->
      <path :d="depthChartAction.depthChartGeometry.value.bidAreaPath" fill="url(#vertexBidFill)" />
      <path
        :d="depthChartAction.depthChartGeometry.value.bidLinePath"
        fill="none"
        stroke="#47A378"
        stroke-width="2"
      />

      <path :d="depthChartAction.depthChartGeometry.value.askAreaPath" fill="url(#vertexAskFill)" />
      <path
        :d="depthChartAction.depthChartGeometry.value.askLinePath"
        fill="none"
        stroke="#CF6260"
        stroke-width="2"
      />

      <!-- 最新成交價中軸 -->
      <line
        :x1="depthChartAction.depthChartGeometry.value.midX"
        :x2="depthChartAction.depthChartGeometry.value.midX"
        :y1="DEPTH_PAD_TOP"
        :y2="depthChartAction.depthChartGeometry.value.baseY"
        stroke="#7BA4E0"
        stroke-width="1"
        stroke-dasharray="4 4"
      />

      <!-- Hover 十字準星 -->
      <template v-if="depthChartStore.hoveredDepthPoint">
        <line
          :x1="depthChartStore.hoveredDepthPoint.x"
          :x2="depthChartStore.hoveredDepthPoint.x"
          :y1="DEPTH_PAD_TOP"
          :y2="depthChartAction.depthChartGeometry.value.baseY"
          stroke="#3B74CC"
          stroke-width="1"
        />
        <circle
          :cx="depthChartStore.hoveredDepthPoint.x"
          :cy="depthChartStore.hoveredDepthPoint.y"
          r="4"
          :fill="depthChartStore.hoveredDepthPoint.side === 'bid' ? '#47A378' : '#CF6260'"
          stroke="#04070E"
          stroke-width="2"
        />
      </template>

      <!-- X 軸價位刻度 -->
      <text
        :x="DEPTH_PAD_LEFT"
        :y="DEPTH_SVG_HEIGHT - 6"
        fill="#64748B"
        font-size="10"
        font-family="JetBrains Mono, monospace"
      >
        {{ formatPrice(depthChartAction.depthChartGeometry.value.minPrice, marketStore.pricePrecision) }}
      </text>
      <text
        :x="depthChartAction.depthChartGeometry.value.midX"
        :y="DEPTH_SVG_HEIGHT - 6"
        text-anchor="middle"
        fill="#669DF6"
        font-size="10"
        font-family="JetBrains Mono, monospace"
      >
        {{ formatPrice(depthChartAction.depthChartGeometry.value.midPrice, marketStore.pricePrecision) }}
      </text>
      <text
        :x="DEPTH_SVG_WIDTH - DEPTH_PAD_RIGHT"
        :y="DEPTH_SVG_HEIGHT - 6"
        text-anchor="end"
        fill="#64748B"
        font-size="10"
        font-family="JetBrains Mono, monospace"
      >
        {{ formatPrice(depthChartAction.depthChartGeometry.value.maxPrice, marketStore.pricePrecision) }}
      </text>
    </svg>
  </div>
</template>
