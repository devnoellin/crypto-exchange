import { createI18n } from 'vue-i18n'
import { DEFAULT_LOCALE, LOCALE_STORAGE_KEY } from '@/core/config/appConfig'
import zhTW from './locales/zh-TW'
import enUS from './locales/en-US'

export type SupportedLocale = 'zh-TW' | 'en-US'

function loadInitialLocale(): SupportedLocale {
  if (typeof localStorage === 'undefined') {
    return DEFAULT_LOCALE
  }

  const saved = localStorage.getItem(LOCALE_STORAGE_KEY)

  if (saved === 'zh-TW' || saved === 'en-US') {
    return saved
  }

  return DEFAULT_LOCALE
}

export const i18n = createI18n({
  legacy: false,
  locale: loadInitialLocale(),
  fallbackLocale: 'zh-TW',
  messages: {
    'zh-TW': zhTW,
    'en-US': enUS,
  },
})

export function setAppLocale(locale: SupportedLocale): void {
  i18n.global.locale.value = locale
  if (typeof localStorage !== 'undefined') {
    localStorage.setItem(LOCALE_STORAGE_KEY, locale)
  }
}
