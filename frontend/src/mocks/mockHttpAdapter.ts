import type { AxiosInstance, AxiosResponse, InternalAxiosRequestConfig } from 'axios'
import { emitRealtimeEvent } from '@/core/realtime/realtimeClient'
import type { CreatePriceAlertPayload } from '@/modules/alert/alert.types'
import type { CreateGridBotPayload } from '@/modules/gridBot/gridBot.types'
import type { PlaceOrderPayload } from '@/modules/trade/trade.types'
import { devMockEngine } from './mockEngine'

const MOCK_LATENCY_MS = 120
const DEFAULT_ORDERBOOK_DEPTH = 26
const HTTP_STATUS_OK = 200
const HTTP_STATUS_BAD_REQUEST = 400
const HTTP_STATUS_NOT_FOUND = 404

const ORDERBOOK_ROUTE_REGEX = /^\/markets\/([^/]+)\/orderbook$/
const TRADES_ROUTE_REGEX = /^\/markets\/([^/]+)\/trades$/
const KLINES_ROUTE_REGEX = /^\/markets\/([^/]+)\/klines$/
const CANCEL_ORDER_ROUTE_REGEX = /^\/orders\/([^/]+)$/
const STOP_BOT_ROUTE_REGEX = /^\/grid-bots\/([^/]+)\/stop$/
const DELETE_ALERT_ROUTE_REGEX = /^\/alerts\/([^/]+)$/

interface MockRequestContext {
  config: InternalAxiosRequestConfig
  method: string
  url: string
  body: Record<string, unknown>
  params: Record<string, string | number | undefined>
}

function buildSuccessResponse<T>(
  config: InternalAxiosRequestConfig,
  payload: T,
): AxiosResponse {
  return {
    data: { success: true, data: payload, error: null },
    status: HTTP_STATUS_OK,
    statusText: 'OK',
    headers: {},
    config,
  }
}

function buildErrorRejection(
  config: InternalAxiosRequestConfig,
  status: number,
  code: string,
  message: string,
): Promise<never> {
  return Promise.reject({
    response: {
      status,
      data: { success: false, data: null, error: { code, message } },
      headers: {},
      config,
    },
    message,
  })
}

const ACCOUNT_ROUTE_HANDLERS: Record<string, (ctx: MockRequestContext) => AxiosResponse> = {
  'POST /account/login': (ctx) =>
    buildSuccessResponse(ctx.config, devMockEngine.login(String(ctx.body.email ?? ''))),
  'POST /account/register': (ctx) =>
    buildSuccessResponse(
      ctx.config,
      devMockEngine.register(String(ctx.body.email ?? ''), String(ctx.body.nickname ?? '')),
    ),
  'GET /account/me': (ctx) => buildSuccessResponse(ctx.config, devMockEngine.getProfile()),
  'GET /account/session-status': (ctx) =>
    buildSuccessResponse(ctx.config, devMockEngine.getSessionStatus()),
  'POST /account/refresh': (ctx) =>
    buildSuccessResponse(ctx.config, devMockEngine.refreshSession()),
  'POST /account/logout': (ctx) => buildSuccessResponse(ctx.config, devMockEngine.logout()),
}

function handleAccountRequest(ctx: MockRequestContext): AxiosResponse | null {
  const routeKey = `${ctx.method} ${ctx.url}`
  const handler = ACCOUNT_ROUTE_HANDLERS[routeKey]

  return handler ? handler(ctx) : null
}

function handleMarketRequest(ctx: MockRequestContext): AxiosResponse | null {
  if (ctx.method !== 'GET') {
    return null
  }

  if (ctx.url === '/markets/tickers') {
    return buildSuccessResponse(ctx.config, devMockEngine.getTickers())
  }

  const orderBookMatch = ctx.url.match(ORDERBOOK_ROUTE_REGEX)

  if (orderBookMatch?.[1]) {
    const depth = Number(ctx.params.depth ?? DEFAULT_ORDERBOOK_DEPTH)

    return buildSuccessResponse(ctx.config, devMockEngine.getOrderBook(orderBookMatch[1], depth))
  }

  const tradesMatch = ctx.url.match(TRADES_ROUTE_REGEX)

  if (tradesMatch?.[1]) {
    return buildSuccessResponse(ctx.config, devMockEngine.getRecentTrades(tradesMatch[1]))
  }

  const klinesMatch = ctx.url.match(KLINES_ROUTE_REGEX)

  if (klinesMatch?.[1]) {
    const interval = String(ctx.params.interval ?? '1m')

    return buildSuccessResponse(ctx.config, devMockEngine.getKlines(klinesMatch[1], interval))
  }

  return null
}

function handleWalletRequest(ctx: MockRequestContext): AxiosResponse | null {
  if (ctx.method === 'GET' && ctx.url === '/wallets/balances') {
    return buildSuccessResponse(ctx.config, devMockEngine.getBalances())
  }

  if (ctx.method === 'GET' && ctx.url === '/wallets/ledgers') {
    const asset = ctx.params.asset ? String(ctx.params.asset) : undefined

    return buildSuccessResponse(ctx.config, devMockEngine.getLedgers(asset))
  }

  if (ctx.method === 'POST' && ctx.url === '/wallets/deposit') {
    const asset = String(ctx.body.asset ?? 'USDT')
    const amount = typeof ctx.body.amount === 'number' ? ctx.body.amount : undefined
    const updated = devMockEngine.depositAssets(asset, amount)

    emitRealtimeEvent('BalanceUpdated', devMockEngine.getBalances())

    return buildSuccessResponse(ctx.config, updated)
  }

  if (ctx.method === 'GET' && ctx.url === '/analytics/portfolio') {
    return buildSuccessResponse(ctx.config, devMockEngine.getPortfolioAnalytics())
  }

  return null
}

