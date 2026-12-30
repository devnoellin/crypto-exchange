#!/usr/bin/env node
/**
 * Crypto Exchange 一鍵全專案 DoD 驗收腳本（供開發者、AI 代理與 CI 共用）。
 * 用法：
 *   node scripts/verify-all.mjs                  # 全端完整驗證
 *   node scripts/verify-all.mjs --frontend-only  # 僅驗證前端與靜態紅線
 *   node scripts/verify-all.mjs --backend-only   # 僅驗證後端與靜態紅線
 */

import { execSync } from 'node:child_process'
import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const rootDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
const args = new Set(process.argv.slice(2))
const isFrontendOnly = args.has('--frontend-only')
const isBackendOnly = args.has('--backend-only')

function runStep(title, command) {
  console.log(`\n▶ ${title}`)
  execSync(command, { cwd: rootDir, stdio: 'inherit' })
}

function verifyZeroMockInDist() {
  console.log('\n▶ 檢查 Production dist/ 零 Mock 殘留')
  const distDir = path.join(rootDir, 'frontend/dist')
  const forbiddenPatterns = ['devMockEngine', 'CyberMockTrader', 'mockHttpAdapter']

  function scanDir(dir) {
    for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
      const fullPath = path.join(dir, entry.name)
      if (entry.isDirectory()) {
        scanDir(fullPath)
      } else if (entry.name.endsWith('.js') || entry.name.endsWith('.css') || entry.name.endsWith('.html')) {
        const content = fs.readFileSync(fullPath, 'utf8')
        for (const token of forbiddenPatterns) {
          if (content.includes(token)) {
            throw new Error(`Production dist 檔案 ${path.relative(rootDir, fullPath)} 偵測到 Mock 殘留字樣：${token}`)
          }
        }
      }
    }
  }

  scanDir(distDir)
  console.log('✅ Production dist/ 零 Mock 殘留確認通過。')
}

runStep('驗證 i18n 雙語 Key 對齊與 @ 跳脫安全', 'node scripts/verify-i18n-sync.mjs')
runStep('執行全站架構與設計紅線靜態掃描', 'node scripts/verify-guardrails.mjs')

if (!isBackendOnly) {
  runStep('前端 TypeScript 型別檢查', 'npm --prefix frontend run type-check')
  runStep('前端 ESLint（含架構邊界與寫作規範）', 'npm --prefix frontend run lint')
  runStep('前端 Vitest 單元測試', 'npm --prefix frontend run test:unit')
  runStep('前端 Production 建置', 'npm --prefix frontend run build')
  verifyZeroMockInDist()
}

if (!isFrontendOnly) {
  runStep('後端 .NET 10 建置', 'dotnet build backend/CryptoExchange.sln')
  runStep('後端 xUnit 測試（含領域與反射架構測試）', 'dotnet test backend/CryptoExchange.sln --no-build')
}

console.log('\n🎉 Crypto Exchange 全專案 DoD 驗收全數通過！')
