import { randomUUID } from 'node:crypto'
import { createRequire } from 'node:module'
import { readFileSync } from 'node:fs'
import assert from 'node:assert/strict'
const { chromium } = createRequire(import.meta.url)('playwright')
const browser = await chromium.launch({args:['--no-sandbox']})
try {
  const page = await browser.newPage({viewport:{width:390,height:844},
    httpCredentials:{username:'operador',password:readFileSync('/lab/chave','utf8').trim()}})
  for (const [porta,prefixo] of [[18081,'Lixar base'],[18082,'Caneca âmbar']]) {
    const resp = await page.goto('http://127.0.0.1:'+porta+'/')
    if (process.argv[2]==='falha' && porta===18081) {
      assert.ok(resp.status()>=500 || (await page.innerText('body')).includes('indisponível'))
      console.log('A no navegador',resp.status())
      continue
    }
    assert.equal(resp.status(),200)
    await page.getByRole('button',{name:'Adicionar'}).waitFor()
    await page.waitForLoadState('networkidle')
    const nome = prefixo + " " + randomUUID()
    await page.getByLabel('Nome').fill(nome)
    await page.getByLabel('Categoria').fill('Ateliê')
    const result = page.waitForResponse(r=>r.url().endsWith('/api/itens') && r.request().method()==='POST')
    await page.getByRole('button').click()
    const resposta = await result
    assert.equal(resposta.status(),201)
    const item = page.getByText(nome,{exact:true})
    await item.waitFor()
    assert.equal(await item.count(),1)
    const consulta = await page.request.get('http://127.0.0.1:'+porta+'/api/itens')
    assert.equal(consulta.status(),200)
    assert.equal((await consulta.json()).itens.filter(x=>x.nome===nome).length,1)
    console.log(porta,'registrado via navegador')
  }
} finally { await browser.close() }
