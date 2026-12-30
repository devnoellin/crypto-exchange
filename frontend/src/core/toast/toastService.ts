import { reactive } from 'vue'

export type ToastVariant = 'success' | 'error' | 'info' | 'warning'

export interface ToastItem {
  id: number
  variant: ToastVariant
  message: string
}

const DEFAULT_TOAST_DURATION_MS = 3_500

let nextToastId = 1

export const toastState = reactive<{ items: ToastItem[] }>({
  items: [],
})

export function pushToast(
  variant: ToastVariant,
  message: string,
  durationMs = DEFAULT_TOAST_DURATION_MS,
): void {
  const id = nextToastId++

  toastState.items.push({ id, variant, message })

  window.setTimeout(() => {
    dismissToast(id)
  }, durationMs)
}

export function dismissToast(id: number): void {
  const index = toastState.items.findIndex((item) => item.id === id)

  if (index >= 0) {
    toastState.items.splice(index, 1)
  }
}
