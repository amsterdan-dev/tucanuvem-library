import http from 'k6/http'
import { check, fail, sleep } from 'k6'
import { vu } from "k6/execution"

const shop = __ENV.SHOP_URL || 'http://storefront:3000'
const mail = __ENV.MAILPIT_URL || 'http://mail:8025'
const users = 5
const iterations = 4
const password = 'a lab-only checkout load testing password'

export const options = {
  scenarios: {
    checkout: { executor: 'per-vu-iterations', vus: users, iterations, maxDuration: '90s' },
  },
  noCookiesReset: true,
  setupTimeout: '60s',
  thresholds: {
    checks: ['rate==1'],
    'http_req_failed{phase:load}': ['rate<0.01'],
    'http_req_duration{operation:checkout}': ['p(95)<1000'],
    'http_reqs{operation:checkout}': [`count==${users * iterations}`],
  },
}

function request(method, path, payload, operation, phase) {
  const response = http.request(method, shop + path,
    payload === undefined ? null : JSON.stringify(payload),
    { headers: { 'Content-Type': 'application/json' }, tags: { operation, phase } })
  return response
}

function mutation(method, path, payload, operation, phase) {
  const csrf = request('GET', '/api/account/csrf', undefined, 'csrf', phase)
  if (csrf.status !== 200) fail(`Antiforgery status ${csrf.status}`)
  return http.request(method, shop + path,
    payload === undefined ? null : JSON.stringify(payload),
    { headers: { 'Content-Type': 'application/json', 'X-CSRF': csrf.json('token') }, tags: { operation, phase } })
}

function requireOk(response, name) {
  if (!check(response, { [name]: (result) => result.status === 200 })) {
    fail(`${name}: HTTP ${response.status}`)
  }
  return response.json()
}

function confirm(email) {
  const until = Date.now() + 8000
  while (Date.now() < until) {
    const inbox = http.get(mail + '/api/v1/search?query=' + encodeURIComponent('to:' + email))
    if (inbox.status === 200 && inbox.json('messages')?.length) {
      const message = inbox.json('messages')[0]
      const body = http.get(mail + '/api/v1/message/' + message.ID).json('Text')
      const token = /[?&]token=([^&\s]+)/.exec(body)?.[1]
      if (token) {
        requireOk(mutation('POST', '/api/account/confirm',
          { email, token: decodeURIComponent(token) }, 'confirm', 'setup'), 'conta confirmada')
        return
      }
    }
    sleep(0.2)
  }
  fail('E-mail de confirmação não apareceu no Mailpit.')
}

export function setup() {
  const catalog = requireOk(request('GET', '/api/catalog', undefined, 'catalog', 'setup'), 'catálogo disponível')
  const product = catalog.items.find((item) => item.available >= users)
  if (!product) fail('Use um banco de teste com um produto com pelo menos cinco unidades.')

  const batch = crypto.randomUUID()
  const emails = []
  for (let i = 0; i < users; i++) {
    const email = `k6-${batch}-${i}@example.test`
    requireOk(mutation('POST', '/api/account/register', { email, password }, 'register', 'setup'), 'conta registrada')
    confirm(email)
    emails.push(email)
  }
  return { emails, product: product.id, stock: product.available }
}

// Cada usuário virtual conserva suas próprias chaves entre as quatro rodadas.
const created = new Set()
export default function ({ emails, product }) {
  if (vu.iterationInScenario === 0) {
    requireOk(mutation('POST', '/api/account/login', { email: emails[vu.idInTest - 1], password }, 'login', 'load'), 'sessão criada')
  }
  requireOk(request('GET', '/api/catalog', undefined, 'catalog', 'load'), 'catálogo consultado')
  requireOk(mutation('PUT', `/api/cart/items/${product}`, { quantity: 1 }, 'cart', 'load'), 'item no carrinho')

  const summary = requireOk(request('GET', '/api/cart', undefined, 'summary', 'load'), 'resumo consultado')
  const order = requireOk(mutation('POST', '/api/orders', {
    requestId: crypto.randomUUID(), recipient: 'Comprador de teste',
    street: 'Rua Teste, 1', city: 'São Paulo', postalCode: '01200-000',
    confirmedItems: summary.items.map(({ productId, quantity, unitPrice, name }) => ({ productId, quantity, unitPrice, name })),
  }, 'checkout', 'load'), 'pedido criado')
  if (!check(order, {
    'pedido novo do comprador': (x) => typeof x.id === 'string' && x.id.length > 0 && !created.has(x.id),
    'reserva aberta com o produto correto': (x) => x.status === 'AwaitingPayment' &&
      x.items?.length === 1 && x.items[0].productId === product && x.items[0].quantity === 1,
  })) fail('A reserva não corresponde a esta rodada.')
  created.add(order.id)
  const cancelled = requireOk(mutation('POST', `/api/orders/${order.id}/cancel`, null, 'cancel', 'load'), 'pedido cancelado')
  check(cancelled, { 'mesmo pedido cancelado': (x) => x.id === order.id && x.status === 'Cancelled' })
  if (vu.iterationInScenario === iterations - 1) {
    const history = requireOk(request('GET', '/api/orders', undefined, 'history', 'load'), 'histórico lido')
    check(history, { 'quatro pedidos distintos no histórico desta conta': (rows) =>
      created.size === iterations && rows.length === iterations &&
      new Set(rows.map((x) => x.id)).size === iterations &&
      rows.every((x) => created.has(x.id) && x.status === 'Cancelled') })
  }
}

export function teardown({ product, stock }) {
  const item = request('GET', `/api/catalog/${product}`, undefined, 'stock', 'teardown')
  check(item, { 'saldo final é igual ao inicial': (response) =>
    response.status === 200 && response.json('available') === stock })
}
