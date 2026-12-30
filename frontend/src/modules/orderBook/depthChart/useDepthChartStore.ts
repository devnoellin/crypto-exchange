import { ref } from 'vue'
import { defineStore } from 'pinia'
import type { DepthPoint } from './depthChartGeometry'

export const useDepthChartStore = defineStore('orderBookDepthChart', () => {
  const hoveredDepthPoint = ref<DepthPoint | null>(null)

  return {
    hoveredDepthPoint,
  }
})
