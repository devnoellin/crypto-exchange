import { computed } from 'vue'
import { useOrderBookStore } from '../ladder/useOrderBookStore'
import {
  DEPTH_SVG_WIDTH,
  computeDepthChartGeometry,
  findNearestDepthPoint,
} from './depthChartGeometry'
import { useDepthChartStore } from './useDepthChartStore'

export function useDepthChartAction() {
  const orderBookStore = useOrderBookStore()
  const depthChartStore = useDepthChartStore()

  const depthChartGeometry = computed(() => computeDepthChartGeometry(orderBookStore.orderBook))

  function handleDepthChartPointerMove(event: MouseEvent): void {
    const geometry = depthChartGeometry.value
    const svg = event.currentTarget as SVGSVGElement | null

    if (!geometry || !svg) {
      return
    }

    const rect = svg.getBoundingClientRect()
    const relativeX = ((event.clientX - rect.left) / rect.width) * DEPTH_SVG_WIDTH

    depthChartStore.hoveredDepthPoint = findNearestDepthPoint(geometry.allPoints, relativeX)
  }

  function clearHoveredDepth(): void {
    depthChartStore.hoveredDepthPoint = null
  }

  return {
    depthChartGeometry,
    handleDepthChartPointerMove,
    clearHoveredDepth,
  }
}
