<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { Sparkles } from 'lucide-vue-next'
import UiButton from '@/components/button/UiButton.vue'
import UiInput from '@/components/input/UiInput.vue'
import { useRegisterStore } from './useRegisterStore'
import { useRegisterAction } from './useRegisterAction'

const { t } = useI18n()
const router = useRouter()
const registerStore = useRegisterStore()
const registerAction = useRegisterAction()
</script>

<template>
  <div class="tech-grid-bg flex min-h-[calc(100vh-56px)] items-center justify-center p-4">
    <div class="tech-panel w-full max-w-md border-line-bright p-7 shadow-panel">
      <div class="mb-6 flex items-center gap-3">
        <div
          class="flex h-10 w-10 items-center justify-center rounded-lg border border-brand-cyan/50 bg-brand-cyan/15 text-brand-cyan shadow-glow-cyan"
        >
          <Sparkles class="h-5 w-5" />
        </div>
        <div>
          <h1 class="text-lg font-bold text-content-primary">{{ t('account.registerTitle') }}</h1>
          <p class="text-xs text-content-secondary">{{ t('account.registerSubtitle') }}</p>
        </div>
      </div>

      <form class="space-y-4" @submit.prevent="registerAction.submitRegister">
        <UiInput
          :model-value="registerStore.nickname"
          type="text"
          :label="t('account.nickname')"
          :placeholder="t('account.nicknamePlaceholder')"
          @update:model-value="registerAction.setNickname"
        />

        <UiInput
          :model-value="registerStore.email"
          type="email"
          :label="t('account.email')"
          :placeholder="t('account.emailPlaceholder')"
          autocomplete="email"
          @update:model-value="registerAction.setEmail"
        />

        <UiInput
          :model-value="registerStore.password"
          type="password"
          :label="t('account.password')"
          :placeholder="t('account.passwordPlaceholder')"
          autocomplete="new-password"
          @update:model-value="registerAction.setPassword"
        />

        <p
          v-if="registerStore.errorMessage"
          class="rounded border border-trade-sell/40 bg-trade-sell-soft px-3 py-2 text-xs text-trade-sell"
        >
          {{ registerStore.errorMessage }}
        </p>

        <UiButton
          type="submit"
          variant="primary"
          size="lg"
          is-block
          :is-loading="registerStore.isSubmitting"
        >
          {{ t('account.registerButton') }}
        </UiButton>
      </form>

      <div class="mt-5 text-center text-xs text-content-secondary">
        <span>{{ t('account.hasAccount') }}</span>
        <button
          type="button"
          class="ml-1.5 font-medium text-brand-cyan hover:underline"
          @click="router.push('/login')"
        >
          {{ t('account.goLogin') }}
        </button>
      </div>
    </div>
  </div>
</template>
