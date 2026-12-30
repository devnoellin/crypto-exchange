#!/usr/bin/env node
/**
 * Crypto Exchange 全站架構與設計紅線靜態掃描：
 * 1. 前端：禁止殘留已淘汰的高飽和螢光色碼、第三方品牌色票前綴與外露 DEV MOCK 標籤。
 * 2. 前端：強制純 Enterprise 能力導向模組結構（禁 `*Module` 尾碼、禁內部再拆 view/action/store 子資料夾與 auth）。
 * 3. 後端：強制 Infrastructure Repositories / Configurations 一檔一類別、禁止測試專案混入 src/。
 */

import { execSync } from 'node:child_process'
import fs from 'node:fs'
import { buildForbiddenRegex } from './load-forbidden-terms.mjs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const rootDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
const violations = []

function walkFiles(dir, extensions) {
  if (!fs.existsSync(dir)) {
    return []
  }

  const results = []
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    if (entry.name === 'node_modules' || entry.name === 'bin' || entry.name === 'obj' || entry.name === 'dist') {
      continue
    }

    const fullPath = path.join(dir, entry.name)
    if (entry.isDirectory()) {
      results.push(...walkFiles(fullPath, extensions))
    } else if (extensions.some((ext) => entry.name.endsWith(ext))) {
      results.push(fullPath)
    }
  }
  return results
}

function relativePath(fullPath) {
  return path.relative(rootDir, fullPath)
}

// 1. 前端色票與產品隔離紅線
const frontendSrcDir = path.join(rootDir, 'frontend/src')
const tailwindConfigPath = path.join(rootDir, 'frontend/tailwind.config.ts')
const frontendFiles = [...walkFiles(frontendSrcDir, ['.vue', '.ts', '.css']), tailwindConfigPath]

const FORBIDDEN_HEX_REGEX = /#(00D68F|FF4D6D|22D3EE|38BDF8)\b/i
const FORBIDDEN_BRAND_PREFIX_REGEX = /\bgoogle-(blue|red|yellow|green)\b/i
const INVALID_TW_OPACITY = /(?:bg|text|border|ring|from|via|to|fill|stroke|shadow|divide|outline)-[a-z0-9-]+\/(12|18|22|28|32|38|42|48|52|58|62|68|72|78|82|88|92|98)\b/

for (const filePath of frontendFiles) {
  if (!fs.existsSync(filePath)) {
    continue
  }

  const content = fs.readFileSync(filePath, 'utf8')
  const rel = relativePath(filePath)
  const isMockFile = rel.startsWith('frontend/src/mocks/')

  if (FORBIDDEN_HEX_REGEX.test(content)) {
    violations.push(`[Frontend Color] ${rel} 包含已淘汰的高飽和色碼，請改用 tailwind.config.ts 低飽和語意 Token`)
  }

  if (FORBIDDEN_BRAND_PREFIX_REGEX.test(content)) {
    violations.push(`[Frontend Token] ${rel} 包含第三方品牌前綴 (google-*)，請改用 trade-* / status-* 語意 Token`)
  }

  if (INVALID_TW_OPACITY.test(content)) {
    violations.push(`[Tailwind Opacity] ${rel} 含 Tailwind v3 無效透明度簡寫（請改用 /[0.xx] 或 5 的倍數）`)
  }

  if (!isMockFile && /\bDEV MOCK\b/.test(content)) {
    violations.push(`[Frontend Demo] ${rel} 不得在正式介面外露 'DEV MOCK' 字樣`)
  }

  if (/\/dev\/ui-kit\b/.test(content)) {
    violations.push(`[Frontend Demo] ${rel} 不得保留 '/dev/ui-kit' 路由或開發展示入口`)
  }
}

// 1b. 正式產品文案真實化紅線（禁止外露模擬／測試／水龍頭／Demo 字樣）
const localeFiles = [
  ...walkFiles(path.join(frontendSrcDir, 'core/i18n/locales'), ['.ts']),
  path.join(rootDir, 'frontend/index.html'),
]
const FORBIDDEN_SIMULATION_COPY = buildForbiddenRegex(['simulationCopy', 'uiCopy'], /(模擬|測試幣|水龍頭|沙龍|會話|測試帳號|Demo\s*帳號|Simulated|\bFaucet\b|\bDemo\b)/)

for (const filePath of localeFiles) {
  if (!fs.existsSync(filePath)) {
    continue
  }

  const lines = fs.readFileSync(filePath, 'utf8').split('\n')
  lines.forEach((line, idx) => {
    // 僅檢查字串值本身，避免誤判程式 key 名稱
    const valuePart = line.includes(':') ? line.slice(line.indexOf(':') + 1) : line
    const match = valuePart.match(FORBIDDEN_SIMULATION_COPY)
    if (match) {
      violations.push(
        `[Product Realism] ${relativePath(filePath)}:${idx + 1} 含有模擬/測試出戲字樣 '${match[0]}'，請改用真實產品用語`,
      )
    }
  })
}

// 2. 前端純 Enterprise 能力導向模組結構（單一 <capability>/ 或兩層 <domain>/<capability>/，禁 *Module 尾碼）、容量、單一 Store 與禁止 src/dev/ 檢查
const forbiddenDevDir = path.join(frontendSrcDir, 'dev')
if (fs.existsSync(forbiddenDevDir)) {
  violations.push('[Frontend Layout] 正式專案禁止保留 frontend/src/dev/ 開發展示目錄，請移除！')
}

const modulesDir = path.join(frontendSrcDir, 'modules')
const MAX_MODULE_FILES = 12
const FORBIDDEN_SUBDIRS = new Set(['view', 'views', 'action', 'actions', 'store', 'stores', 'api', 'apis'])
const FORBIDDEN_UI_CONTAINER_DIRS = new Set([
  'page',
  'pages',
  'drawer',
  'drawers',
  'dialog',
  'dialogs',
  'modal',
  'modals',
  'form',
  'forms',
  'panel',
  'panels',
  'popup',
  'popups',
  'tab',
  'tabs',
  'lightbox',
  'orderform',
])
const FORBIDDEN_BACKEND_MONOLITH_FILES = new Set([
  'AdminController.cs',
  'AdminService.cs',
  'AdminRepository.cs',
  'LobbyController.cs',
])

function countNonDotFiles(dir) {
  let total = 0
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    if (entry.name.startsWith('.')) {
      continue
    }
    const fullPath = path.join(dir, entry.name)
    if (entry.isDirectory()) {
      total += countNonDotFiles(fullPath)
    } else {
      total += 1
    }
  }
  return total
}

function checkCapabilityDirectory(capDir, displayPath) {
  const entries = fs.readdirSync(capDir, { withFileTypes: true })
  const directFiles = entries.filter((entry) => entry.isFile() && !entry.name.startsWith('.'))
  const childDirs = entries.filter((entry) => entry.isDirectory() && !entry.name.startsWith('.'))
  const storeFiles = directFiles.filter((entry) => /^use\w+(?:Store|State)\.ts$/.test(entry.name))

  if (storeFiles.length > 1) {
    violations.push(
      `[Capability Boundary] ${displayPath} 內宣告了 ${storeFiles.length} 顆 Store（${storeFiles.map((f) => f.name).join(', ')}），單一能力目錄僅允許 1 顆專屬 Store，請拆分為獨立能力子目錄`,
    )
  }

  for (const child of childDirs) {
    if (FORBIDDEN_SUBDIRS.has(child.name.toLowerCase())) {
      violations.push(`[Frontend Module] ${displayPath}/${child.name} 禁止建立技術分層子資料夾，請改依業務能力切分`)
    }
    if (FORBIDDEN_UI_CONTAINER_DIRS.has(child.name.toLowerCase())) {
      violations.push(
        `[Capability Naming] ${displayPath}/${child.name} 禁止以 UI 容器詞（${child.name}）命名能力目錄，請改用具業務語意的能力名稱`,
      )
    }
  }
}

