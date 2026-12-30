<script setup lang="ts">
import { onMounted } from 'vue'
import MainLayout from '@/layouts/MainLayout.vue'
import UiToastContainer from '@/components/toast/UiToastContainer.vue'
import { dismissToast, toastState } from '@/core/toast/toastService'
import { useAccountAction } from '@/modules/account/useAccountAction'

const accountAction = useAccountAction()

onMounted(() => {
  void accountAction.initializeAppBootstrap()
})
</script>

<template>
  <MainLayout>
    <RouterView />
  </MainLayout>
  <UiToastContainer :toasts="toastState.items" @dismiss="dismissToast" />
</template>
