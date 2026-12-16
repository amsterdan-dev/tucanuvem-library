import { randomUUID } from 'node:crypto'
import { expect, test } from '@playwright/test'
import type { APIRequestContext, Page } from '@playwright/test'

const mailbox = process.env.MYMEETINGS_MAIL_URL ?? 'http://localhost:8027'
const adminEmail = process.env.MYMEETINGS_TEST_ADMIN_EMAIL
const adminPassword = process.env.MYMEETINGS_TEST_ADMIN_PASSWORD

async function confirmationLink(mail: APIRequestContext, recipient: string) {
  const response = await mail.get(`${mailbox}/api/v1/messages?limit=100`)
  expect(response.ok()).toBeTruthy()
  const { messages } = await response.json() as {
    messages: { ID: string; To: { Address: string }[] }[],
  }
  const item = messages.find(message => message.To.some(address => address.Address === recipient))
  if (!item) return null

  const detail = await mail.get(`${mailbox}/api/v1/message/${encodeURIComponent(item.ID)}`)
  expect(detail.ok()).toBeTruthy()
  const body = await detail.json() as { HTML: string }
  return body.HTML.match(/href="([^"]+\/confirmar\/[a-f0-9-]{36})"/i)?.[1] ?? null
}

async function attemptLogin(page: Page, email: string, password: string) {
  await page.getByLabel('E-mail').fill(email)
  await page.getByLabel('Senha').fill(password)
  const response = page.waitForResponse(result =>
    result.request().method() === 'POST' && result.url().endsWith('/backend/api/userAccess/session/login'),
  )
  await page.getByRole('button', { name: 'Entrar', exact: true }).click()
  return (await response).status()
}

