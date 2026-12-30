/**
 * 依據交易快捷鍵定位目標容器並聚焦內部輸入框。
 */
export function focusInputInsideTarget(targetName: string): void {
  const container = document.querySelector(`[data-hotkey-target="${targetName}"]`)

  if (!container) {
    return
  }

  const input =
    container instanceof HTMLInputElement ? container : container.querySelector('input')

  input?.focus()
}
