import { describe, expect, it } from 'vitest'
import {
  formatCompactVolume,
  formatPrice,
  formatQuantity,
  formatSignedPercent,
  generateClientOrderId,
} from '@/core/utils/format'

describe('core/utils/format', () => {
  it('應正確格式化價格與千分位精度', () => {
    expect(formatPrice(96520.5, 2)).toBe('96,520.50')
    expect(formatPrice(0.385, 4)).toBe('0.3850')
    expect(formatQuantity(0.125, 5)).toBe('0.12500')
  })

  it('應正確加上正負號漲跌幅', () => {
    expect(formatSignedPercent(3.456)).toBe('+3.46%')
    expect(formatSignedPercent(-1.2)).toBe('-1.20%')
    expect(formatSignedPercent(0)).toBe('0.00%')
  })

  it('應正確縮寫成交量級距', () => {
    expect(formatCompactVolume(2_500_000_000)).toBe('2.50B')
    expect(formatCompactVolume(48_250_000)).toBe('48.25M')
    expect(formatCompactVolume(12_400)).toBe('12.40K')
  })

  it('應產生唯一且帶 vx- 前綴的冪等訂單編號', () => {
    const first = generateClientOrderId()
    const second = generateClientOrderId()

    expect(first.startsWith('vx-')).toBe(true)
    expect(first).not.toBe(second)
  })
})