test('cadastro por e-mail, login, proposta e aprovação por administrador', async ({ browser, page, request, baseURL }) => {
  if (!adminEmail || !adminPassword || !baseURL) {
    throw new Error('Configure MYMEETINGS_TEST_ADMIN_EMAIL, MYMEETINGS_TEST_ADMIN_PASSWORD e a origem do frontend.')
  }

  const suffix = randomUUID().slice(0, 10)
  const email = `leitora-${suffix}@example.test`
  const password = `Meetings-7-${randomUUID()}`
  const group = `Arquitetura em comunidade ${suffix}`

  await page.goto('/')
  await page.getByRole('link', { name: 'Criar minha conta' }).click()
  await page.getByLabel('Nome', { exact: true }).fill('Marina')
  await page.getByLabel('Sobrenome').fill('Lima')
  await page.getByLabel('E-mail').fill(email)
  await page.getByLabel('Senha').fill(password)
  await page.getByRole('button', { name: 'Criar conta', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Confira seu e-mail' })).toBeVisible()

  await page.getByRole('link', { name: 'Ir para o login' }).click()
  expect(await attemptLogin(page, email, password)).toBe(401)
  await expect(page.getByRole('alert')).toContainText('confirme o cadastro pelo e-mail')

  let link: string | null = null
  await expect.poll(async () => {
    link = await confirmationLink(request, email)
    return link
  }, { timeout: 45_000 }).not.toBeNull()

  const destination = new URL(link!)
  expect(destination.origin).toBe(new URL(baseURL).origin)
  await page.goto(destination.href)
  await page.getByRole('button', { name: 'Confirmar meu cadastro' }).click()
  await expect(page.getByRole('heading', { name: 'Cadastro confirmado' })).toBeVisible()

  await page.getByRole('link', { name: 'Ir para o login' }).click()
  await expect.poll(() => attemptLogin(page, email, password), {
    timeout: 45_000, intervals: [1_500, 2_000, 3_000],
  }).toBe(204)
  await expect(page.getByRole('heading', { name: 'Encontre seu grupo' })).toBeVisible()
  const sessionCookie = (await page.context().cookies()).find(cookie => cookie.name === 'mymeetings.session')
  expect(sessionCookie).toMatchObject({ httpOnly: true, secure: new URL(baseURL).protocol === 'https:' })
  await expect(page.getByRole('link', { name: 'Administração' })).toHaveCount(0)
  expect((await page.request.get('/backend/api/administration/meetingGroupProposals')).status()).toBe(403)

  await page.goto('/administracao')
  await expect(page.getByRole('heading', { name: 'Acesso restrito' })).toBeVisible()
  await page.getByRole('link', { name: 'Voltar aos grupos' }).click()
  await page.getByRole('link', { name: 'Propor grupo' }).click()
  await page.getByLabel('Nome do grupo').fill(group)
  await page.getByLabel('Descrição').fill('Encontros para trocar experiências sobre sistemas modulares.')
  await page.getByLabel('Cidade').fill('São Paulo')
  await page.getByLabel('País').selectOption('BR')
  await page.getByRole('button', { name: 'Enviar proposta' }).click()
  const ownProposal = page.getByRole('article').filter({ hasText: group })
  await expect(ownProposal).toContainText('Em análise')

  const adminContext = await browser.newContext({ baseURL })
  try {
    const admin = await adminContext.newPage()
    await admin.goto('/entrar')
    expect(await attemptLogin(admin, adminEmail, adminPassword)).toBe(204)
    await admin.getByRole('link', { name: 'Administração' }).click()
    await expect(admin.getByRole('heading', { name: 'Revisar propostas' })).toBeVisible()
    const pending = admin.getByRole('article').filter({ hasText: group })
    await expect(async () => {
      await admin.getByRole('button', { name: 'Atualizar' }).click()
      await expect(pending).toBeVisible({ timeout: 1_000 })
    }).toPass({ timeout: 45_000, intervals: [800, 1_500, 2_500] })
    await pending.getByRole('button', { name: 'Aprovar', exact: true }).click()
    const approvalResponse = admin.waitForResponse(response =>
      response.request().method() === 'PATCH' && response.url().endsWith('/accept'),
    )
    await pending.getByRole('button', { name: 'Confirmar aprovação' }).click()
    const approval = await approvalResponse
    await expect(admin.getByRole('status')).toContainText('Proposta aprovada.')
    const { token } = await (await admin.request.get('/backend/api/userAccess/session/csrf')).json()
    const duplicate = await admin.request.patch(approval.url(), {
      headers: { Origin: new URL(baseURL).origin, 'X-CSRF': token },
    })
    expect(duplicate.status()).toBe(409)
    await admin.getByRole('button', { name: 'Todas' }).click()
    await expect(pending).toContainText('Aprovada')
  } finally {
    await adminContext.close()
  }

  await expect(async () => {
    await page.getByRole('button', { name: 'Atualizar' }).click()
    await expect(ownProposal.getByRole('link', { name: 'Ver grupo' })).toBeVisible({ timeout: 1_000 })
    await expect(ownProposal).toContainText('Aprovada')
  }).toPass({ timeout: 45_000, intervals: [800, 1_500, 2_500] })
  await page.getByRole('link', { name: 'Grupos', exact: true }).click()
  await page.getByRole('searchbox').fill(group)
  await page.getByRole('link', { name: new RegExp(group) }).click()
  await expect(page.getByRole('heading', { name: group })).toBeVisible()
  await expect(page.getByText('São Paulo, BR')).toBeVisible()
  await page.getByRole('button', { name: 'Sair' }).click()
  await expect(page.getByRole('link', { name: 'Criar minha conta' })).toBeVisible()
})

test('a página inicial funciona em tela estreita', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Boas conversas começam com um encontro.' })).toBeVisible()
  await expect(page.getByRole('img')).toBeVisible()
  await expect.poll(() => page.getByRole('img').evaluate((image: HTMLImageElement) => image.naturalWidth))
    .toBeGreaterThan(0)
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth)
  expect(overflow).toBe(false)
})
