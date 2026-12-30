<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { ShieldCheck, Wallet, CandlestickChart, LogOut } from 'lucide-vue-next'
import UiBadge from '@/components/badge/UiBadge.vue'
import UiButton from '@/components/button/UiButton.vue'
import { formatDateTime } from '@/core/utils/format'
import { useAccountStore } from './useAccountStore'
import { useAccountAction } from './useAccountAction'

const { t } = useI18n()
const router = useRouter()
const accountStore = useAccountStore()
const accountAction = useAccountAction()
</script>

<template>
  <div class="mx-auto max-w-4xl space-y-5 p-6">
    <div class="flex flex-wrap items-center justify-between gap-3">
      <div>
        <h1 class="text-xl font-bold text-content-primary">{{ t('account.profileTitle') }}</h1>
        <p class="mt-1 text-xs text-content-secondary">{{ t('account.securityHint') }}</p>
      </div>
      <UiBadge v-if="accountStore.isAuthenticated" tone="cyan" has-pulse-dot>
        {{ t('account.sessionActive') }}
      </UiBadge>
    </div>

    <div v-if="accountStore.profile" class="tech-panel p-6">
      <div class="flex flex-wrap items-center justify-between gap-4 border-b border-line pb-5">
        <div class="flex items-center gap-4">
          <div
            class="flex h-12 w-12 items-center justify-center rounded-lg border border-brand/50 bg-gradient-to-br from-brand/30 to-brand-cyan/20 text-lg font-bold text-brand-cyan shadow-glow-blue"
          >
            {{ accountStore.profile.nickname.slice(0, 2).toUpperCase() }}
          </div>
          <div>
            <h2 class="text-base font-semibold text-content-primary">
              {{ accountStore.profile.nickname }}
            </h2>
            <p class="numeric text-xs text-content-secondary">{{ accountStore.profile.email }}</p>
          </div>
        </div>

        <UiButton variant="danger" size="sm" @click="accountAction.logoutAndRedirect()">
          <LogOut class="h-3.5 w-3.5" />
          {{ t('nav.logout') }}
        </UiButton>
      </div>

      <div class="mt-5 grid gap-4 sm:grid-cols-2">
        <div class="rounded-md border border-line bg-surface-elevated p-4">
          <div class="text-xs text-content-muted">UID</div>
          <div class="numeric mt-1 truncate text-xs text-content-primary">
            {{ accountStore.profile.id }}
          </div>
        </div>
        <div class="rounded-md border border-line bg-surface-elevated p-4">
          <div class="text-xs text-content-muted">{{ t('account.memberSince') }}</div>
          <div class="numeric mt-1 text-xs text-content-primary">
            {{ formatDateTime(accountStore.profile.createdAt) }}
          </div>
        </div>
      </div>

      <div class="mt-6 flex flex-wrap items-center gap-3">
        <UiButton variant="primary" @click="router.push('/trade/BTC_USDT')">
          <CandlestickChart class="h-4 w-4" />
          {{ t('account.quickTrade') }}
        </UiButton>
        <UiButton variant="secondary" @click="router.push('/wallet')">
          <Wallet class="h-4 w-4" />
          {{ t('account.quickWallet') }}
        </UiButton>
      </div>
    </div>

    <div v-else class="tech-panel flex flex-col items-center gap-4 p-10 text-center">
      <ShieldCheck class="h-10 w-10 text-brand-cyan" />
      <p class="text-sm text-content-secondary">{{ t('trade.loginToTrade') }}</p>
      <div class="flex gap-3">
        <UiButton variant="primary" @click="router.push('/login')">{{ t('nav.login') }}</UiButton>
        <UiButton variant="secondary" @click="router.push('/register')">
          {{ t('nav.register') }}
        </UiButton>
      </div>
    </div>
  </div>
</template>