const specDocPath = path.join(rootDir, 'docs/SPEC.md')
if (fs.existsSync(specDocPath)) {
  const specContent = fs.readFileSync(specDocPath, 'utf8')
  if (!/(?:Capability Map|功能能力清冊)/.test(specContent)) {
    violations.push('[Capability Planning] docs/SPEC.md 必須先規劃「功能能力清冊（Capability Map）」再建立模組')
  }
}

if (fs.existsSync(modulesDir)) {
  for (const modEntry of fs.readdirSync(modulesDir, { withFileTypes: true })) {
    if (!modEntry.isDirectory()) {
      continue
    }

    if (modEntry.name === 'auth' || modEntry.name === 'authModule') {
      violations.push(`[Frontend Module] 禁止建立 ${modEntry.name}，請使用 login / register / account`)
    }

    if (modEntry.name.endsWith('Module')) {
      violations.push(
        `[Frontend Module] frontend/src/modules/${modEntry.name} 禁止使用 *Module 尾碼，請採純 Enterprise 能力命名（src/modules/<capability>/ 或 src/modules/<domain>/<capability>/）`,
      )
    }

    if (FORBIDDEN_UI_CONTAINER_DIRS.has(modEntry.name.toLowerCase())) {
      violations.push(
        `[Capability Naming] frontend/src/modules/${modEntry.name} 禁止以 UI 容器詞（${modEntry.name}）命名能力目錄，請改用具業務語意的能力名稱`,
      )
    }

    const modPath = path.join(modulesDir, modEntry.name)
    const modEntries = fs.readdirSync(modPath, { withFileTypes: true })
    const directFiles = modEntries.filter((entry) => entry.isFile() && !entry.name.startsWith('.'))
    const childDirs = modEntries.filter((entry) => entry.isDirectory() && !entry.name.startsWith('.'))

    for (const child of childDirs) {
      if (FORBIDDEN_SUBDIRS.has(child.name.toLowerCase())) {
        violations.push(
          `[Frontend Module] ${relativePath(path.join(modPath, child.name))} 禁止建立技術分層子資料夾，請改依業務能力切分`,
        )
      }
      if (child.name.endsWith('Module')) {
        violations.push(
          `[Frontend Module] frontend/src/modules/${modEntry.name}/${child.name} 禁止使用 *Module 尾碼，請採純能力名稱`,
        )
      }
      if (FORBIDDEN_UI_CONTAINER_DIRS.has(child.name.toLowerCase())) {
        violations.push(
          `[Capability Naming] frontend/src/modules/${modEntry.name}/${child.name} 禁止以 UI 容器詞（${child.name}）命名能力目錄，請改用具業務語意的能力名稱`,
        )
      }
    }

    if (childDirs.length > 0) {
      if (childDirs.length === 1) {
        violations.push(
          `[Capability Boundary] frontend/src/modules/${modEntry.name} 領域資料夾僅含單一子能力（${childDirs[0].name}），禁止建立冗餘單子層包裹，請扁平化為單一能力目錄`,
        )
      }
      // Enterprise 兩層能力樹模式：src/modules/<domain>/<capability>/
      const domainRootStores = directFiles.filter((entry) => /^use\w+(?:Store|State)\.ts$/.test(entry.name))
      if (domainRootStores.length > 0) {
        violations.push(
          `[Capability Boundary] frontend/src/modules/${modEntry.name} 領域父層禁止直接放 Store（${domainRootStores.map((f) => f.name).join(', ')}），請下移至專屬能力子目錄`,
        )
      }
      for (const cap of childDirs) {
        if (FORBIDDEN_SUBDIRS.has(cap.name.toLowerCase())) {
          continue
        }
        const capPath = path.join(modPath, cap.name)
        const capFileCount = countNonDotFiles(capPath)
        if (capFileCount > MAX_MODULE_FILES) {
          violations.push(
            `[Frontend Module] frontend/src/modules/${modEntry.name}/${cap.name} 共 ${capFileCount} 個檔案（硬上限 ${MAX_MODULE_FILES} 檔），請再拆分獨立能力`,
          )
        }
        checkCapabilityDirectory(capPath, `frontend/src/modules/${modEntry.name}/${cap.name}`)
      }
    } else {
      // Enterprise 單一能力模組模式：src/modules/<capability>/
      const moduleFileCount = countNonDotFiles(modPath)
      if (moduleFileCount > MAX_MODULE_FILES) {
        violations.push(
          `[Frontend Module] frontend/src/modules/${modEntry.name} 共 ${moduleFileCount} 個檔案（硬上限 ${MAX_MODULE_FILES} 檔），請拆分為兩層能力樹 src/modules/<domain>/<capability>/`,
        )
      }
      checkCapabilityDirectory(modPath, `frontend/src/modules/${modEntry.name}`)
    }
  }

  for (const testFile of walkFiles(modulesDir, ['.spec.ts', '.test.ts'])) {
    violations.push(
      `[Frontend Module] ${relativePath(testFile)} 測試檔禁止混入 src/modules/，請集中放置於 frontend/tests/`,
    )
  }
}

// 3. 後端一檔一類別與目錄邊界檢查
const backendSrcDir = path.join(rootDir, 'backend/src')
if (fs.existsSync(backendSrcDir)) {
  for (const entry of fs.readdirSync(backendSrcDir, { withFileTypes: true })) {
    if (entry.isDirectory() && entry.name.endsWith('.Tests')) {
      violations.push(`[Backend Layout] 測試專案 ${entry.name} 應放置於 backend/tests/ 而非 backend/src/`)
    }
  }
}

const LEGACY_MEGA_FILES = [
  'backend/src/CryptoExchange.Application/Contracts/RepositoriesAndPorts.cs',
  'backend/src/CryptoExchange.Application/DTOs/ExchangeDtos.cs',
  'backend/src/CryptoExchange.Infrastructure/Persistence/Repositories.cs',
  'backend/src/CryptoExchange.Infrastructure/Security/SecurityServices.cs',
]

for (const legacyRel of LEGACY_MEGA_FILES) {
  if (fs.existsSync(path.join(rootDir, legacyRel))) {
    violations.push(`[Backend Layout] 禁止恢復巨型大雜燴單檔：${legacyRel}`)
  }
}

const SINGLE_CLASS_DIRS = [
  path.join(rootDir, 'backend/src/CryptoExchange.Infrastructure/Persistence/Repositories'),
  path.join(rootDir, 'backend/src/CryptoExchange.Infrastructure/Persistence/Configurations'),
]

for (const dir of SINGLE_CLASS_DIRS) {
  for (const csFile of walkFiles(dir, ['.cs'])) {
    const content = fs.readFileSync(csFile, 'utf8')
    const classMatches = content.match(/\bpublic\s+(?:sealed\s+|abstract\s+)?class\s+\w+/g) ?? []
    if (classMatches.length > 1) {
      violations.push(
        `[Backend Single-Class] ${relativePath(csFile)} 宣告了 ${classMatches.length} 個公開類別，請拆分為一檔一類別`,
      )
    }
  }
}

