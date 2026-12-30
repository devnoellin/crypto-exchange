import type { PendingOrderConfirmation } from '../trade.types'
import { useLargeOrderConfirmStore } from './useLargeOrderConfirmStore'

type ConfirmOrderHandler = () => Promise<boolean>

let activeConfirmHandler: ConfirmOrderHandler | null = null

export function useLargeOrderConfirmAction() {
  const confirmStore = useLargeOrderConfirmStore()

  function openConfirmation(
    confirmation: PendingOrderConfirmation,
    onConfirm: ConfirmOrderHandler,
  ): void {
    confirmStore.pendingConfirmation = confirmation
    activeConfirmHandler = onConfirm
  }

  function cancelPendingConfirmation(): void {
    confirmStore.pendingConfirmation = null
    activeConfirmHandler = null
  }

  async function confirmPendingOrder(): Promise<boolean> {
    const handler = activeConfirmHandler

    confirmStore.pendingConfirmation = null
    activeConfirmHandler = null

    if (!handler) {
      return false
    }

    return handler()
  }

  return {
    openConfirmation,
    cancelPendingConfirmation,
    confirmPendingOrder,
  }
}
