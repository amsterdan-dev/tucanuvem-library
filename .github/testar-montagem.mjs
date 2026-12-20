import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { montar, semBlocos } from './montagem.mjs'

const fonte = (nome, trecho = 'echo certo', tipo = 'Arquivo', fim = '') =>
  '### ' + tipo + ' `' + nome + '`' + fim + '\n\n```sh\n' + trecho + '\n```\n'
const tentativa = texto => montar('cofre', [['Montagem A - Teste.md', texto]])
const resumo = s => createHash('sha256').update(s).digest('hex')
const texto = fonte('m', 'echo certo', 'Executável') + fonte('pasta/a', 'a', 'Arquivo', ' · sem quebra final')
assert.deepEqual(tentativa(texto).get('m'), { executavel: true, resumo: resumo('echo certo\n') })
assert.deepEqual(tentativa(texto).get('pasta/a'), { executavel: false, resumo: resumo('a') })
for (const caminho of ['/m', '..', 'a/../m', 'a//m', 'a\\b']) {
  assert.throws(() => tentativa(fonte(caminho)), assert.AssertionError)
}
assert.throws(() => tentativa(texto + fonte('m')), /arquivo repetido/)
assert.throws(() => montar('acervo', [['01 - Aula.md', '']]), /bloco csharp/)
const falso = '````text\n' + fonte('exemplo') + '````\n'
assert.equal(tentativa(falso).size, 0)
assert.equal(semBlocos(falso + 'Referência').trim(), 'Referência')
assert.equal(tentativa('### Arquivo `README.md`\n\n' + falso).get('README.md').resumo, resumo(fonte('exemplo')))
console.log('Controles de montagem e cercas aninhadas conferidos')