// 4. 檔案行數上限防線（防止上帝類別 / 巨型頁面回流，統一 450 行硬上限，含 src/mocks/）
const MAX_FRONTEND_LINES = 450
const MAX_BACKEND_LINES = 450
const FRONTEND_CJK_EXEMPT_PREFIXES = [
  'frontend/src/core/i18n/',
  'frontend/src/core/data/',
  'frontend/src/mocks/',
  'frontend/tests/',
]
const CJK_CHAR_REGEX = /[\u4e00-\u9fff]/
const ALLOWED_LOCALE_LABELS_REGEX = /'繁體中文'|"繁體中文"|'繁中'|"繁中"/g
const DEV_DIAGNOSTIC_LOG_REGEX = /\bconsole\.(?:warn|error|info)\s*\(/
const BACKEND_DTO_OR_MODEL_SUFFIX_REGEX = /(?:Dtos|Requests|Responses|Models)\.cs$/
const BACKEND_TOP_LEVEL_TYPE_REGEX =
  /^\s*(?:public|internal)\s+(?:sealed\s+|abstract\s+|static\s+|partial\s+)*(?:class|interface|enum|struct)\s+(\w+)/gm
const BACKEND_BLOCKING_ASYNC_REGEX = /\basync\s+void\b|\.Wait\(\)|\.GetAwaiter\(\)\.GetResult\(\)/
const BACKEND_BANNED_TERMS_REGEX = buildForbiddenRegex('backendCodeTerms', /\b(?:Faucet|Salon|Demo)\b|沙龍|水龍頭|測試幣|會話/i, 'i')
const MAX_BACKEND_PROGRAM_LINES = 80
const MAX_BACKEND_METHOD_LINES = 60

for (const filePath of walkFiles(frontendSrcDir, ['.vue', '.ts'])) {
  const rel = relativePath(filePath)
  const lineCount = fs.readFileSync(filePath, 'utf8').split('\n').length
  if (lineCount > MAX_FRONTEND_LINES) {
    violations.push(`[Line Budget] ${rel} 共 ${lineCount} 行（上限 ${MAX_FRONTEND_LINES} 行），請拆分元件或 composable`)
  }
}

// 4b. 前端 Coding Style 靜態防線：單行控制區塊、泛稱變數 data、View 層零非 DOM 狀態
const SINGLE_LINE_CONTROL_BLOCK_REGEX =
  /\{\s*(?:return\b[^}\n]*|continue\b[^}\n]*|break\b[^}\n]*|throw\b[^}\n]*)\}/
