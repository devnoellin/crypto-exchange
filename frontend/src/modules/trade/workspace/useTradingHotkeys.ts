import { onMounted, onUnmounted } from 'vue'

export interface HotkeyHandlers {
  onFocusSearch: () => void
  onFocusBuy: () => void
  onFocusSell: () => void
  onToggleHelp: () => void
}

function isEditableElement(target: EventTarget | null): boolean {
  if (!(target instanceof HTMLElement)) {
    return false
  }

  const tagName = target.tagName.toLowerCase()

  return tagName === 'input' || tagName === 'textarea' || tagName === 'select' || target.isContentEditable
}

export function useTradingHotkeys(handlers: HotkeyHandlers): void {
  function handleKeydown(event: KeyboardEvent): void {
    if (event.metaKey || event.ctrlKey || event.altKey) {
      return
    }

    if (isEditableElement(event.target)) {
      return
    }

    if (event.key === '/') {
      event.preventDefault()
      handlers.onFocusSearch()

      return
    }

    if (event.key === '?') {
      event.preventDefault()
      handlers.onToggleHelp()

      return
    }

    const lowered = event.key.toLowerCase()

    if (lowered === 'b') {
      event.preventDefault()
      handlers.onFocusBuy()

      return
    }

    if (lowered === 's') {
      event.preventDefault()
      handlers.onFocusSell()
    }
  }

  onMounted(() => {
    window.addEventListener('keydown', handleKeydown)
  })

  onUnmounted(() => {
    window.removeEventListener('keydown', handleKeydown)
  })
}
