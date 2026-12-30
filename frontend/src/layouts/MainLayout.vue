<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { ArrowDownToLine, Cpu, User } from 'lucide-vue-next'
import UiBadge from '@/components/badge/UiBadge.vue'
import UiButton from '@/components/button/UiButton.vue'
import UiModal from '@/components/dialog/UiModal.vue'
import UiDropdown from '@/components/select/UiDropdown.vue'
import { useAccountStore } from '@/modules/account/useAccountStore'
import AlertBellDropdownView from '@/modules/alert/AlertBellDropdownView.vue'
import { useDepositAction } from '@/modules/wallet/deposit/useDepositAction'
import DepositModalView from '@/modules/wallet/deposit/DepositModalView.vue'
import { useMainLayout } from './useMainLayout'

const { t, locale } = useI18n()
const accountStore = useAccountStore()
const depositAction = useDepositAction()
const mainLayout = useMainLayout()
</script>

<template>
  <div class="flex min-h-screen flex-col bg-surface-base text-content-primary">
    <header
      class="sticky top-0 z-30 flex h-14 items-center justify-between gap-2 border-b border-line bg-surface-card/95 px-3 backdrop-blur sm:gap-3 sm:px-4"
    >
      <div class="flex min-w-0 items-center gap-4 lg:gap-6">
        <button
          type="button"
          class="flex shrink-0 items-center gap-2 whitespace-nowrap text-left"
          @click="mainLayout.navigateToDefaultTrade()"
        >
          <span
            class="flex h-8 w-8 items-center justify-center rounded-md border border-brand-light/40 bg-gradient-to-br from-brand to-brand-blue text-white shadow-glow-blue"
          >
            <Cpu class="h-4 w-4" />
          </span>
          <span class="text-sm font-bold tracking-wider text-content-primary">
            {{ t('common.appName') }}
          </span>
        </button>

        <span
          v-if="mainLayout.isPreviewMode"
          class="hidden shrink-0 items-center rounded-full border border-line bg-surface-elevated/80 px-2 py-0.5 text-[10px] font-medium tracking-wide text-content-secondary sm:inline-flex"
        >
          {{ t('common.previewBadge') }}
        </span>

        <nav class="hidden items-center gap-1 lg:flex">
          <button
            type="button"
            class="whitespace-nowrap rounded-md px-3 py-1.5 text-xs font-medium transition-colors"
            :class="
              mainLayout.isNavActive('/markets')
                ? 'bg-brand/15 text-brand-cyan'
                : 'text-content-secondary hover:bg-surface-elevated hover:text-content-primary'
            "
            @click="mainLayout.navigateTo('/markets')"
          >
            {{ t('nav.markets') }}
          </button>
          <button
            type="button"
            class="whitespace-nowrap rounded-md px-3 py-1.5 text-xs font-medium transition-colors"
            :class="
              mainLayout.isNavActive('/trade')
                ? 'bg-brand/15 text-brand-cyan'
                : 'text-content-secondary hover:bg-surface-elevated hover:text-content-primary'
            "
            @click="mainLayout.navigateToDefaultTrade()"
          >
            {{ t('nav.trade') }}
          </button>
          <button
            type="button"
            class="whitespace-nowrap rounded-md px-3 py-1.5 text-xs font-medium transition-colors"
            :class="
              mainLayout.isNavActive('/grid-bot')
                ? 'bg-brand/15 text-brand-cyan'
                : 'text-content-secondary hover:bg-surface-elevated hover:text-content-primary'
            "
            @click="mainLayout.navigateTo('/grid-bot')"
          >
            {{ t('nav.gridBot') }}
          </button>
          <button
            type="button"
            class="whitespace-nowrap rounded-md px-3 py-1.5 text-xs font-medium transition-colors"
            :class="
              mainLayout.isNavActive('/analytics')
                ? 'bg-brand/15 text-brand-cyan'
                : 'text-content-secondary hover:bg-surface-elevated hover:text-content-primary'
            "
            @click="mainLayout.navigateTo('/analytics')"
          >
            {{ t('nav.analytics') }}
          </button>
          <button
            type="button"
            class="whitespace-nowrap rounded-md px-3 py-1.5 text-xs font-medium transition-colors"
            :class="
              mainLayout.isNavActive('/wallet')
                ? 'bg-brand/15 text-brand-cyan'
                : 'text-content-secondary hover:bg-surface-elevated hover:text-content-primary'
            "
            @click="mainLayout.navigateTo('/wallet')"
          >
            {{ t('nav.wallet') }}
          </button>
        </nav>
      </div>

      <div class="flex shrink-0 items-center gap-1.5 sm:gap-2">
        <UiBadge
          :tone="mainLayout.connectionBadge.value.tone"
          :has-pulse-dot="mainLayout.isRealtimeActive.value"
          class="hidden whitespace-nowrap sm:inline-flex"
        >
          {{ t(mainLayout.connectionBadge.value.key) }}
        </UiBadge>

        <template v-if="accountStore.isAuthenticated && accountStore.profile">
          <AlertBellDropdownView />

          <UiButton variant="secondary" size="sm" class="whitespace-nowrap" @click="depositAction.openDepositModal()">
            <ArrowDownToLine class="h-3.5 w-3.5 text-brand-cyan" />
            <span class="hidden sm:inline">{{ t('nav.deposit') }}</span>
          </UiButton>

          <UiButton variant="ghost" size="sm" class="whitespace-nowrap" @click="mainLayout.navigateTo('/account')">
            <User class="h-3.5 w-3.5 text-brand-cyan" />
            <span class="hidden max-w-[100px] truncate text-content-primary sm:inline">
              {{ accountStore.profile.nickname }}
            </span>
          </UiButton>
        </template>

        <template v-else>
          <UiButton variant="ghost" size="sm" class="whitespace-nowrap" @click="mainLayout.navigateTo('/login')">
            {{ t('nav.login') }}
          </UiButton>
          <UiButton variant="primary" size="sm" class="whitespace-nowrap" @click="mainLayout.navigateTo('/register')">
            {{ t('nav.register') }}
          </UiButton>
        </template>

        <UiDropdown
          :model-value="locale"
          :options="mainLayout.localeOptions"
          @update:model-value="mainLayout.handleLocaleChange"
        />
      </div>
    </header>

    <!-- 行動與平板快速導覽列 -->
    <nav
      class="flex items-center gap-1 overflow-x-auto border-b border-line bg-surface-card/90 px-3 py-1.5 lg:hidden"
    >
      <button
        type="button"
        class="shrink-0 whitespace-nowrap rounded px-2.5 py-1 text-xs font-medium"
        :class="mainLayout.isNavActive('/markets') ? 'bg-brand/20 text-brand-cyan' : 'text-content-secondary'"
        @click="mainLayout.navigateTo('/markets')"
      >
        {{ t('nav.markets') }}
      </button>
      <button
        type="button"
        class="shrink-0 whitespace-nowrap rounded px-2.5 py-1 text-xs font-medium"
        :class="mainLayout.isNavActive('/trade') ? 'bg-brand/20 text-brand-cyan' : 'text-content-secondary'"
        @click="mainLayout.navigateToDefaultTrade()"
      >
        {{ t('nav.trade') }}
      </button>
      <button
        type="button"
        class="shrink-0 whitespace-nowrap rounded px-2.5 py-1 text-xs font-medium"
        :class="mainLayout.isNavActive('/grid-bot') ? 'bg-brand/20 text-brand-cyan' : 'text-content-secondary'"
        @click="mainLayout.navigateTo('/grid-bot')"
      >
        {{ t('nav.gridBot') }}
      </button>
      <button
        type="button"
        class="shrink-0 whitespace-nowrap rounded px-2.5 py-1 text-xs font-medium"
        :class="mainLayout.isNavActive('/analytics') ? 'bg-brand/20 text-brand-cyan' : 'text-content-secondary'"
        @click="mainLayout.navigateTo('/analytics')"
      >
        {{ t('nav.analytics') }}
      </button>
      <button
        type="button"
        class="shrink-0 whitespace-nowrap rounded px-2.5 py-1 text-xs font-medium"
        :class="mainLayout.isNavActive('/wallet') ? 'bg-brand/20 text-brand-cyan' : 'text-content-secondary'"
        @click="mainLayout.navigateTo('/wallet')"
      >
        {{ t('nav.wallet') }}
      </button>
    </nav>

    <main class="flex-1">
      <slot />
    </main>

    <DepositModalView />

    <UiModal
      v-if="mainLayout.isPreviewMode"
      :is-open="mainLayout.isPreviewNoticeOpen.value"
      :title="t('common.previewNoticeTitle')"
      max-width-class="max-w-md"
      @close="mainLayout.dismissPreviewNotice()"
    >
      <p class="text-sm leading-relaxed text-content-secondary">
        {{ t('common.previewDisclaimer') }}
      </p>
      <template #footer>
        <div class="flex justify-end">
          <UiButton variant="primary" size="md" @click="mainLayout.dismissPreviewNotice()">
            {{ t('common.previewNoticeConfirm') }}
          </UiButton>
        </div>
      </template>
    </UiModal>
  </div>
</template>
