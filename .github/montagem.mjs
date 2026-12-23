// A etapa de leitura só recebe o texto. Nunca executamos comandos vindos das páginas.
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { createHash } from 'node:crypto'
import { existsSync, lstatSync, readFileSync, readdirSync } from 'node:fs'
import { join } from 'node:path'

const csharp = 'acervo central condominio conector esteira galeria legado placar razao viagem'.split(' ')
const volumes = [...csharp, 'doca', 'rastro', 'cofre', 'frota', 'patio', 'travessa']
const partesFrota = [
  ['01', 'csharp', 'Program.cs'], ['02', 'yaml', 'compose.yaml'],
  ['03', 'yaml', 'k8s/isolado.yaml'], ['04', 'yaml', 'k8s/linha.yaml'],
  ['05', 'yaml', 'k8s/placa.yaml'], ['07', 'yaml', 'k8s/config.yaml'],
  ['12', 'shell', 'trafego'], ['13', 'shell', 'entrega']
]
const sha = dados => createHash('sha256').update(dados).digest('hex')
const ler = caminho => readFileSync(caminho, 'utf8')
const cercas = /^(\x60{3,})([^\n]*)\n([^]*?)^\1[ \t]*$/gm
export const semBlocos = texto => texto.replace(cercas, '')

export function montar(livro, paginas) {
  const saida = new Map()
  function adicionar(nome, resumo, executavel = false) {
    assert(nome.split('/').every(p => /^[a-zA-Z0-9._-]+$/.test(p) && p !== '..' && p !== '.'), nome)
    assert(!saida.has(nome), livro + ' · arquivo repetido ' + nome)
    saida.set(nome, { resumo, executavel })
  }
  for (const [pagina, texto] of paginas) {
    const numero = /^(\d\d) /.exec(pagina)?.[1]
    const blocos = [...texto.matchAll(cercas)]
    function trechoUnico(linguagem, nome) {
      const itens = blocos.filter(m => m[2] === linguagem)
      assert.equal(itens.length, 1, pagina + ' · bloco ' + linguagem)
      adicionar(nome, sha(itens[0][3]))
    }
    if (numero && csharp.includes(livro)) trechoUnico('csharp', 'aulas/' + numero + '.cs')
    if (numero && livro === 'frota') {
      trechoUnico('sh', 'aulas/' + numero)
      for (const [n, idioma, nome] of partesFrota) if (n === numero) trechoUnico(idioma, nome)
    }
    for (const bloco of blocos) {
      const antes = texto.slice(0, bloco.index)
      const rotulo = /(?:^|\n)### (Arquivo|Executável) \x60([^\x60\n]+)\x60( · sem quebra final)?\n\n$/.exec(antes)
      if (rotulo) adicionar(rotulo[2], sha(rotulo[3] ? bloco[3].slice(0, -1) : bloco[3]), rotulo[1] === 'Executável')
    }
    if (['patio', 'travessa'].includes(livro) && pagina.startsWith('Montagem B ')) {
      // A trava é gerada pelo aluno. A checagem offline usa só a impressão publicada.
      const resumo = /Compare a primeira coluna com \x60([0-9a-f]{64})\x60/.exec(texto)?.[1]
      assert(resumo && texto.includes('npm install --package-lock-only') &&
        texto.includes('--before=') && texto.includes('sha256sum package-lock.json'), pagina)
      adicionar('web/package-lock.json', resumo)
    }
  }
  return saida
}

function comparar(livro, base, tentativa) {
  const pacote = join(base, 'pt-br/arquivos', livro + '.tar.gz')
  const lista = execFileSync('tar', ['-tzf', pacote], { encoding: 'utf8' })
    .trimEnd().split('\n').filter(p => !p.endsWith('/'))
    .map(p => p.startsWith(livro + '/') ? p.slice(livro.length + 1) : p)
  assert.deepEqual([...tentativa.keys()].sort(), lista.sort(), 'Montagem incompleta · ' + livro)
  if (['doca', 'rastro'].includes(livro)) {
    // A referência e as fontes reproduzidas na página precisam bater com o anexo distribuído.
    for (const [nome, item] of tentativa) {
      const parte = execFileSync('tar', ['-xOzf', pacote, livro + '/' + nome])
      assert.equal(sha(parte), item.resumo, 'Anexo diferente · ' + livro + '/' + nome)
    }
  }
  // Cada laboratório também confere os bytes do pacote contra a referência.
  for (const [nome, item] of tentativa) {
    const arquivo = join(base, 'project', nome)
    const info = lstatSync(arquivo)
    assert(info.isFile(), arquivo)
    assert.equal(item.resumo, sha(readFileSync(arquivo)), 'Fonte diferente · ' + arquivo)
    assert.equal(item.executavel, Boolean(info.mode & 0o111), 'Permissão · ' + arquivo)
  }
}

export function conferirMontagens(filtro) {
  const escolhidos = volumes.filter(nome => !filtro || filtro.has('csharp/' + nome))
  let arquivos = 0
  for (const livro of escolhidos) {
    const base = join('books/csharp', livro)
    if (filtro && (!existsSync(base) || JSON.parse(ler(join(base,'book.json'))).access !== 'public')) continue
    const dir = join(base, 'pt-br')
    const paginas = readdirSync(dir).filter(p => p.endsWith('.md')).map(p => [p, ler(join(dir, p))])
    const tentativa = montar(livro, paginas)
    comparar(livro, base, tentativa)
    arquivos += tentativa.size
  }
  console.log(escolhidos.length, 'montagens pelo texto,', arquivos, 'arquivos conferidos')
}
