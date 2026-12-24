import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { plan } from './planejar.mjs'
import { deliveryReader, readerRevision } from './revisao-leitor.mjs'

const old = process.cwd()
const temp = mkdtempSync(join(tmpdir(),'acervo-plano-'))
try {
  process.chdir(temp)
  const git = (...args) => execFileSync('git',args,{encoding:'utf8'}).trim()
  git('init','-q')
  function commit(file) {
    if (file.includes('/')) mkdirSync(file.slice(0,file.lastIndexOf('/')),{recursive:true})
    writeFileSync(file,file)
    git('add','--',file)
    git('-c','user.name=Teste','-c','user.email=teste@example.invalid','-c','commit.gpgSign=false','commit','-qm','Teste')
    return git('rev-parse','HEAD')
  }
  const remote = sha => readerRevision((cmd, args) => {
    assert.equal(cmd, 'git')
    assert.deepEqual(args.slice(-2), ['https://github.com/amsterdan-dev/tucanuvem.git', 'refs/heads/main'])
    return sha + '\trefs/heads/main\n'
  })
  const reader = remote('a'.repeat(40))
  assert.equal(reader, 'a'.repeat(40))
  for (const value of ['main', 'a'.repeat(7), '0'.repeat(40), 'f'.repeat(40)+'\nreader=outro']) {
    assert.throws(() => remote(value), /commit válido/)
  }
  assert.throws(() => readerRevision(() => { throw new Error('sem rede') }), /sem rede/)
  assert.throws(() => readerRevision(() => reader + '\trefs/heads/fork\n'), /commit válido/)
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
  const nextReader = remote('c'.repeat(40))
  assert.throws(() => plan(live,nextReader,moved), /Railway/)
  assert.throws(() => plan({...live,reader:nextReader},reader,moved), /Railway/)
  const updated = plan({...live,reader:nextReader,source:next},nextReader,moved)
  assert.equal(updated.reader,nextReader)
  assert.equal(updated.folders,plan({...live,source:next},reader,moved).folders)
  assert.equal(plan({...live,reader:nextReader,source:moved},nextReader,moved).folders, '[]')
  const local = (cmd, args, options) => {
    if (args[0] === 'fetch') {
      assert.equal(args[3], 'https://github.com/amsterdan-dev/tucanuvem.git')
      args[3] = temp
    }
    return execFileSync(cmd, args, options)
  }
  const offline = () => { throw new Error('sem rede') }
  assert.equal(deliveryReader(reader, reader, offline), reader)
  assert.equal(deliveryReader(live.source, docs, local), live.source)
  assert.throws(() => deliveryReader(docs, live.source, local), /Railway/)
  assert.throws(() => deliveryReader(live.source, docs, offline), /Railway/)
  assert.throws(() => deliveryReader('main', docs, offline), /inválida/)
  const site = commit('src/site.ts')
  const tests = commit('tests/novo.test.mjs')
  const skill = commit('.agents/skills/exemplo/SKILL.md')
  const readme = commit('README.md')
  assert.equal(deliveryReader(site, tests, local), site)
  assert.equal(deliveryReader(site, skill, local), site)
  assert.equal(deliveryReader(site, readme, local), site)
  assert.throws(() => deliveryReader(moved, skill, local), /Railway/)
  git('mv','src/site.ts','docs/site.ts')
  const renamed = commit('docs/renomeado.md')
  assert.throws(() => deliveryReader(site, renamed, local), /Railway/)
  assert.throws(() => deliveryReader(renamed, commit('public/texto.md'), local), /Railway/)
  console.log('Plano incremental conferido')
} finally {
  process.chdir(old)
  rmSync(temp,{recursive:true,force:true})
}
