import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { plan } from './planejar.mjs'

const old = process.cwd()
const temp = mkdtempSync(join(tmpdir(),'acervo-plano-'))
try {
  process.chdir(temp)
  const git = (...args) => execFileSync('git',args,{encoding:'utf8'}).trim()
  git('init','-q')
  function commit(file) {
    mkdirSync(file.slice(0,file.lastIndexOf('/')),{recursive:true})
    writeFileSync(file,file)
    git('add','--',file)
    git('-c','user.name=Teste','-c','user.email=teste@example.invalid','-c','commit.gpgSign=false','commit','-qm','Teste')
    return git('rev-parse','HEAD')
  }
  const reader = 'a'.repeat(40)
  const live = {reader, active:'b'.repeat(64),source:commit('books/csharp/a/book.json')}
  const docs = commit('docs/ajuda.md')
  assert.equal(plan(live,reader,docs).folders,'[]')
  const failed = commit('books/csharp/a/pt-br/Página.md')
  assert.equal(plan(live,reader,failed).folders,'["csharp/a"]')
  const next = commit('books/architecture/b/project/m')
  assert.equal(plan(live,reader,next).folders,'["architecture/b","csharp/a"]')
  git('mv','books/csharp/a','books/csharp/c')
  const moved = commit('docs/outro.md')
  assert.equal(plan({...live,source:next},reader,moved).folders,'["csharp/a","csharp/c"]')
  assert.throws(() => plan({...live,source:null},reader,moved))
  assert.throws(() => plan(live,'c'.repeat(40),moved))
  console.log('Plano incremental conferido')
} finally {
  process.chdir(old)
  rmSync(temp,{recursive:true,force:true})
}
