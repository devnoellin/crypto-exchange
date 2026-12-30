import type { Config } from 'tailwindcss'

export default {
  content: ['./index.html', './src/**/*.{vue,ts,tsx}'],
  theme: {
    extend: {
      colors: {
        // 深邃午夜黑藍與低飽和金融科技色系
        surface: {
          base: '#04070E',
          card: '#0A162E',
          elevated: '#102145',
          hover: '#162C59',
        },
        line: {
          DEFAULT: '#1D3A72',
          bright: '#2E5BB3',
        },
        brand: {
          DEFAULT: '#255EB8',
          hover: '#1F509E',
          deep: '#193F7D',
          blue: '#3B74CC',
          light: '#7BA4E0',
          // 保留語意別名指向低飽和霧藍
          cyan: '#7BA4E0',
          soft: 'rgba(59, 116, 204, 0.16)',
        },
        trade: {
          buy: '#47A378',
          'buy-solid': '#2F8A61',
          'buy-deep': '#246E4D',
          'buy-hover': '#246E4D',
          'buy-light': '#7CC4A2',
          'buy-soft': 'rgba(47, 138, 97, 0.15)',
          sell: '#CF6260',
          'sell-solid': '#BF4B49',
          'sell-deep': '#A33B39',
          'sell-hover': '#A33B39',
          'sell-light': '#E08B89',
          'sell-soft': 'rgba(191, 75, 73, 0.16)',
        },
        status: {
          warning: '#CFA242',
          'warning-deep': '#B0862E',
          'warning-light': '#DEC078',
          'warning-soft': 'rgba(207, 162, 66, 0.15)',
        },
        content: {
          primary: '#F1F5F9',
          secondary: '#9FB3D1',
          muted: '#6B82A8',
        },
      },
      fontFamily: {
        sans: ['Inter', '"Noto Sans TC"', 'system-ui', 'sans-serif'],
        mono: ['"JetBrains Mono"', 'ui-monospace', 'SFMono-Regular', 'monospace'],
      },
      boxShadow: {
        'glow-blue': '0 2px 10px rgba(37, 94, 184, 0.22)',
        'glow-cyan': '0 2px 8px rgba(123, 164, 224, 0.16)',
        'glow-green': '0 2px 10px rgba(47, 138, 97, 0.20)',
        'glow-red': '0 2px 10px rgba(191, 75, 73, 0.20)',
        panel: '0 10px 28px rgba(2, 6, 18, 0.55)',
      },
    },
  },
  plugins: [],
} satisfies Config
