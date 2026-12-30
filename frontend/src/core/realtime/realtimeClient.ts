import { ref } from 'vue'
import {
  type HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr'
import { getAccessToken } from '@/core/http/httpClient'

export type RealtimeConnectionStatus = 'connected' | 'reconnecting' | 'mock' | 'disconnected'

export type RealtimeEventName =
  | 'TickerUpdated'
  | 'OrderBookUpdated'
  | 'TradeExecuted'
  | 'KlineUpdated'
  | 'UserOrderUpdated'
  | 'BalanceUpdated'
  | 'PriceAlertTriggered'

type EventListener = (payload: unknown) => void

const RECONNECT_DELAY_SHORT_MS = 2_000
const RECONNECT_DELAY_MEDIUM_MS = 5_000
const RECONNECT_DELAY_LONG_MS = 10_000
const RECONNECT_RETRY_DELAYS_MS = [
  0,
  RECONNECT_DELAY_SHORT_MS,
  RECONNECT_DELAY_MEDIUM_MS,
  RECONNECT_DELAY_LONG_MS,
]

export const realtimeStatus = ref<RealtimeConnectionStatus>('disconnected')

const listenersMap = new Map<RealtimeEventName, Set<EventListener>>()
let hubConnection: HubConnection | null = null
let activeSubscribedSymbol: string | null = null

export function emitRealtimeEvent<T>(eventName: RealtimeEventName, payload: T): void {
  const listeners = listenersMap.get(eventName)

  if (!listeners) {
    return
  }

  for (const listener of listeners) {
    listener(payload)
  }
}

export function onRealtimeEvent<T>(
  eventName: RealtimeEventName,
  handler: (payload: T) => void,
): () => void {
  let listeners = listenersMap.get(eventName)

  if (!listeners) {
    listeners = new Set<EventListener>()
    listenersMap.set(eventName, listeners)
  }

  const wrapped: EventListener = (payload) => handler(payload as T)

  listeners.add(wrapped)

  return () => {
    listeners?.delete(wrapped)
  }
}

export async function connectRealtime(): Promise<void> {
  if ((import.meta.env.DEV || __APP_PREVIEW_MODE__) && __APP_ENABLE_MOCK__) {
    const { startMockRealtimeFeed } = await import('@/mocks/mockRealtimeFeed')

    startMockRealtimeFeed()
    realtimeStatus.value = 'mock'

    return
  }

  if (hubConnection && hubConnection.state === HubConnectionState.Connected) {
    return
  }

  const hubUrl = import.meta.env.VITE_HUB_URL || '/hubs/market'

  hubConnection = new HubConnectionBuilder()
    .withUrl(hubUrl, {
      accessTokenFactory: () => getAccessToken(),
    })
    .withAutomaticReconnect(RECONNECT_RETRY_DELAYS_MS)
    .configureLogging(LogLevel.Warning)
    .build()

  const events: RealtimeEventName[] = [
    'TickerUpdated',
    'OrderBookUpdated',
    'TradeExecuted',
    'KlineUpdated',
    'UserOrderUpdated',
    'BalanceUpdated',
    'PriceAlertTriggered',
  ]

  for (const eventName of events) {
    hubConnection.on(eventName, (payload: unknown) => {
      emitRealtimeEvent(eventName, payload)
    })
  }

  hubConnection.onreconnecting(() => {
    realtimeStatus.value = 'reconnecting'
  })

  hubConnection.onreconnected(async () => {
    realtimeStatus.value = 'connected'
    if (activeSubscribedSymbol) {
      await invokeSubscribe(activeSubscribedSymbol)
    }
  })

  hubConnection.onclose(() => {
    realtimeStatus.value = 'disconnected'
  })

  try {
    await hubConnection.start()
    realtimeStatus.value = 'connected'
    if (activeSubscribedSymbol) {
      await invokeSubscribe(activeSubscribedSymbol)
    }
  } catch {
    realtimeStatus.value = 'disconnected'
  }
}

export async function reconnectRealtimeWithToken(): Promise<void> {
  if ((import.meta.env.DEV || __APP_PREVIEW_MODE__) && __APP_ENABLE_MOCK__) {
    return
  }

  if (hubConnection) {
    await hubConnection.stop()
    hubConnection = null
  }

  await connectRealtime()
}

export async function subscribeSymbolChannel(symbol: string): Promise<void> {
  const normalized = symbol.toUpperCase()
  const previousSymbol = activeSubscribedSymbol

  activeSubscribedSymbol = normalized

  if ((import.meta.env.DEV || __APP_PREVIEW_MODE__) && __APP_ENABLE_MOCK__) {
    const { setMockActiveSymbol } = await import('@/mocks/mockRealtimeFeed')

    setMockActiveSymbol(normalized)

    return
  }

  if (!hubConnection || hubConnection.state !== HubConnectionState.Connected) {
    return
  }

  if (previousSymbol && previousSymbol !== normalized) {
    await hubConnection.invoke('UnsubscribeSymbol', previousSymbol).catch(() => undefined)
  }

  await invokeSubscribe(normalized)
}

async function invokeSubscribe(symbol: string): Promise<void> {
  if (!hubConnection || hubConnection.state !== HubConnectionState.Connected) {
    return
  }

  await hubConnection.invoke('SubscribeSymbol', symbol).catch(() => undefined)
}
