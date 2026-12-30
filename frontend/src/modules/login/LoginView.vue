<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { Cpu } from 'lucide-vue-next'
import UiButton from '@/components/button/UiButton.vue'
import UiInput from '@/components/input/UiInput.vue'
import { useLoginStore } from './useLoginStore'
import { useLoginAction } from './useLoginAction'

const { t } = useI18n()
const router = useRouter()
const loginStore = useLoginStore()
const loginAction = useLoginAction()
</script>

<template>
  <div class="tech-grid-bg flex min-h-[calc(100vh-56px)] items-center justify-center p-4">
    <div class="tech-panel w-full max-w-md border-line-bright p-7 shadow-panel">
      <div class="mb-6 flex items-center gap-3">
        <div
          class="flex h-10 w-10 items-center justify-center rounded-lg border border-brand/50 bg-brand/15 text-brand-cyan shadow-glow-blue"
        >
          <Cpu class="h-5 w-5" />
        </div>
        <div>
          <h1 class="text-lg font-bold text-content-primary">{{ t('account.loginTitle') }}</h1>
          <p class="text-xs text-content-secondary">{{ t('account.loginSubtitle') }}</p>
        </div>
      </div>

      <form class="space-y-4" @submit.prevent="loginAction.submitLogin">
        <UiInput
          :model-value="loginStore.email"
          type="email"
          :label="t('account.email')"
          :placeholder="t('account.emailPlaceholder')"
          autocomplete="email"
          @update:model-value="loginAction.setEmail"
        />

        <UiInput
          :model-value="loginStore.password"
          type="password"
          :label="t('account.password')"
          :placeholder="t('account.passwordPlaceholder')"
          autocomplete="current-password"
          @update:model-value="loginAction.setPassword"
        />

        <p
          v-if="loginStore.errorMessage"
          class="rounded border border-trade-sell/40 bg-trade-sell-soft px-3 py-2 text-xs text-trade-sell"
        >
          {{ loginStore.errorMessage }}
        </p>

        <UiButton
          type="submit"
          variant="primary"
          size="lg"
          is-block
          :is-loading="loginStore.isSubmitting"
        >
          {{ t('account.loginButton') }}
        </UiButton>
      </form>

      <div class="mt-5 text-center text-xs text-content-secondary">
        <span>{{ t('account.noAccount') }}</span>
        <button
          type="button"
          class="ml-1.5 font-medium text-brand-cyan hover:underline"
          @click="router.push('/register')"
        >
          {{ t('account.goRegister') }}
        </button>
      </div>
    </div>
  </div>
</template>
