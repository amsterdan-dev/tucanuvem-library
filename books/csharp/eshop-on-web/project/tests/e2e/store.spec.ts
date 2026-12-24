import { randomUUID } from 'node:crypto'
import { expect, test } from '@playwright/test'
import type { APIRequestContext, Page } from '@playwright/test'

const mailbox = process.env.ESHOP_MAIL_URL ?? 'http://127.0.0.1:8026'

async function emailLink(request: APIRequestContext, email: string, action: 'confirm' | 'reset') {
  let link = ''
  await expect.poll(async () => {
    const inbox = await request.get(`${mailbox}/api/v1/search?query=${encodeURIComponent(`to:${email}`)}`)
    if (!inbox.ok()) return false
    const { messages } = await inbox.json() as { messages: { ID: string }[] }
    for (const message of messages ?? []) {
      const result = await request.get(`${mailbox}/api/v1/message/${message.ID}`)
      const { Text } = await result.json() as { Text: string }
      const candidate = Text.trim()
      if (candidate.startsWith('http') && new URL(candidate).searchParams.get('action') === action) {
        link = candidate
        return true
      }
    }
    return false
  }).toBeTruthy()
  return link
}

async function register(page: Page, request: APIRequestContext, email: string, password: string) {
  await page.goto('/conta')
  await page.getByRole('button', { name: 'Criar conta' }).click()
  await page.getByLabel('E-mail').fill(email)
  await page.getByLabel('Senha').fill(password)
  await page.getByRole('button', { name: 'Continuar', exact: true }).click()
  await expect(page.getByRole('status')).toContainText('e-mail de confirmação')

  await page.goto(await emailLink(request, email, 'confirm'))
  await page.getByRole('button', { name: 'Confirmar e-mail' }).click()
  await expect(page.getByRole('status')).toContainText('E-mail confirmado')
}

async function login(page: Page, email: string, password: string) {
  await page.getByLabel('E-mail').fill(email)
  await page.getByLabel('Senha').fill(password)
  await page.getByRole('button', { name: 'Entrar', exact: true }).click()
}

test('renders the catalog and product on the server with JavaScript disabled', async ({ browser, baseURL }) => {
  const context = await browser.newContext({ baseURL, javaScriptEnabled: false })
  const page = await context.newPage()
  const response = await page.goto('/')
  expect(response?.status()).toBe(200)
  expect(response?.headers()['cache-control']).toContain('no-store')
  await expect(page.getByRole('heading', { name: 'Catálogo' })).toBeVisible()
  await expect(page.getByRole('article')).toHaveCount(12)
  await page.getByRole('link', { name: '.NET Bot Black Sweatshirt', exact: true }).first().click()
  await expect(page.getByRole('heading', { level: 1, name: '.NET Bot Black Sweatshirt' })).toBeVisible()
  const image = page.getByRole('img', { name: '.NET Bot Black Sweatshirt' })
  await expect(image).toBeVisible()
  expect(await image.evaluate((el: HTMLImageElement) => el.naturalWidth)).toBeGreaterThan(0)
  await context.close()
})

test('two first additions share the guest cart even when the first request pauses', async ({ page }) => {
  const names = ['Prism White T-Shirt · Classic', '.NET Black & White Mug']
  await page.goto('/')
  let release!: () => void
  const gate = new Promise<void>((resolve) => { release = resolve })
  let writes = 0
  await page.route('**/api/cart/items/*/increment', async (route) => {
    if (++writes === 1) await gate
    await route.continue()
  })
  const add = (name: string) => page.getByRole('article').filter({ hasText: name })
    .getByRole('button', { name: 'Adicionar ao carrinho' }).click()
  try {
    await add(names[0]!)
    await expect.poll(() => writes).toBe(1)
    await add(names[1]!)
    await expect(page.getByRole('button', { name: 'Adicionando…' })).toHaveCount(2)
    await page.getByRole('link', { name: 'Carrinho' }).click()
  } finally { release() }
  await expect(page.getByRole('heading', { name: 'Carrinho', exact: true })).toBeVisible()
  await expect.poll(() => writes).toBe(2)
  for (const name of names) await expect(page.getByText(name, { exact: true })).toBeVisible()
})

test('filters on mobile and keeps the catalog within the viewport', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/')
  await page.getByLabel('Buscar', { exact: true }).fill('Roslyn')
  await page.getByRole('button', { name: 'Aplicar filtros' }).click()
  await expect(page.getByRole('article')).toHaveCount(2)
  const dimensions = await page.evaluate(() => [document.documentElement.scrollWidth, window.innerWidth])
  expect(dimensions[0]).toBeLessThanOrEqual(dimensions[1])
  await page.getByRole('link', { name: 'Limpar' }).click()
  await expect(page.getByRole('article')).toHaveCount(12)
})

