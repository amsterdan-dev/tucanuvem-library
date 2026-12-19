import {readFileSync as ler,readdirSync as listar,statSync as stat} from 'node:fs'
import {execFileSync as executar} from 'node:child_process'
import assert from 'node:assert/strict'
const pacote='/texto/arquivos/patio.tar.gz'
const nomes=executar('tar',['-tzf',pacote],{encoding:'utf8'}).trim().split('\n')
const arquivos=nomes.filter(n=>!n.endsWith('/'))
for(const n of nomes) {
  assert.match(n,/^patio\/[.A-Za-z0-9_/-]*$/)
  assert.ok(!n.includes('..') && !/\/(\.segredos|\.estado|node_modules|\.env|\.git)(\/|$)/.test(n))
}
const previstos=(dir='')=>listar(dir||'.',{withFileTypes:true}).flatMap(item=>{
  const path=dir+item.name
  if(['scripts/validar.mjs','scripts/testar-entrega','compose.editorial.yaml','.estado','caderno'].includes(path))return []
  if(['.pacotes','bin','obj','node_modules','.output','.tanstack','routeTree.gen.ts'].includes(item.name))return []
  return item.isDirectory()?previstos(path+'/'):['patio/'+path]
})
assert.deepEqual(arquivos.slice().sort(),previstos().sort())
for(const nome of arquivos){
  const local=nome.slice(6)
  assert.ok(stat(local).isFile())
  assert.deepEqual(executar('tar',['-xOzf',pacote,nome]),ler(local),local)
}
const paginas=listar('/texto').filter(n=>/^\d\d - .*\.md$/.test(n)).sort()
assert.equal(paginas.length,11)
const sumario=ler('/texto/Sumário.md','utf8')
for(const [i,p] of paginas.entries()){
  const s=ler('/texto/'+p,'utf8')
  assert.ok(sumario.includes(encodeURIComponent(p)))
  assert.ok(s.includes('arquivos/patio.tar.gz') && s.includes('Sum%C3%A1rio.md'))
  const nome='desenho-'+String(i+1).padStart(2,'0')
  const img=ler('/texto/imagens/'+nome+'.png')
  assert.ok(img.length>512 && img.toString('hex',0,8)==='89504e470d0a1a0a')
  assert.ok(arquivos.includes('patio/diagramas/'+nome+'.mmd'))

  assert.ok(s.includes('https://') && s.includes('](imagens/'+nome+'.png)') && s.includes('## Sua vez') && s.includes('### Depois da tentativa'))
  assert.ok(s.includes('18/12/2026'))
  assert.equal((s.match(/^```/gm)||[]).length%2,0)
  console.log(i+1,p,s.split(/\s+/).length,'palavras com comandos')
}
console.log(arquivos.length,'arquivos iguais à referência')
