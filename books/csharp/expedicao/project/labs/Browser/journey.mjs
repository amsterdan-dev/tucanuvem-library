import { chromium } from 'playwright-core'
import { randomUUID } from 'node:crypto'
import assert from 'node:assert/strict'

const browser = await chromium.launch({ executablePath: '/usr/bin/chromium' })
try {
  const page = await browser.newPage({ viewport: { width: 360, height: 740 } })
  page.setDefaultTimeout(7000)
  await page.goto('http://api:8080/balcao')
  const shipment = randomUUID()
  await page.getByLabel('Remessa').fill(shipment)
  async function send(grams, code) {
    await page.getByLabel('Gramas').fill(String(grams))
    const pending = page.waitForResponse(r =>
      r.request().method() === 'POST' && r.url().endsWith('/etiquetas'))
    await page.getByRole('button', { name: 'Emitir' }).click()
    const response = await pending
    assert.equal(response.status(), code)
    assert.deepEqual(response.request().postDataJSON(), { shipment, grams })
    const body = await response.json()
    if (code === 200) {
      assert.equal(body.shipment, shipment)
      assert.equal(body.grams, grams)
    } else {
      assert.equal(body.status, 409)
    }
    const expected = code === 409 ? 'Confira o peso da remessa'
      : 'Etiqueta #' + body.number + ' · ' + grams + ' g'
    await page.getByRole('status').getByText(expected, { exact: true }).waitFor()
    return body.number
  }
  const first = await send(501, 200)
  assert.ok(Number.isInteger(first) && first > 0)
  assert.equal(await send(501, 200), first)
  await send(502, 409)
  assert.equal(await send(501, 200), first)
  console.log('OK — emissão, repetição e conflito no navegador')

  const grams = page.getByLabel('Gramas')
  const parcel = page.getByLabel('Remessa')
  const button = page.getByRole('button', { name: 'Emitir' })
  const status = page.getByRole('status')
  const next = randomUUID()
  await parcel.fill(next)
  assert.equal(await status.textContent(), '')
  await grams.fill('760')
  const release = Promise.withResolvers()
  await page.route('**/etiquetas', async route => {
    await release.promise
    await route.abort()
  }, { times: 1 })
  const sending = page.waitForRequest('**/etiquetas')
  await button.click()
  assert.deepEqual((await sending).postDataJSON(), { shipment: next, grams: 760 })
  try {
    assert.equal(await status.textContent(), 'Enviando')
    for (const input of [parcel, grams, button]) assert.ok(await input.isDisabled())
    await page.keyboard.type('9')
    assert.equal(await grams.inputValue(), '760')
  } finally {
    release.resolve()
  }
  await status.getByText('Sem confirmação. Preserve a remessa.', { exact: true }).waitFor()
  for (const input of [parcel, grams, button]) assert.ok(await input.isEnabled())
  assert.equal(await parcel.inputValue(), next)
  assert.equal(await grams.inputValue(), '760')
  for (const wrong of [
    { shipment, grams: 760, number: 8 },
    { shipment: next, grams: 806, number: 8 },
    { shipment: next, grams: 760, number: 0 },
    { shipment: next, grams: 760, number: 1.5 }
  ]) {
    await page.route('**/etiquetas', route => route.fulfill({ json: wrong }), { times: 1 })
    const pending = page.waitForResponse('**/etiquetas')
    await button.click()
    assert.equal((await pending).status(), 200)
    await status.getByText('Sem confirmação. Preserve a remessa.', { exact: true }).waitFor()
    assert.equal(await parcel.inputValue(), next)
    assert.equal(await grams.inputValue(), '760')
  }
  console.log('OK — quatro recibos incoerentes recusados')
  await parcel.fill(next.toUpperCase())
  const retry = page.waitForResponse('**/etiquetas')
  await button.click()
  const result = await retry
  assert.equal(result.status(), 200)
  const label = await result.json()
  assert.equal(label.shipment, next)
  assert.equal(label.grams, 760)
  assert.ok(Number.isInteger(label.number) && label.number > 0)
  await status.getByText('Etiqueta #' + label.number + ' · 760 g', { exact: true }).waitFor()
  console.log('OK — campos protegidos durante o envio e recuperados após a falha')
} finally {
  await browser.close()
}
