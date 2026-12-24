import { execFileSync } from 'node:child_process'
import { appendFileSync } from 'node:fs'
import { deliveryReader } from './revisao-leitor.mjs'

// Última instalação feita pelo Console. Uma nova instalação manual exige um
// par confirmado, nunca HEAD^, o commit do push anterior ou uma base estimada.
const manual = new Map([
  ['96d2d272297d91226438147940d619bd4cd5cd2f233f44cf0829e4261b10efa0', '563bf8e15f910067245d2fde00baf33eadc2ac69'],
])
const git = (...args) => execFileSync('git', args, {encoding:'utf8', maxBuffer:8 * 1024 * 1024})
export function plan(state, reader, head) {
  const {active, source} = state
  const since = source ?? manual.get(active)
  if (!/^[a-f0-9]{64}$/.test(active) || ![since, head, reader].every(s => /^[a-f0-9]{40}$/.test(s)) ||
      git('rev-parse','HEAD').trim() !== head) throw new Error('Confira a base e a revisão do leitor')
  if (reader !== state.reader) {
    throw new Error('A Railway ainda não confirmou a main do leitor. Confira o deploy e repita a entrega após a conclusão.')
  }
  if (!git('rev-parse','--is-shallow-repository').startsWith('false')) {
    git('fetch','--filter=blob:none','--depth=1','--no-tags','origin',since)
  }
  const names = git('diff','--no-renames','--no-ext-diff','--name-only','-z',since,head,'--','books/').split('\0').filter(Boolean)
  const folders = new Set()
  for (const file of names) {
    const match = /^books\/((?:go|csharp|architecture|infrastructure|ai|databases)\/[a-z0-9]+(?:-[a-z0-9]+)*)\//.exec(file)
    if (!match) throw new Error('Alteração fora de uma pasta de livro conhecida')
    folders.add(match[1])
  }
  return {base:active, previous:source ?? '', reader, folders:JSON.stringify([...folders].sort())}
}

if (import.meta.main) {
  const live = await fetch('https://tucanuvem.up.railway.app/_acervo', {redirect:'error', signal:AbortSignal.timeout(15000)})
  if (!live.ok) throw new Error('Não foi possível consultar a edição ativa')
  const state = await live.json()
  const result = plan(state, deliveryReader(state.reader), process.env.GITHUB_SHA)
  console.log('Leitor confirmado no GitHub e na Railway', result.reader)
  for (const [key,value] of Object.entries(result)) appendFileSync(process.env.GITHUB_OUTPUT,key+'='+value+'\n')
  console.log('Livros desde a última ativação',result.folders)
}
