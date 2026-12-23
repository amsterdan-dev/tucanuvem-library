import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { existsSync, lstatSync, readFileSync, readdirSync } from 'node:fs'
import { dirname, resolve, relative } from 'node:path'
import { conferirMontagens, semBlocos } from './montagem.mjs'

const selected = JSON.parse(process.env.TUCANUVEM_LIVROS)
assert(Array.isArray(selected) && selected.length)
const text = path => readFileSync(path,'utf8')
const labs = []
for (const folder of selected) {
  assert(/^(go|csharp|architecture|infrastructure|ai|databases)\/[a-z0-9]+(-[a-z0-9]+)*$/.test(folder))
  const base = 'books/' + folder
  const tree = execFileSync('git',['ls-tree','-r','-z','HEAD','--',base+'/'],{encoding:'utf8'})
  if (!tree) continue // Livro excluído.
  assert(tree.split('\0').filter(Boolean).every(entry => /^100(644|755) blob /.test(entry)), 'Apenas arquivos regulares')
  const meta = JSON.parse(text(base+'/book.json'))
  assert(meta.access === 'public' || meta.access === 'draft', 'Conferir autorização')
  if (meta.access === 'draft') continue
  assert(meta.project?.trim() && meta.name?.trim(), 'Ficha incompleta')
  const locales = ['pt-br','en'].filter(lang => existsSync(base+'/'+lang))
  assert(locales.length, 'Falta edição')
  for (const lang of locales) {
    const dir = base+'/'+lang
    const toc = text(dir+'/Sumário.md')
    const names = readdirSync(dir).filter(file => file.endsWith('.md'))
    assert(names.length >= 2)
    const listed = [...toc.matchAll(/\]\(([^)]+\.md)\)/g)].map(m => decodeURIComponent(m[1]))
    for (const name of names) {
      if (/^\d+[a-z]? .*\.md$/.test(name)) assert(listed.includes(name), 'Falta no sumário · '+name)
      const file = dir+'/'+name
      for (const [,link] of semBlocos(text(file)).matchAll(/\]\(([^)]+)\)/g)) {
        if (/^(https?:|mailto:|#|\/)/i.test(link)) continue
        const target = decodeURIComponent(link.split('#')[0])
        const path = resolve(dirname(file),target)
        const local = relative(process.cwd(), path)
        const match = /^books\/([a-z]+\/[a-z0-9-]+)\/(pt-br|en)\/(?:[^/]+\.md|(?:imagens|arquivos)\/[^/]+)$/.exec(local)
        assert(match, 'Destino fora de uma edição · '+file)
        if (match[1] === folder) assert(existsSync(path), 'Link local inválido · '+file)
        else {
          // O checkout parcial pode não ter o outro livro. Consulte só a árvore e a ficha.
          const entry = execFileSync('git',['ls-tree','HEAD','--',':(literal)'+local],{encoding:'utf8'})
          assert(/^100(644|755) blob /.test(entry), 'Destino ausente · '+file)
          const other = execFileSync('git',['show','HEAD:books/'+match[1]+'/book.json'],{encoding:'utf8'})
          assert.equal(JSON.parse(other).access,'public','Link para rascunho · '+file)
        }
      }
    }
  }
  if (/^(csharp|architecture)\//.test(folder)) {
    assert(lstatSync(base+'/project').isDirectory(), 'Projeto ausente')
    assert(lstatSync(base+'/project/m').mode & 0o111, 'Atalho sem permissão')
    labs.push(folder.split('/')[1])
  }
}
await import('./direitos.mjs')
conferirMontagens(new Set(selected))
execFileSync('python3',['-B','.github/casos/avisos.py'],{stdio:'inherit'})
if (process.argv.includes('--laboratorios')) {
  for (const lab of labs) execFileSync('bash',['../leitor/scripts/projetos.sh',lab],{stdio:'inherit'})
}