function handleOrderQueryRequest(ctx: MockRequestContext): AxiosResponse | null {
  const symbol = ctx.params.symbol ? String(ctx.params.symbol) : undefined

  if (ctx.url === '/orders/open') {
    return buildSuccessResponse(ctx.config, devMockEngine.getOpenOrders(symbol))
  }

  if (ctx.url === '/orders/history') {
    return buildSuccessResponse(ctx.config, devMockEngine.getOrderHistory(symbol))
  }

  if (ctx.url === '/orders/trades') {
    return buildSuccessResponse(ctx.config, devMockEngine.getUserTrades(symbol))
  }

  return null
}

function handleOrderRequest(ctx: MockRequestContext): AxiosResponse | null {
  if (ctx.method === 'GET') {
    return handleOrderQueryRequest(ctx)
  }

  if (ctx.method === 'POST' && ctx.url === '/orders') {
    const created = devMockEngine.placeOrder(ctx.body as unknown as PlaceOrderPayload)

    emitRealtimeEvent('UserOrderUpdated', created)
    emitRealtimeEvent('BalanceUpdated', devMockEngine.getBalances())

    return buildSuccessResponse(ctx.config, created)
  }

  if (ctx.method === 'DELETE' && ctx.url.startsWith('/orders/open')) {
    const querySymbol = ctx.url.includes('symbol=') ? ctx.url.split('symbol=')[1] : undefined
    const cancelledOrders = devMockEngine.cancelAllOpenOrders(querySymbol)

    for (const item of cancelledOrders) {
      emitRealtimeEvent('UserOrderUpdated', item)
    }
    emitRealtimeEvent('BalanceUpdated', devMockEngine.getBalances())

    return buildSuccessResponse(ctx.config, cancelledOrders)
  }

  const cancelMatch = ctx.url.match(CANCEL_ORDER_ROUTE_REGEX)

  if (ctx.method === 'DELETE' && cancelMatch?.[1]) {
    const cancelled = devMockEngine.cancelOrder(cancelMatch[1])

    emitRealtimeEvent('UserOrderUpdated', cancelled)
    emitRealtimeEvent('BalanceUpdated', devMockEngine.getBalances())

    return buildSuccessResponse(ctx.config, cancelled)
  }

  return null
}

function handleAlertAndBotRequest(ctx: MockRequestContext): AxiosResponse | null {
  if (ctx.method === 'GET' && ctx.url === '/grid-bots') {
    return buildSuccessResponse(ctx.config, devMockEngine.getGridBots())
  }

  if (ctx.method === 'POST' && ctx.url === '/grid-bots') {
    const createdBot = devMockEngine.createGridBot(ctx.body as unknown as CreateGridBotPayload)

    emitRealtimeEvent('BalanceUpdated', devMockEngine.getBalances())

    return buildSuccessResponse(ctx.config, createdBot)
  }

  const stopBotMatch = ctx.url.match(STOP_BOT_ROUTE_REGEX)

  if (ctx.method === 'POST' && stopBotMatch?.[1]) {
    const stoppedBot = devMockEngine.stopGridBot(stopBotMatch[1])

    emitRealtimeEvent('BalanceUpdated', devMockEngine.getBalances())

    return buildSuccessResponse(ctx.config, stoppedBot)
  }

  if (ctx.method === 'GET' && ctx.url === '/alerts') {
    return buildSuccessResponse(ctx.config, devMockEngine.getPriceAlerts())
  }

  if (ctx.method === 'POST' && ctx.url === '/alerts') {
    const createdAlert = devMockEngine.createPriceAlert(
      ctx.body as unknown as CreatePriceAlertPayload,
    )

    return buildSuccessResponse(ctx.config, createdAlert)
  }

  const deleteAlertMatch = ctx.url.match(DELETE_ALERT_ROUTE_REGEX)

  if (ctx.method === 'DELETE' && deleteAlertMatch?.[1]) {
    return buildSuccessResponse(ctx.config, devMockEngine.deletePriceAlert(deleteAlertMatch[1]))
  }

  return null
}

const REQUEST_HANDLERS = [
  handleAccountRequest,
  handleMarketRequest,
  handleWalletRequest,
  handleOrderRequest,
  handleAlertAndBotRequest,
]

async function executeMockAdapter(config: InternalAxiosRequestConfig): Promise<AxiosResponse> {
  await new Promise((resolve) => window.setTimeout(resolve, MOCK_LATENCY_MS))

  const parsedBody = typeof config.data === 'string' ? JSON.parse(config.data) : config.data
  const ctx: MockRequestContext = {
    config,
    method: (config.method ?? 'get').toUpperCase(),
    url: (config.url ?? '').replace(/^\/api\/v1/, ''),
    body: (parsedBody ?? {}) as Record<string, unknown>,
    params: (config.params ?? {}) as Record<string, string | number | undefined>,
  }

  try {
    for (const handler of REQUEST_HANDLERS) {
      const response = handler(ctx)

      if (response) {
        return response
      }
    }

    return buildErrorRejection(
      config,
      HTTP_STATUS_NOT_FOUND,
      'INTERNAL_ERROR',
      `找不到 Mock 端點：${ctx.method} ${ctx.url}`,
    )
  } catch (error) {
    const typed = error as { status?: number; code?: string; message?: string }

    return buildErrorRejection(
      config,
      typed.status ?? HTTP_STATUS_BAD_REQUEST,
      typed.code ?? 'INTERNAL_ERROR',
      typed.message ?? 'Mock 模擬執行失敗',
    )
  }
}

export function installDevMockAdapter(axiosInstance: AxiosInstance): void {
  axiosInstance.defaults.adapter = executeMockAdapter
}
