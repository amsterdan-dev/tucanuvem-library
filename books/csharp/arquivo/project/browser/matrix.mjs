import assert from 'node:assert/strict'
import { launch, login } from './login.mjs'

let step = 'abrir navegador'
async function request(token, path, expected, data) {
  const r = await fetch('https://api:8443/api/documentos' + path, {
    method: data ? 'POST' : 'GET',
    headers: { Authorization: 'Bearer ' + token, 'Content-Type': 'application/json' },
    body: data ? JSON.stringify(data) : undefined,
    redirect: 'error', signal: AbortSignal.timeout(8000)
  })
  if (r.status !== expected) {
    console.error('Status esperado', expected, 'recebido', r.status)
    throw new Error()
  }
  if (expected === 200) return await r.json()
  assert.equal(await r.text(), '')
}

let browser
try {
  browser = await launch()
  const access = {}
  const school = { id: 1, title: 'Ata da escola' }
  const shop = { id: 2, title: 'Folha da oficina' }
  for (const [name, rows] of Object.entries({
    ana: [school], leo: [], rui: [school], bia: [shop]
  })) {
    step = 'entrada de ' + name
    const { access: token, identity } = await login(browser, name)
    access[name] = token
    step = 'destinatário de ' + name
    await request(identity, '', 401)
    step = 'visibilidade de ' + name
    for (const path of ['', '/exportar'])
      assert.deepEqual(await request(token, path, 200), rows)
    for (const doc of [school, shop]) {
      if (rows.includes(doc)) assert.deepEqual(await request(token, '/' + doc.id, 200), doc)
      else await request(token, '/' + doc.id, 404)
    }
    console.log('OK — lista, leitura e exportação de', name)
  }
  const edit = '/1/titulo'
  const share = '/1/convite'
  step = 'fronteira entre organizações'
  await request(access.bia, edit, 404, { title: 'Indevido' })
  assert.deepEqual(await request(access.ana, '/1', 200), school)
  step = 'convite'
  await request(access.ana, share, 204, { guest: 'leo' })
  step = 'formulário incompleto'
  await request(access.ana, share, 400, {})
  step = 'leitura com convite'
  assert.deepEqual(await request(access.leo, '', 200), [school])
  assert.deepEqual(await request(access.leo, '/1', 200), school)
  assert.deepEqual(await request(access.leo, '/exportar', 200), [])
  step = 'edição com convite'
  await request(access.leo, edit, 204, { title: 'Revisada' })
  assert.deepEqual(await request(access.ana, '/1', 200), { id: 1, title: 'Revisada' })
  assert.deepEqual(await request(access.leo, '/1', 200), { id: 1, title: 'Revisada' })
  step = 'revogação'
  await request(access.rui, share, 204, { guest: null })
  assert.deepEqual(await request(access.ana, '/1', 200), { id: 1, title: 'Revisada' })
  step = 'tentativa tardia'
  await request(access.leo, edit, 404, { title: 'Tardia' })
  await request(access.leo, '/1', 404)
  assert.deepEqual(await request(access.leo, '', 200), [])
  assert.deepEqual(await request(access.ana, '/1', 200), { id: 1, title: 'Revisada' })
  console.log('OK — concessão e revogação com o mesmo token')
} catch (error) {
  console.error('Falha na etapa', step, error.name, error.code ?? '')
  process.exitCode = 1
} finally {
  await browser?.close()
}