test('signing in waits for the first guest cart write', async ({ page, request }) => {
  const email = `cart-${randomUUID()}@example.test`
  const password = randomUUID()
  await register(page, request, email, password)
  await page.goto('/')
  let release!: () => void
  const gate = new Promise<void>((resolve) => { release = resolve })
  const sequence: string[] = []
  const url = '**/api/cart/items/*/increment'
  await page.route(url, async (route) => {
    await gate
    await route.continue()
  })
  const name = 'Prism White T-Shirt · Classic'
  try {
    const started = page.waitForRequest(url)
    await page.getByRole('article').filter({ hasText: name })
      .getByRole('button', { name: 'Adicionar ao carrinho' }).click()
    await started
    page.on('response', (res) => {
      if (new URL(res.url()).pathname.endsWith('/increment')) sequence.push('cart')
    })
    page.on('request', (req) => {
      if (new URL(req.url()).pathname === '/api/account/csrf') sequence.push('login')
    })
    await page.getByRole('link', { name: 'Entrar', exact: true }).click()
    await login(page, email, password)
  } finally { release() }
  await expect(page.getByRole('status')).toContainText('Você entrou na sua conta.')
  expect(sequence).toEqual(['cart', 'login'])
  await page.getByRole('link', { name: 'Carrinho' }).click()
  await expect(page.getByRole('link', { name, exact: true })).toBeVisible()
})

test('confirms account, merges guest cart, checks out, and records payment', async ({ page, request }) => {
  const email = `buyer-${randomUUID()}@example.test`
  const password = 'independent browser test password'
  await page.goto('/')
  const product = page.getByRole('article').filter({ hasText: 'Prism White T-Shirt · Classic' })
  await product.getByRole('button', { name: 'Adicionar ao carrinho' }).click()
  await expect(product.getByRole('status')).toHaveText('Adicionado')
  await register(page, request, email, password)

  await page.getByRole('link', { name: 'Carrinho' }).click()
  await expect(page.getByRole('link', { name: 'Prism White T-Shirt · Classic', exact: true })).toBeVisible()
  await page.getByRole('link', { name: 'Ir para entrega' }).click()
  await expect(page).toHaveURL(/\/conta.*next=checkout/)
  await login(page, email, password)
  await expect(page).toHaveURL(/\/checkout$/)

  await page.getByLabel('Nome de quem recebe').fill('Cliente de teste')
  await page.getByLabel('Rua, número e complemento').fill('Rua dos Testes, 12')
  await page.getByLabel('Cidade').fill('São Paulo')
  await page.getByLabel('CEP').fill('01200-000')
  await page.getByRole('button', { name: 'Reservar e criar pedido' }).click()
  await expect(page.getByText('Aguardando pagamento', { exact: true })).toBeVisible()
  await page.getByRole('button', { name: 'Simular pagamento' }).click()
  await expect(page.getByText('Pago', { exact: true })).toBeVisible()
  await page.reload()
  await expect(page.getByText('Pago', { exact: true })).toBeVisible()
  await page.getByRole('link', { name: 'Seus pedidos' }).click()
  await expect(page.getByRole('heading', { name: 'Seus pedidos' })).toBeVisible()

  const cookies = await page.context().cookies()
  expect(cookies.find((cookie) => cookie.name === 'shop.session')?.httpOnly).toBe(true)
  expect(cookies.some((cookie) => cookie.name === 'shop.guest')).toBe(false)
})

test('resets the password through the link sent by email', async ({ page, request }) => {
  const email = `reset-${randomUUID()}@example.test`
  await register(page, request, email, 'an original password for reset')
  await page.getByRole('button', { name: 'Esqueci minha senha' }).click()
  await page.getByLabel('E-mail').fill(email)
  await page.getByRole('button', { name: 'Continuar', exact: true }).click()
  await expect(page.getByRole('status')).toContainText('recuperar a senha')
  await page.goto(await emailLink(request, email, 'reset'))
  const changed = 'a different password for the account'
  await page.getByLabel('Senha').fill(changed)
  await page.getByRole('button', { name: 'Redefinir senha' }).click()
  await expect(page.getByRole('status')).toContainText('Senha atualizada')
  await login(page, email, changed)
  await expect(page.getByRole('heading', { name: email })).toBeVisible()
})

