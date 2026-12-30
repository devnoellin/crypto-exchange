import js from '@eslint/js'
import globals from 'globals'
import tseslint from 'typescript-eslint'
import pluginVue from 'eslint-plugin-vue'
import prettierConfig from 'eslint-config-prettier'

export default [
  {
    ignores: ['dist/**', 'node_modules/**', 'playwright-report/**', 'test-results/**'],
  },
  js.configs.recommended,
  ...tseslint.configs.recommended,
  ...pluginVue.configs['flat/recommended'],
  {
    files: ['**/*.{ts,vue}'],
    languageOptions: {
      ecmaVersion: 'latest',
      sourceType: 'module',
      globals: {
        ...globals.browser,
        __APP_ENABLE_MOCK__: 'readonly',
        __APP_PREVIEW_MODE__: 'readonly',
      },
      parserOptions: {
        parser: tseslint.parser,
      },
    },
    rules: {
      // Coding Style 硬規則：避免巢狀三元、深層巢狀、單行控制區塊與過長函式
      'no-nested-ternary': 'error',
      curly: ['error', 'all'],
      eqeqeq: ['error', 'always'],
      'brace-style': ['error', '1tbs', { allowSingleLine: false }],
      'id-denylist': ['error', 'res', 'val', 'tmp', 'list', 'obj', 'cb'],
      'no-unused-expressions': ['error', { allowShortCircuit: false, allowTernary: false }],
      'max-depth': ['error', 3],
      'no-empty': ['error', { allowEmptyCatch: false }],
      'prefer-const': 'error',
      'max-lines-per-function': ['error', { max: 80, skipBlankLines: true, skipComments: true }],
      complexity: ['error', 15],
      'vue/multi-word-component-names': 'off',
      'vue/block-order': ['error', { order: ['script', 'template', 'style'] }],
      'vue/define-macros-order': [
        'error',
        { order: ['defineOptions', 'defineProps', 'defineEmits', 'defineSlots'] },
      ],
      'vue/require-explicit-emits': 'error',
      'vue/no-v-html': 'error',
      'no-console': 'error',
      '@typescript-eslint/no-explicit-any': 'error',
      '@typescript-eslint/consistent-type-imports': ['error', { prefer: 'type-imports' }],
    },
  },
  // 單元測試與 E2E 測試允許使用 console 進行除錯輸出
  {
    files: ['tests/**/*.ts', 'e2e/**/*.ts'],
    rules: {
      'no-console': 'off',
    },
  },
  // 全站邏輯層（含 mocks 引擎、core、layouts、components、api、modules）禁止散落 Magic Numbers
  {
    files: ['src/**/*.{ts,vue}'],
    ignores: [
      '**/*Canvas*.{ts,vue}',
      '**/*Geometry.ts',
      '**/*Painters.ts',
      '**/*Painter.ts',
      '**/*Renderer.ts',
      '**/*Data.ts',
      '**/*Seed*.ts',
      '**/*.spec.ts',
      '**/*.test.ts',
    ],
    rules: {
      'no-magic-numbers': [
        'error',
        {
          ignore: [-1, 0, 1, 2, 100],
          ignoreArrayIndexes: true,
          ignoreDefaultValues: false,
          enforceConst: true,
        },
      ],
    },
  },
  // 架構邊界硬檢查 1：模組 View (*.vue) 禁止直接呼叫外層 src/api 或 core/http
  {
    files: ['src/modules/**/*.vue'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['@/api', '@/api/**', '**/api/**', '@/core/http/**', '@/mocks/**'],
              message: 'View 層僅可讀取 Store 與呼叫 Action，禁止直接引入 api / http / mocks！',
            },
          ],
        },
      ],
    },
  },
  // 架構邊界硬檢查 2：Pinia Store (use*Store.ts) 僅負責自身模組狀態，禁止跨模組引入其他 Store 或呼叫 API
  {
    files: ['src/modules/**/use*Store.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: [
                '@/api',
                '@/api/**',
                '**/api/**',
                '@/core/http/**',
                '@/mocks/**',
                'axios',
                '@/modules/**',
                '../**/*Store*',
                './*Store*',
              ],
              message:
                'Pinia Store 僅負責管理自身模組狀態，禁止跨模組引入其他 Store、API、axios 或 mocks！跨模組衍生計算請由 use*Action 層組合提供。',
            },
          ],
        },
      ],
    },
  },
  // 架構邊界硬檢查 3：所有業務模組與 UI 元件禁止靜態引入 src/mocks
  {
    files: ['src/modules/**/*.{ts,vue}', 'src/components/**/*.{ts,vue}', 'src/api/**/*.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['@/mocks/**', '../**/mocks/**'],
              message: '禁止靜態引用 src/mocks，Mock 僅允許由 core 層於 DEV 模式動態掛載！',
            },
          ],
        },
      ],
    },
  },
  // 架構邊界硬檢查 4：共用元件層嚴守 Enterprise 元件邊界（禁業務模組、路由、資料/引擎/Toast/狀態/HTTP/mocks）
  {
    files: ['src/components/**/*.{ts,vue}'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['@/modules', '@/modules/**', '../**/modules/**'],
              message:
                '共用元件層禁止反向引入業務模組（含 Store/Action），有狀態或單一領域業務子元件請歸回所屬 src/modules/<capability>/ 或 src/modules/<domain>/<capability>/！',
            },
            {
              group: ['vue-router', '@/core/router', '@/core/router/**', '../**/core/router/**'],
              message: 'src/components/** 禁止耦合路由（vue-router / @/core/router），請透過 emit 事件交由呼叫端處理導航！',
            },
            {
              group: [
                '@/core/data',
                '@/core/data/**',
                '../**/core/data/**',
                '@/engine',
                '@/engine/**',
                '../**/engine/**',
                '@/core/toast',
                '@/core/toast/**',
                '../**/core/toast/**',
                '@/core/state',
                '@/core/state/**',
                '../**/core/state/**',
                '@/core/stores',
                '@/core/stores/**',
                '../**/core/stores/**',
                '@/core/http',
                '@/core/http/**',
                '../**/core/http/**',
              ],
              message: 'src/components/** 禁止直接依賴 core/data、engine、core/toast、core/state、core/stores 或 core/http，請透過 props/emits 注入！',
            },
            {
              group: ['@/mocks', '@/mocks/**', '../**/mocks/**'],
              message: '禁止靜態引用 src/mocks，Mock 僅允許由 core 層於 DEV 模式動態掛載！',
            },
          ],
        },
      ],
    },
  },
  prettierConfig,
  // 強制覆寫 prettierConfig，確保所有控制流程皆具備大括號且禁止單行區塊
  {
    files: ['**/*.{ts,vue}'],
    rules: {
      curly: ['error', 'all'],
      'brace-style': ['error', '1tbs', { allowSingleLine: false }],
      'padding-line-between-statements': [
        'error',
        { blankLine: 'always', prev: ['const', 'let', 'var'], next: '*' },
        { blankLine: 'any', prev: ['const', 'let', 'var'], next: ['const', 'let', 'var'] },
        { blankLine: 'always', prev: '*', next: 'try' },
        { blankLine: 'always', prev: 'try', next: '*' },
        { blankLine: 'always', prev: '*', next: 'return' },
      ],
    },
  },
]
