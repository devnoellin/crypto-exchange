import { expect, test } from '@playwright/test'

const TEST_ACCOUNT_EMAIL = process.env.E2E_EMAIL ?? 'trader@cryptoexchange.local'
const TEST_ACCOUNT_PASSWORD = process.env.E2E_PASSWORD ?? 'Trader1234!'

test.describe('VERTEX 現貨交易所核心交易回歸流程', () => {
  test('帳密登入 → 切換深度圖 → 限價下單 → 一鍵全撤 → 檢視資金流水帳本', async ({ page }) => {
    await page.goto('/trade/BTC_USDT')
    await expect(page.getByText('VERTEX')).toBeVisible()

    // 切換至深度圖再切回 K 線圖
    await page.getByRole('button', { name: /深度圖|Depth/ }).click()
    await expect(page.getByText(/累計買盤|Cumulative Bids/)).toBeVisible()
    await page.getByRole('button', { name: /K 線圖|Chart/ }).click()

    // 前往登入頁並輸入帳密登入
    await page.getByRole('button', { name: /登入|Log In/ }).first().click()
    await expect(page).toHaveURL(/\/login/)
    await page.locator('input[type="email"]').fill(TEST_ACCOUNT_EMAIL)
    await page.locator('input[type="password"]').fill(TEST_ACCOUNT_PASSWORD)
    await page.getByRole('button', { name: /立即登入|Log In/ }).last().click()
    await expect(page).toHaveURL(/\/trade\/BTC_USDT/)

    // 下單一筆遠低於市價的限價買單，確保掛單進入當前委託
    const buyForm = page.locator('form').first()

    await buyForm.locator('input').nth(0).fill('50000')
    await buyForm.locator('input').nth(1).fill('0.01')
    await buyForm.getByRole('button', { name: /買入 BTC|Buy BTC/ }).click()

    // 驗證當前委託表格顯示該筆掛單並執行一鍵全撤
    await expect(page.getByText('50,000.00')).toBeVisible()
    await page.getByRole('button', { name: /一鍵全撤|Cancel All/ }).click()
    await page.getByRole('button', { name: /確認|Confirm/ }).click()
    await expect(page.getByText('50,000.00')).not.toBeVisible()

    // 前往資產錢包頁切換至資金流水帳本
    await page.getByRole('button', { name: /資產錢包|Wallet/ }).click()
    await expect(page).toHaveURL(/\/wallet/)
    await page.getByRole('button', { name: /資金流水帳本|Wallet Ledger/ }).click()
    await expect(page.getByText(/委託凍結|Order Freeze/)).toBeVisible()
    await expect(page.getByText(/撤單解凍|Order Unfreeze/)).toBeVisible()
  })
})