test('recovers the order after the checkout response is lost and the page reloads', async ({ page, request }) => {
  const email = 'retry-' + randomUUID() + '@example.test'
  const password = 'an independent checkout retry test password'
  await register(page, request, email, password)
  await login(page, email, password)
  await expect(page.getByRole('heading', { name: email })).toBeVisible()
  await page.goto('/')
  const product = page.getByRole('article').filter({ hasText: '.NET Black & White Mug' })
  await product.getByRole('button', { name: 'Adicionar ao carrinho' }).click()
  await expect(product.getByRole('status')).toHaveText('Adicionado')

  await page.goto('/checkout')
  await page.getByLabel('Nome de quem recebe').fill('Cliente')
  await page.getByLabel('Rua, número e complemento').fill('Rua dos Testes, 12')
  await page.getByLabel('Cidade').fill('São Paulo')
  await page.getByLabel('CEP').fill('01200-000')

  let orderId = ''
  await page.route(url => /^\/api\/orders\/?$/.test(url.pathname), async route => {
    if (route.request().method() !== 'POST') return route.continue()
    const response = await route.fetch()
    expect(response.ok()).toBe(true)
    orderId = (await response.json() as { id: string }).id
    await route.abort()
  }, { times: 1 })
  await page.getByRole('button', { name: 'Reservar e criar pedido' }).click()
  await expect(page.getByRole('alert')).toBeVisible()
  expect(orderId).not.toBe('')
  await page.reload()
  await expect(page).toHaveURL('/pedidos/' + orderId)
  await expect(page.getByText('Aguardando pagamento', { exact: true })).toBeVisible()
  const orders = await page.request.get('/api/orders')
  expect(await orders.json()).toEqual([expect.objectContaining({ id: orderId })])
  expect(await page.evaluate(() => Object.keys(sessionStorage).some(key => key.startsWith('eshop.checkout.')))).toBe(false)
})

test('shows the changed cart and waits for explicit confirmation before reserving', async ({ page, request }) => {
  const email = `summary-${randomUUID()}@example.test`
  const password = 'an independent summary test password'
  await register(page, request, email, password)
  await login(page, email, password)
  await expect(page.getByRole('heading', { name: email })).toBeVisible()
  await page.goto('/')
  const product = page.getByRole('article').filter({ hasText: '.NET Bot Black Sweatshirt' })
  await product.getByRole('button', { name: 'Adicionar ao carrinho' }).click()
  await expect(product.getByRole('status')).toHaveText('Adicionado')

  await page.goto('/checkout')
  await page.getByLabel('Nome de quem recebe').fill('Cliente')
  await page.getByLabel('Rua, número e complemento').fill('Rua dos Testes, 12')
  await page.getByLabel('Cidade').fill('São Paulo')
  await page.getByLabel('CEP').fill('01200-000')
  const before = await page.request.get('/api/cart')
  const [{ productId }] = (await before.json()).items
  const { token } = await (await page.request.get('/api/account/csrf')).json()
  const updated = await page.request.put(`/api/cart/items/${productId}`, {
    headers: { 'X-CSRF': token }, data: { quantity: 2 },
  })
  expect(updated.ok()).toBe(true)

  await page.getByRole('button', { name: 'Reservar e criar pedido' }).click()
  await expect(page.getByRole('status')).toContainText('O resumo mudou')
  await expect(page.getByText(/2 × .NET Bot Black Sweatshirt/)).toBeVisible()
  expect(await (await page.request.get('/api/orders')).json()).toEqual([])
  await page.getByRole('button', { name: 'Confirmar resumo e criar pedido' }).click()
  await expect(page.getByText('Aguardando pagamento', { exact: true })).toBeVisible()
  const orders = await (await page.request.get('/api/orders')).json()
  expect(orders).toEqual([expect.objectContaining({
    items: [expect.objectContaining({ productId, quantity: 2 })],
  })])

  // A second tab still shows the pending order after this one cancels it.
  const other = await page.context().newPage()
  await other.goto(page.url())
  const pay = other.getByRole('button', { name: 'Simular pagamento' })
  await expect(pay).toBeEnabled()
  await page.getByRole('button', { name: 'Cancelar pedido' }).click()
  await expect(page.getByText('Cancelado', { exact: true })).toBeVisible()
  await pay.click()
  await expect(other.getByRole('alert')).toContainText('O pedido foi cancelado')
  await expect(other.getByText('Cancelado', { exact: true })).toBeVisible()
  await expect(pay).toHaveCount(0)
  await expect(other.getByRole('button', { name: 'Cancelar pedido' })).toHaveCount(0)
  await other.close()
})
