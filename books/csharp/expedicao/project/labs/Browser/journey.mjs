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
} finally {
  await browser.close()
}