const STANDALONE_DATA_DECL_REGEX = /\b(?:const|let|var)\s+data\b/
const FUNCTION_PARAM_LIST_REGEX =
  /(?:function\s*\w*(?:<[^>{}]*>)?|(?:async\s+)?(?:\w+)\s*(?:<[^>{}]*>)?|=>\s*|\bcatch\s*)?\(([^()]*)\)\s*(?::\s*[^={;\n]+)?(?:\{|=>)/g
const VIEW_REACTIVE_STATE_REGEX = /\b(?:const|let)\s+(\w+)\s*=\s*(ref|reactive)(?:<([^>]+)>)?\s*\(/g
const ALLOWED_DOM_REF_NAME_REGEX = /(?:Ref|El|Node)$/
const ALLOWED_DOM_REF_TYPE_REGEX = /\b(?:HTMLElement|HTMLCanvasElement|HTMLDivElement|HTMLInputElement|SVGElement|Element)\b/
const FORBIDDEN_VIEW_STORE_MUTATION_REGEX =
  /\b\w+Store\.(?:set|toggle|clear|reset|open|close|update|select|add|remove|push|patch|mark|switch|step|start|stop|apply|prefill)[A-Z]\w*\s*\(/
const FORBIDDEN_VIEW_STORE_ASSIGNMENT_REGEX = /\b\w+Store(?:\.\w+)+\s*=(?!=)/
const FORBIDDEN_STORE_FUNCTION_DECL_REGEX = /\bfunction\s+\w*\s*\(/
const FORBIDDEN_STORE_ARROW_VAR_REGEX =
  /\b(?:const|let|var)\s+\w+\s*(?::[^=]+)?=\s*(?:async\s*)?(?:\([^)]*\)|[A-Za-z_$]\w*)\s*(?::[^=]+)?=>/
const FORBIDDEN_STORE_SIDE_EFFECT_REGEX =
  /\b(localStorage|sessionStorage|window\.|document\.|setTimeout|setInterval|requestAnimationFrame|addEventListener|onMounted|watch\s*\(|fetch\s*\()/
const FORBIDDEN_VIEW_FUNCTION_DECL_REGEX = /^(?:async\s+)?function\s+([A-Za-z_$][\w$]*)\s*\(/gm
const FORBIDDEN_VIEW_ARROW_FN_REGEX =
  /^const\s+([A-Za-z_$][\w$]*)\s*=\s*(?:async\s*)?\([^)]*\)\s*(?::[^=]+)?=>/gm
const FORBIDDEN_VIEW_CONTROL_FLOW_REGEX = /\b(?:if|for|while)\s*\(/
const FORBIDDEN_VIEW_ASYNC_REGEX = /\b(?:async|await)\b|\btry\s*\{|\bPromise\./
const FORBIDDEN_VUE_LOCALE_BRANCH_REGEX = /(?:locale|currentLocale)(?:\.value)?\s*(?:===|!==)\s*['"](?:en-US|zh-TW)['"]/
const FORBIDDEN_VIEW_GLOBAL_DOM_TIMER_REGEX =
  /\b(?:window|document)\.|(?:\bsetTimeout|\bsetInterval|\brequestAnimationFrame)\s*\(/

function stripCommentsAndStrings(snippet) {
  let out = ''
  let index = 0
  while (index < snippet.length) {
    const ch = snippet[index]
    const next = snippet[index + 1]
    if (ch === '/' && next === '/') {
      const nl = snippet.indexOf('\n', index + 2)
      if (nl === -1) {
        break
      }
      out += '\n'
      index = nl + 1
      continue
    }
    if (ch === '/' && next === '*') {
      const end = snippet.indexOf('*/', index + 2)
      const slice = end === -1 ? snippet.slice(index) : snippet.slice(index, end + 2)
      out += slice.replace(/[^\n]/g, ' ')
      index = end === -1 ? snippet.length : end + 2
      continue
    }
    if (ch === "'" || ch === '"') {
      const quote = ch
      out += quote
      index += 1
      while (index < snippet.length && snippet[index] !== quote && snippet[index] !== '\n') {
        if (snippet[index] === '\\' && index + 1 < snippet.length) {
          index += 2
          continue
        }
        index += 1
      }
      if (index < snippet.length && snippet[index] === quote) {
        out += quote
        index += 1
      }
      continue
    }
    out += ch
    index += 1
  }
  return out
}

function stripHtmlComments(source) {
  return source.replace(/<!--[\s\S]*?-->/g, '')
}

function hasStandaloneDataParam(paramList) {
  const withoutDestructuring = paramList.replace(/\{[^{}]*\}/g, '')
  const segments = withoutDestructuring.split(',')
  for (const segment of segments) {
    const trimmed = segment.trim()
    if (/^(?:(?:public|private|protected|readonly)\s+)*(?:\.\.\.)?data(?:\s*[?:=]|$)/.test(trimmed)) {
      return true
    }
  }
  return false
}

function stripCommentsPreserveLines(source) {
  const withoutHtmlAndBlock = source
    .replace(/<!--[\s\S]*?-->/g, (match) => match.replace(/[^\n]/g, ' '))
    .replace(/\/\*[\s\S]*?\*\//g, (match) => match.replace(/[^\n]/g, ' '))
  return withoutHtmlAndBlock
    .split('\n')
    .map((line) => line.replace(/(?<!:|\\)\/\/.*$/, ''))
    .join('\n')
}

function checkFrontendHardcodedCjk(relPath, content) {
  if (FRONTEND_CJK_EXEMPT_PREFIXES.some((prefix) => relPath.startsWith(prefix))) {
    return
  }
  const stripped = stripCommentsPreserveLines(content)
  stripped.split('\n').forEach((line, idx) => {
    if (!CJK_CHAR_REGEX.test(line)) {
      return
    }
    if (DEV_DIAGNOSTIC_LOG_REGEX.test(line)) {
      return
    }
    const withoutAllowedLabels = line.replace(ALLOWED_LOCALE_LABELS_REGEX, '')
    if (CJK_CHAR_REGEX.test(withoutAllowedLabels)) {
      violations.push(`[i18n 硬編碼中文] ${relPath}:${idx + 1} 出現未抽離至 i18n 的中文字串`)
    }
  })
}

function stripCSharpSource(source, stripStrings) {
  let out = ''
  let i = 0
  const len = source.length
  while (i < len) {
    const ch = source[i]
    const next = source[i + 1]
    if (ch === '/' && next === '/') {
      while (i < len && source[i] !== '\n') {
        out += ' '
        i += 1
      }
      continue
    }
    if (ch === '/' && next === '*') {
      out += '  '
      i += 2
      while (i < len && !(source[i] === '*' && source[i + 1] === '/')) {
        out += source[i] === '\n' ? '\n' : ' '
        i += 1
      }
      if (i < len) {
        out += '  '
        i += 2
      }
      continue
    }
    const isVerbatimStart =
      (ch === '@' && next === '"') ||
      (ch === '$' && next === '@' && source[i + 2] === '"') ||
      (ch === '@' && next === '$' && source[i + 2] === '"')
    if (isVerbatimStart) {
      const prefixLen = ch === '@' && next === '"' ? 2 : 3
      out += stripStrings ? ' '.repeat(prefixLen - 1) + '"' : source.slice(i, i + prefixLen)
      i += prefixLen
      while (i < len) {
        if (source[i] === '"' && source[i + 1] === '"') {
          out += stripStrings ? '  ' : '""'
          i += 2
          continue
        }
        if (source[i] === '"') {
          out += '"'
          i += 1
          break
        }
        out += stripStrings ? (source[i] === '\n' ? '\n' : ' ') : source[i]
        i += 1
      }
      continue
    }
    if (ch === '"' && next === '"' && source[i + 2] === '"') {
      let quoteCount = 0
      while (i + quoteCount < len && source[i + quoteCount] === '"') {
        quoteCount += 1
      }
      const delim = '"'.repeat(quoteCount)
      out += stripStrings ? ' '.repeat(quoteCount) : delim
      i += quoteCount
      while (i < len) {
        if (source.startsWith(delim, i)) {
          out += stripStrings ? ' '.repeat(quoteCount) : delim
          i += quoteCount
          break
        }
        out += stripStrings ? (source[i] === '\n' ? '\n' : ' ') : source[i]
        i += 1
      }
      continue
    }
    if (ch === '"' || (ch === '$' && next === '"')) {
      const isInterpolated = ch === '$'
      const prefixLen = isInterpolated ? 2 : 1
      out += stripStrings ? ' '.repeat(prefixLen - 1) + '"' : source.slice(i, i + prefixLen)
      i += prefixLen
      let interpBraceDepth = 0
      let inNestedString = false
      while (i < len && source[i] !== '\n') {
        if (inNestedString) {
          if (source[i] === '\\' && i + 1 < len) {
            out += stripStrings ? '  ' : source.slice(i, i + 2)
            i += 2
            continue
          }
          if (source[i] === '"') {
            inNestedString = false
          }
          out += stripStrings ? ' ' : source[i]
          i += 1
          continue
        }
        if (isInterpolated && interpBraceDepth > 0) {
          if (source[i] === '"') {
            inNestedString = true
          } else if (source[i] === '{') {
            interpBraceDepth += 1
          } else if (source[i] === '}') {
            interpBraceDepth -= 1
          }
          out += stripStrings ? ' ' : source[i]
          i += 1
          continue
        }
        if (source[i] === '\\' && i + 1 < len) {
          out += stripStrings ? '  ' : source.slice(i, i + 2)
          i += 2
          continue
        }
        if (isInterpolated && source[i] === '{') {
          if (source[i + 1] === '{') {
            out += stripStrings ? '  ' : '{{'
            i += 2
            continue
          }
          interpBraceDepth += 1
          out += stripStrings ? ' ' : '{'
          i += 1
          continue
        }
        if (source[i] === '"') {
          out += '"'
          i += 1
          break
        }
        out += stripStrings ? ' ' : source[i]
        i += 1
      }
      continue
    }
    if (ch === "'") {
      out += "'"
      i += 1
      while (i < len && source[i] !== '\n') {
        if (source[i] === '\\' && i + 1 < len) {
          out += stripStrings ? '  ' : source.slice(i, i + 2)
          i += 2
          continue
        }
        if (source[i] === "'") {
          out += "'"
          i += 1
          break
        }
        out += stripStrings ? ' ' : source[i]
        i += 1
      }
      continue
    }
    out += ch
    i += 1
  }
  return out
}

function hasCSharpEmptyCatchBlock(cleanSource) {
  let searchFrom = 0
  while (searchFrom < cleanSource.length) {
    const catchIdx = cleanSource.indexOf('catch', searchFrom)
    if (catchIdx === -1) return false
    const prevChar = catchIdx > 0 ? cleanSource[catchIdx - 1] : ' '
    const nextChar = cleanSource[catchIdx + 5] ?? ' '
    if (/[A-Za-z0-9_$]/.test(prevChar) || /[A-Za-z0-9_$]/.test(nextChar)) {
      searchFrom = catchIdx + 5
      continue
    }
    const openBrace = cleanSource.indexOf('{', catchIdx + 5)
    if (openBrace === -1) return false
    const header = cleanSource.slice(catchIdx + 5, openBrace).trim()
    if (header.length > 0 && !header.startsWith('(')) {
      searchFrom = catchIdx + 5
      continue
    }
    let depth = 1
    let cursor = openBrace + 1
    while (cursor < cleanSource.length && depth > 0) {
      if (cleanSource[cursor] === '{') depth += 1
      else if (cleanSource[cursor] === '}') depth -= 1
      cursor += 1
    }
    const body = cleanSource.slice(openBrace + 1, cursor - 1).trim()
    if (body.length === 0) return true
    searchFrom = cursor
  }
  return false
}

function checkCSharpMethodLengths(relPath, cleanSource) {
  const lines = cleanSource.split('\n')
  let i = 0
  while (i < lines.length) {
    const trimmed = lines[i].trim()
    const attrPrefixMatch = trimmed.match(/^(?:\[[^\]]*\]\s*)*/)
    const withoutAttrs = trimmed.slice(attrPrefixMatch ? attrPrefixMatch[0].length : 0)
    const isMemberHeader =
      /^(?:public|private|protected|internal)\b/.test(withoutAttrs) &&
      !/\b(?:class|interface|enum|struct|record|namespace|delegate|event)\b/.test(withoutAttrs) &&
      withoutAttrs.includes('(')
    if (!isMemberHeader) {
      i += 1
      continue
    }
    const firstParenInWithoutAttrs = withoutAttrs.indexOf('(')
    const beforeParen = withoutAttrs.slice(0, firstParenInWithoutAttrs)
    if (beforeParen.includes('=')) {
      i += 1
      continue
    }
    const nameMatch = beforeParen.match(/([A-Za-z_]\w*)(?:<[^>()]+>)?\s*$/)
    const methodName = nameMatch ? nameMatch[1] : 'unknown'

    const attrOffsetInLine = lines[i].indexOf(withoutAttrs)
    let lineIdx = i
    let colIdx = attrOffsetInLine + firstParenInWithoutAttrs
    let parenDepth = 0
    let foundParenEnd = false
    while (lineIdx < lines.length && !foundParenEnd) {
      const lineStr = lines[lineIdx]
      for (let c = colIdx; c < lineStr.length; c += 1) {
        if (lineStr[c] === '(') parenDepth += 1
        else if (lineStr[c] === ')') {
          parenDepth -= 1
          if (parenDepth === 0) {
            colIdx = c + 1
            foundParenEnd = true
            break
          }
        }
      }
      if (!foundParenEnd) {
        lineIdx += 1
        colIdx = 0
      }
    }
    if (!foundParenEnd) {
      i += 1
      continue
    }

    let openBraceLine = -1
    let openBraceCol = -1
    let aborted = false
    let scanLine = lineIdx
    let scanCol = colIdx
    while (scanLine < lines.length && openBraceLine === -1 && !aborted) {
      const lineStr = lines[scanLine]
      for (let c = scanCol; c < lineStr.length; c += 1) {
        const ch = lineStr[c]
        if (ch === ';') {
          aborted = true
          break
        }
        if (ch === '=' && lineStr[c + 1] === '>') {
          aborted = true
          break
        }
        if (ch === '{') {
          openBraceLine = scanLine
          openBraceCol = c
          break
        }
      }
      scanLine += 1
      scanCol = 0
    }
    if (aborted || openBraceLine === -1) {
      i = Math.max(i + 1, lineIdx + 1)
      continue
    }

    let braceDepth = 0
    let closeBraceLine = -1
    for (let bLine = openBraceLine; bLine < lines.length && closeBraceLine === -1; bLine += 1) {
      const lineStr = lines[bLine]
      const startC = bLine === openBraceLine ? openBraceCol : 0
      for (let c = startC; c < lineStr.length; c += 1) {
        if (lineStr[c] === '{') braceDepth += 1
        else if (lineStr[c] === '}') {
          braceDepth -= 1
          if (braceDepth === 0) {
            closeBraceLine = bLine
            break
          }
        }
      }
    }
    if (closeBraceLine !== -1) {
      const methodLines = closeBraceLine - i + 1
      if (methodLines > MAX_BACKEND_METHOD_LINES) {
        violations.push(
          `[Backend Method Length] ${relPath}:${i + 1} 方法 ${methodName} 共 ${methodLines} 行（上限 ${MAX_BACKEND_METHOD_LINES} 行），請拆分為私有步驟方法或 Coordinator`,
        )
      }
      i = closeBraceLine + 1
    } else {
      i += 1
    }
  }
}

function checkCSharpStyleAndStructure(relPath, content) {
  const rawLines = content.split('\n')
  const fileName = path.basename(relPath)

  if (fileName === 'Program.cs' && rawLines.length > MAX_BACKEND_PROGRAM_LINES) {
    violations.push(
      `[Backend Program.cs] ${relPath} 共 ${rawLines.length} 行（上限 ${MAX_BACKEND_PROGRAM_LINES} 行），請將註冊與中介軟體拆分至 Api/Extensions/*Extensions.cs`,
    )
  }

  const commentsOnlyStripped = stripCSharpSource(content, false)
  const cleanSource = stripCSharpSource(content, true)

  if (!BACKEND_DTO_OR_MODEL_SUFFIX_REGEX.test(fileName)) {
    const typeMatches = [...commentsOnlyStripped.matchAll(BACKEND_TOP_LEVEL_TYPE_REGEX)]
    if (typeMatches.length > 1) {
      const typeNames = typeMatches.map((m) => m[1])
      violations.push(
        `[Backend Single-Class] ${relPath} 宣告了 ${typeMatches.length} 個頂層型別（${typeNames.join(', ')}），請拆分為一檔一類別`,
      )
    }
  }

  checkCSharpMethodLengths(relPath, cleanSource)

  if (hasCSharpEmptyCatchBlock(cleanSource)) {
    violations.push(`[Backend Error Handling] ${relPath} 含空 catch 區塊`)
  }

  const cleanLines = cleanSource.split('\n')
  const commentOnlyLines = commentsOnlyStripped.split('\n')

  for (let idx = 0; idx < rawLines.length; idx += 1) {
    const rawTrimmed = rawLines[idx].trim()
    if (
      rawTrimmed.startsWith('//') ||
      rawTrimmed.startsWith('*') ||
      rawTrimmed.startsWith('/*') ||
      rawTrimmed.startsWith('#')
    ) {
      continue
    }

    const cleanTrimmed = cleanLines[idx].trim()
    const commentOnlyLine = commentOnlyLines[idx]

    if (BACKEND_BANNED_TERMS_REGEX.test(commentOnlyLine)) {
      const matched = commentOnlyLine.match(BACKEND_BANNED_TERMS_REGEX)
      violations.push(
        `[Backend Banned Term] ${relPath}:${idx + 1} 含禁用詞彙 '${matched?.[0] ?? ''}'`,
      )
    }

    if (BACKEND_BLOCKING_ASYNC_REGEX.test(cleanTrimmed)) {
      violations.push(
        `[Backend Async] ${relPath}:${idx + 1} 禁止阻塞非同步反模式（async void / .Wait() / .GetAwaiter().GetResult()）`,
      )
    }

    if (/^(?:using\s+|await\s+using\s+)?var\s+[A-Za-z_]\w*\s*=|\b(?:foreach|for)\s*\(\s*var\b|\bout\s+var\b/.test(cleanTrimmed)) {
      violations.push(
        `[Backend Explicit Type] ${relPath}:${idx + 1} 禁止使用 var，請一律採用顯式型別`,
      )
    }

    if (/^(?:public|internal|private|protected)\s+(?:sealed\s+|abstract\s+|partial\s+)*class\s+\w+(?:<[^>]+>)?\s*\([^)]+\)/.test(cleanTrimmed)) {
      violations.push(
        `[Backend Constructor] ${relPath}:${idx + 1} 禁止類別 Primary Constructor，請改用傳統建構子與 private readonly 欄位`,
      )
    }

    if (/\bCancellationToken\s+ct\b/.test(cleanTrimmed)) {
      violations.push(
        `[Backend Naming] ${relPath}:${idx + 1} CancellationToken 參數請使用完整命名 cancellationToken`,
      )
    }

    const prevRawTrimmed = idx > 0 ? rawLines[idx - 1].trim() : ''
    const isReturnStmt = cleanTrimmed === 'return;' || /^return\s+/.test(cleanTrimmed)
    if (
      isReturnStmt &&
      prevRawTrimmed.length > 0 &&
      !prevRawTrimmed.endsWith('{') &&
      !prevRawTrimmed.startsWith('case ') &&
      !prevRawTrimmed.startsWith('default:') &&
      !prevRawTrimmed.startsWith('//')
    ) {
      violations.push(`[Backend Spacing] ${relPath}:${idx + 1} return 敘述前必須保留空行`)
    }

    const isTryStmt = cleanTrimmed === 'try' || cleanTrimmed.startsWith('try {') || cleanTrimmed === 'try{'
    if (
      isTryStmt &&
      prevRawTrimmed.length > 0 &&
      !prevRawTrimmed.endsWith('{') &&
      !prevRawTrimmed.startsWith('//')
    ) {
      violations.push(`[Backend Spacing] ${relPath}:${idx + 1} try 區塊前必須保留空行`)
    }

    const ctrlMatch = cleanTrimmed.match(/^(?:\}\s*)?(else\s+if|if|for|foreach|while)\s*\(/)
    if (ctrlMatch) {
      const keyword = ctrlMatch[1]
      const openParenIdx = cleanTrimmed.indexOf('(', ctrlMatch.index ?? 0)
      let depth = 0
      let closeParenIdx = -1
      for (let c = openParenIdx; c < cleanTrimmed.length; c += 1) {
        if (cleanTrimmed[c] === '(') depth += 1
        else if (cleanTrimmed[c] === ')') {
          depth -= 1
          if (depth === 0) {
            closeParenIdx = c
            break
          }
        }
      }
      if (closeParenIdx !== -1) {
        const afterParen = cleanTrimmed.slice(closeParenIdx + 1).trim()
        if (afterParen.length > 0) {
          if (afterParen.startsWith('{')) {
            if (afterParen.includes('}')) {
              violations.push(
                `[Backend Brace Style] ${relPath}:${idx + 1} 禁止單行控制流程區塊（${keyword} (...) { ... }），請改為標準多行大括號`,
              )
            }
          } else if (!(keyword === 'while' && afterParen === ';')) {
            violations.push(
              `[Backend Brace Style] ${relPath}:${idx + 1} 禁止省略大括號的單行控制流程（${keyword} (...) ...），請加上標準多行大括號`,
            )
          }
        }
      }
    }

    const elseMatch = cleanTrimmed.match(/^(?:\}\s*)?else\b(?!\s+if\b)(.*)$/)
    if (elseMatch) {
      const afterElse = elseMatch[1].trim()
      if (afterElse.startsWith('{') && afterElse.includes('}')) {
        violations.push(
          `[Backend Brace Style] ${relPath}:${idx + 1} 禁止單行控制流程區塊（else { ... }），請改為標準多行大括號`,
        )
      }
    }
  }
}

for (const filePath of walkFiles(frontendSrcDir, ['.vue', '.ts'])) {
  const rel = relativePath(filePath)
  const content = fs.readFileSync(filePath, 'utf8')
  checkFrontendHardcodedCjk(rel, content)
  const lines = content.split('\n')

  lines.forEach((line, idx) => {
    const trimmed = line.trim()
    if (trimmed.startsWith('//') || trimmed.startsWith('*') || trimmed.startsWith('/*')) {
      return
    }

    if (SINGLE_LINE_CONTROL_BLOCK_REGEX.test(line)) {
      violations.push(
        `[Coding Style] ${rel}:${idx + 1} 禁止單行控制流程區塊（{ return / continue / break / throw }），請改用標準多行大括號`,
      )
    }

    if (STANDALONE_DATA_DECL_REGEX.test(line)) {
      violations.push(
        `[Naming] ${rel}:${idx + 1} 禁止宣告泛稱變數名稱 'data'，請改用語意明確的名稱（如 payload / responseBody）`,
      )
    }
  })

  for (const match of content.matchAll(FUNCTION_PARAM_LIST_REGEX)) {
    const paramList = match[1] ?? ''
    if (hasStandaloneDataParam(paramList)) {
      const lineNumber = content.slice(0, match.index ?? 0).split('\n').length
      violations.push(
        `[Naming] ${rel}:${lineNumber} 禁止使用泛稱參數名稱 'data'，請改用語意明確的名稱（如 payload）`,
      )
    }
  }

  if (rel.startsWith('frontend/src/') && rel.endsWith('.vue') && FORBIDDEN_VUE_LOCALE_BRANCH_REGEX.test(content)) {
    violations.push(
      `[i18n] ${rel} 禁止在元件內直接寫 locale === 'zh-TW'/'en-US' 判斷，靜態文案請用 t()，後端動態雙語欄位請統一使用 core/i18n 的 tField()！`,
    )
  }

  const isPureStateStoreTarget =
    rel.startsWith('frontend/src/') &&
    !rel.startsWith('frontend/src/mocks/') &&
    !rel.startsWith('frontend/tests/') &&
    /\/use\w+Store\.ts$/.test(rel)

  if (isPureStateStoreTarget) {
    const cleanedStoreSource = stripCommentsAndStrings(content)

    if (FORBIDDEN_STORE_FUNCTION_DECL_REGEX.test(cleanedStoreSource)) {
      violations.push(
        `[Pure-State Store] ${rel} 禁止宣告 function，Pinia Store 僅允許 ref / reactive / computed，修改邏輯請移至 use*Action.ts！`,
      )
    }

    if (FORBIDDEN_STORE_ARROW_VAR_REGEX.test(cleanedStoreSource)) {
      violations.push(
        `[Pure-State Store] ${rel} 禁止宣告箭頭函式變數，Pinia Store 僅允許 ref / reactive / computed，修改邏輯請移至 use*Action.ts！`,
      )
    }

    if (FORBIDDEN_STORE_SIDE_EFFECT_REGEX.test(cleanedStoreSource)) {
      violations.push(
        `[Pure-State Store] ${rel} 禁止包含副作用 API（storage / DOM / timer / watch / fetch），請移至 use*Action.ts！`,
      )
    }
  }

  const isDeclarativeViewTarget =
    rel === 'frontend/src/App.vue' ||
    (rel.startsWith('frontend/src/layouts/') && rel.endsWith('.vue')) ||
    (rel.startsWith('frontend/src/modules/') && rel.endsWith('.vue'))

  if (isDeclarativeViewTarget) {
    const scriptMatches = [...content.matchAll(/<script\b[^>]*>([\s\S]*?)<\/script>/gi)]
    const scriptBody = scriptMatches.map((match) => match[1] ?? '').join('\n')
    const cleanedScript = stripCommentsAndStrings(scriptBody)
    const templateMatch = content.match(/<template\b[^>]*>([\s\S]*?)<\/template>/i)
    const cleanedTemplate = stripHtmlComments(templateMatch?.[1] ?? '')

    if (
      FORBIDDEN_VIEW_STORE_MUTATION_REGEX.test(cleanedScript) ||
      FORBIDDEN_VIEW_STORE_MUTATION_REGEX.test(cleanedTemplate)
    ) {
      violations.push(
        `[View Architecture] ${rel} 禁止在 View 層直接呼叫 Store 修改方法，請一律透過 use*Action 協調！`,
      )
    }

    if (FORBIDDEN_VIEW_STORE_ASSIGNMENT_REGEX.test(cleanedScript)) {
      violations.push(
        `[View Architecture] ${rel} 禁止在 View 層直接賦值修改 Store 屬性，請一律透過 use*Action 協調！`,
      )
    }

    for (const fnMatch of [
      ...cleanedScript.matchAll(FORBIDDEN_VIEW_FUNCTION_DECL_REGEX),
      ...cleanedScript.matchAll(FORBIDDEN_VIEW_ARROW_FN_REGEX),
    ]) {
      const fnName = fnMatch[1] ?? 'anonymous'
      violations.push(
        `[View Architecture] ${rel} 禁止在 View 層宣告函式 (${fnName})，請一律收斂至 use*Action.ts 或共用 Composable！`,
      )
    }

    if (FORBIDDEN_VIEW_CONTROL_FLOW_REGEX.test(cleanedScript)) {
      violations.push(
        `[View Architecture] ${rel} 禁止在 View 層撰寫條件分支或迴圈，請收斂至 use*Action.ts！`,
      )
    }

    if (FORBIDDEN_VIEW_ASYNC_REGEX.test(cleanedScript)) {
      violations.push(
        `[View Architecture] ${rel} 禁止在 View 層撰寫 async/await 或非同步編排，請收斂至 use*Action.ts！`,
      )
    }

    if (FORBIDDEN_VIEW_GLOBAL_DOM_TIMER_REGEX.test(cleanedScript)) {
      violations.push(
        `[View Architecture] ${rel} 禁止在 View 層直接存取全域 DOM 或計時器，請收斂至 use*Action.ts 或 Composable！`,
      )
    }
  }

  if (rel.startsWith('frontend/src/modules/') && rel.endsWith('View.vue')) {
    const scriptMatch = content.match(/<script\b[^>]*>([\s\S]*?)<\/script>/)
    const scriptBody = scriptMatch?.[1] ?? ''
    for (const stateMatch of scriptBody.matchAll(VIEW_REACTIVE_STATE_REGEX)) {
      const varName = stateMatch[1] ?? ''
      const hookName = stateMatch[2] ?? ''
      const genericType = stateMatch[3] ?? ''
      const isAllowedDomRef =
        hookName === 'ref' &&
        (ALLOWED_DOM_REF_NAME_REGEX.test(varName) || ALLOWED_DOM_REF_TYPE_REGEX.test(genericType))

      if (!isAllowedDomRef) {
        violations.push(
          `[View State] ${rel} 的 '${varName}' (${hookName}) 為非 DOM 狀態，請移至 use*Store.ts 或 composable`,
        )
      }
    }
  }
}

// 2b. 共用元件層分類（Enterprise 控制項類型目錄、禁 index.ts barrel）與相依邊界檢查
const componentsDir = path.join(frontendSrcDir, 'components')
const VALID_COMPONENT_CATEGORIES = new Set([
  'badge',
  'banner',
  'button',
  'card',
  'dialog',
  'icon',
  'input',
  'select',
  'state',
  'tab',
  'table',
  'toast',
  'visual',
])
const FORBIDDEN_COMPONENT_CATCH_ALL_DIRS = new Set(['ui', 'common'])
const FORBIDDEN_COMPONENT_IMPORT_REGEX =
  /\bfrom\s+['"](vue-router|@\/core\/router(?:\/[^'"]*)?|@\/core\/data(?:\/[^'"]*)?|@\/engine(?:\/[^'"]*)?|@\/core\/toast(?:\/[^'"]*)?|@\/core\/state(?:\/[^'"]*)?|@\/core\/stores(?:\/[^'"]*)?|@\/core\/http(?:\/[^'"]*)?|@\/modules(?:\/[^'"]*)?|@\/mocks(?:\/[^'"]*)?)['"]/g
const FORBIDDEN_COMPONENT_ROUTER_LINK_REGEX = /<(?:RouterLink|router-link)\b/

if (fs.existsSync(componentsDir)) {
  for (const entry of fs.readdirSync(componentsDir, { withFileTypes: true })) {
    if (entry.name.startsWith('.')) {
      continue
    }
    if (!entry.isDirectory()) {
      violations.push(
        `[Component Category] frontend/src/components/${entry.name} 禁止平攤於 components 根目錄，請歸類至控制項類型子資料夾`,
      )
      continue
    }
    if (FORBIDDEN_COMPONENT_CATCH_ALL_DIRS.has(entry.name)) {
      violations.push(
        `[Component Category] frontend/src/components/${entry.name} 禁止使用大雜燴目錄（ui / common），請依控制項類型切分（如 badge/、button/、dialog/、input/、select/、tab/、table/、toast/）`,
      )
      continue
    }
    if (!VALID_COMPONENT_CATEGORIES.has(entry.name)) {
      violations.push(
        `[Component Category] frontend/src/components/${entry.name} 非核准控制項類型分類（允許：${[...VALID_COMPONENT_CATEGORIES].join(', ')}），單一領域業務子元件請歸回所屬 src/modules/<domain>/`,
      )
    }
    if (fs.existsSync(path.join(componentsDir, entry.name, 'index.ts'))) {
      violations.push(
        `[Component Category] frontend/src/components/${entry.name}/index.ts 禁止建立多餘的 barrel 匯出檔，請直接匯入具體 .vue / .types.ts 檔案`,
      )
    }
  }

  for (const compFile of walkFiles(componentsDir, ['.ts', '.vue'])) {
    const compContent = fs.readFileSync(compFile, 'utf8')
    const compRel = relativePath(compFile)
    if (path.basename(compFile) === 'index.ts' && !violations.some((v) => v.includes(compRel))) {
      violations.push(
        `[Component Category] ${compRel} 禁止建立多餘的 barrel 匯出檔，請直接匯入具體 .vue / .types.ts 檔案`,
      )
    }
    const compStripped = stripCommentsPreserveLines(compContent)

    for (const match of compStripped.matchAll(FORBIDDEN_COMPONENT_IMPORT_REGEX)) {
      violations.push(
        `[Component Boundary] ${compRel} 禁止在共用元件層引入 '${match[1]}'，請透過 props / emits 由呼叫端注入或協調`,
      )
    }
    if (compRel.endsWith('.vue') && FORBIDDEN_COMPONENT_ROUTER_LINK_REGEX.test(compStripped)) {
      violations.push(
        `[Component Boundary] ${compRel} 禁止在共用元件內直接使用 <RouterLink>，請改由 emit 事件交由呼叫端處理導航`,
      )
    }
  }
}

// 2c. 核心基礎設施邊界（src/core/ 僅存放純基礎設施，禁止業務 Store/State/Action 與內嵌測試）
const coreDir = path.join(frontendSrcDir, 'core')
const FORBIDDEN_CORE_DIRS = new Set(['state', 'stores'])
const FORBIDDEN_CORE_MODULE_FILE_REGEX = /^use\w+(?:Store|State|Action)\.ts$/

if (fs.existsSync(coreDir)) {
  for (const entry of fs.readdirSync(coreDir, { withFileTypes: true })) {
    if (entry.isDirectory() && FORBIDDEN_CORE_DIRS.has(entry.name)) {
      violations.push(
        `[Core Boundary] frontend/src/core/${entry.name}/ 禁止於 core 層放置業務狀態目錄，請收斂至對應 src/modules/<capability>/`,
      )
    }
  }

  const scanCoreDir = (dir) => {
    for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
      if (entry.name.startsWith('.')) {
        continue
      }
      const fullPath = path.join(dir, entry.name)
      const relPath = relativePath(fullPath)
      if (entry.isDirectory()) {
        if (entry.name === '__tests__') {
          violations.push(
            `[Core Boundary] ${relPath}/ 禁止於 src/core/ 內混放測試目錄，請集中放置於 frontend/tests/`,
          )
          continue
        }
        scanCoreDir(fullPath)
      } else if (FORBIDDEN_CORE_MODULE_FILE_REGEX.test(entry.name)) {
        violations.push(
          `[Core Boundary] ${relPath} 禁止於 src/core/ 內宣告業務 Store/State/Action，請收斂至對應 src/modules/<capability>/`,
        )
      }
    }
  }

  scanCoreDir(coreDir)
}

if (fs.existsSync(backendSrcDir) && !fs.existsSync(path.join(rootDir, 'backend/.editorconfig'))) {
  violations.push('[後端設定] 缺少 backend/.editorconfig')
}

for (const csFile of walkFiles(backendSrcDir, ['.cs'])) {
  const rel = relativePath(csFile)
  if (rel.includes('/Migrations/')) {
    continue
  }

  const csBaseName = path.basename(csFile)
  if (FORBIDDEN_BACKEND_MONOLITH_FILES.has(csBaseName)) {
    violations.push(
      `[Backend Capability Boundary] ${rel} 禁止以權限角色或複合入口頁命名單一跨領域類別（${csBaseName}），請依具體資源能力拆分`,
    )
  }

  const content = fs.readFileSync(csFile, 'utf8')
  const lineCount = content.split('\n').length
  if (lineCount > MAX_BACKEND_LINES) {
    violations.push(`[Line Budget] ${rel} 共 ${lineCount} 行（上限 ${MAX_BACKEND_LINES} 行），請拆分服務或協調器`)
  }
  checkCSharpStyleAndStructure(rel, content)
}

// 5. 公開版控安全防線：檢查本機絕對路徑、私鑰與真實憑證格式外洩，以及禁追蹤敏感檔
const FORBIDDEN_SECRET_PATTERNS = [
  { label: '私鑰內容', regex: /-----BEGIN (?:RSA |EC |OPENSSH |DSA |PGP )?PRIVATE KEY-----/ },
  { label: 'AWS Access Key', regex: /\bAKIA[0-9A-Z]{16}\b/ },
  { label: 'GitHub Token', regex: /\b(?:ghp_[0-9A-Za-z]{36}|github_pat_[0-9A-Za-z_]{20,})\b/ },
  { label: 'Google API Key', regex: /\bAIza[0-9A-Za-z_-]{35}\b/ },
  { label: 'Stripe Live Key', regex: /\bsk_live_[0-9A-Za-z]{16,}\b/ },
  { label: '本機個人路徑', regex: /(?:\/Users\/[A-Za-z0-9._-]+\/|C:\\Users\\[A-Za-z0-9._-]+\\)/ },
]

const securityScanFiles = [
  ...walkFiles(path.join(rootDir, 'docs'), ['.md']),
  ...walkFiles(frontendSrcDir, ['.vue', '.ts', '.css']),
  ...walkFiles(backendSrcDir, ['.cs', '.json']),
  path.join(rootDir, 'README.md'),
  path.join(rootDir, 'docker-compose.yml'),
  path.join(rootDir, '.env.example'),
]

for (const filePath of securityScanFiles) {
  if (!fs.existsSync(filePath)) {
    continue
  }
  const content = fs.readFileSync(filePath, 'utf8')
  const rel = relativePath(filePath)
  for (const rule of FORBIDDEN_SECRET_PATTERNS) {
    if (rule.regex.test(content)) {
      violations.push(`[Public Repo Security] ${rel} 偵測到疑似外洩項目：${rule.label}`)
    }
  }
}

try {
  const tracked = execSync('git ls-files', { cwd: rootDir, encoding: 'utf8' }).split('\n')
  const FORBIDDEN_TRACKED = /(?:^|\/)(?:\.env|\.env\.local|appsettings\.(?:Development|Production|Local)\.json|secrets\.json|\.DS_Store)$|\.(?:pem|key|pfx|p12)$/i
  for (const file of tracked) {
    if (file && FORBIDDEN_TRACKED.test(file)) {
      violations.push(`[Git Hygiene] 敏感或本機檔案不得納入版控：${file}`)
    }
  }
} catch {
  // 非 git 環境略過追蹤檢查
}

// [Hardening Guardrails] Frontend production security & TS config checks
{
  const __feRoot = path.resolve(path.dirname(new URL(import.meta.url).pathname), "..", "frontend")
  const __indexHtmlPath = path.join(__feRoot, "index.html")
  if (fs.existsSync(__indexHtmlPath)) {
    const __indexHtml = fs.readFileSync(__indexHtmlPath, "utf8")
    if (!/<meta\s+name=["']referrer["']/i.test(__indexHtml)) {
      violations.push("[Frontend Security] index.html 缺少 <meta name=\"referrer\"> 安全宣告")
    }
  }
  const __nginxPath = path.join(__feRoot, "nginx.conf")
  if (fs.existsSync(__nginxPath)) {
    const __nginx = fs.readFileSync(__nginxPath, "utf8")
    if (!/server_tokens\s+off\s*;/.test(__nginx)) {
      violations.push("[Nginx Security] nginx.conf 缺少 server_tokens off;")
    }
    if (!/Content-Security-Policy/.test(__nginx)) {
      violations.push("[Nginx Security] nginx.conf 缺少 Content-Security-Policy 標頭")
    }
  }
  const __tsAppPath = fs.existsSync(path.join(__feRoot, "tsconfig.app.json"))
    ? path.join(__feRoot, "tsconfig.app.json")
    : path.join(__feRoot, "tsconfig.json")
  if (fs.existsSync(__tsAppPath)) {
    const __tsText = fs.readFileSync(__tsAppPath, "utf8")
    if (/"baseUrl"\s*:/.test(__tsText)) {
      violations.push("[TypeScript] tsconfig 不可保留 TS 6 棄用的 baseUrl 欄位")
    }
    if (!/"noUncheckedIndexedAccess"\s*:\s*true/.test(__tsText)) {
      violations.push("[TypeScript] tsconfig 必須開啟 noUncheckedIndexedAccess: true")
    }
  }
  const __walkTsVue = (dir) => {
    const out = []
    if (!fs.existsSync(dir)) return out
    for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
      if (entry.name === "node_modules" || entry.name === "dist" || entry.name === "__tests__" || entry.name === "mocks") continue
      const full = path.join(dir, entry.name)
      if (entry.isDirectory()) out.push(...__walkTsVue(full))
      else if (entry.name.endsWith(".ts") || entry.name.endsWith(".vue")) out.push(full)
    }
    return out
  }
  for (const __f of __walkTsVue(path.join(__feRoot, "src"))) {
    const __src = fs.readFileSync(__f, "utf8")
    const __rel = path.relative(__feRoot, __f).replace(/\\/g, "/")
    if (/\.(?:innerHTML|outerHTML)\s*=|\bdocument\.write\s*\(/.test(__src)) {
      violations.push(`[DOM Security] ${__rel} 禁止使用危險 DOM Sink (innerHTML/outerHTML/document.write)`)
    }
        if (/(?:Action|Actions|Helpers)\.ts$/.test(path.basename(__f))) {
      const __noComments = __src
        .replace(/\/\*[\s\S]*?\*\//g, "")
        .replace(/\/\/.*$/gm, "")
      const __lcMatch = __noComments.match(/\b(onMounted|onUnmounted|onBeforeMount|onBeforeUnmount|onUpdated|onBeforeUpdate|onActivated|onDeactivated|onErrorCaptured|onRenderTracked|onRenderTriggered|onServerPrefetch)\b/)
      if (__lcMatch) {
        violations.push(`[Action Lifecycle] ${__rel} 嚴禁在 Action/Helper 層使用 Vue 生命週期 (${__lcMatch[1]})，請改由 View 層註冊並呼叫 Action 方法`)
      }
    }
        if (__rel.endsWith(".vue") && (/^src\/(?:modules|layouts)\//.test(__rel) || __rel === "src/App.vue")) {
      const __scriptMatch = __src.match(/<script[^>]*>([\s\S]*?)<\/script>/)
      if (__scriptMatch) {
        const __scriptClean = __scriptMatch[1]
          .replace(/\/\*[\s\S]*?\*\//g, "")
          .replace(/\/\/.*$/gm, "")
        if (/\b(?:watch|watchEffect)\s*\(/.test(__scriptClean)) {
          violations.push(`[View Declarative] ${__rel} 嚴禁在 View 層撰寫 watch/watchEffect，請移至 use*Action.ts`)
        }
        if (/\bbuild\w*Columns\s*\(/.test(__scriptClean)) {
          violations.push(`[View Declarative] ${__rel} 嚴禁在 View 層組裝表格欄位 (build*Columns)，請改由 use*Action.ts 提供`)
        }
        const __compMatches = __scriptClean.matchAll(/\bcomputed\s*(?:<[^>]+>)?\s*\(/g)
        for (const __cm of __compMatches) {
          let __depth = 1
          let __idx = __cm.index + __cm[0].length
          while (__idx < __scriptClean.length && __depth > 0) {
            if (__scriptClean[__idx] === "(") __depth += 1
            else if (__scriptClean[__idx] === ")") __depth -= 1
            __idx += 1
          }
          const __body = __scriptClean.slice(__cm.index, __idx)
          if (/\b[a-zA-Z0-9_$]+(?:Store|Action)\.|\b(?:router|route)\./.test(__body)) {
            violations.push(`[View Declarative] ${__rel} 嚴禁在 View 層的 computed 中引用 Store/Action/Router，純衍生請放 Store、組合計算請放 Action`)
            break
          }
        }
      }
    }
    if (/localStorage\.(?:setItem|getItem)\s*\([^)]*(?:access_?token|refresh_?token|auth_?token)/i.test(__src)) {
      violations.push(`[Auth Security] ${__rel} 嚴禁於 localStorage 讀寫 Auth Token，請採記憶體 AccessToken + HttpOnly Cookie`)
    }
  }
}



for (const docPath of [path.join(rootDir, 'README.md'), ...(fs.existsSync(path.join(rootDir, 'docs')) ? walkFiles(path.join(rootDir, 'docs'), ['.md']) : [])]) {
  if (!fs.existsSync(docPath)) continue
  const docRel = path.relative(rootDir, docPath).replace(/\\/g, '/')
  fs.readFileSync(docPath, 'utf8').split('\n').forEach((line, idx) => {
    const m = line.match(buildForbiddenRegex('docsCopy', /(沙龍|契約|會話|容器部署|企業實戰案例)/))
    if (m) violations.push(`[Forbidden Copy] ${docRel}:${idx + 1} 含禁用詞 '${m[1]}'`)
  })
}

if (fs.existsSync(path.join(rootDir, 'frontend/src/__tests__'))) {
  violations.push('[Frontend Layout] 測試檔請統一置於 frontend/tests/，禁止保留 frontend/src/__tests__/')
}

if (violations.length > 0) {
  console.error('\n❌ Crypto Exchange 紅線靜態掃描失敗：')
  for (const item of violations) {
    console.error(`   - ${item}`)
  }
  console.error('')
  process.exit(1)
}

console.log('✅ crypto-exchange 全站紅線與公開版控安全掃描通過（色票、產品視覺隔離、能力導向模組、後端一檔一類別、450 行上限）。')
