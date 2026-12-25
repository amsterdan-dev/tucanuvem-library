import './direitos.mjs'
import './testar-montagem.mjs'
import { conferirMontagens, semBlocos } from './montagem.mjs'
// Auditoria offline do acervo, incluindo o que a indexação pública não lê.
import assert from 'node:assert/strict'
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs'
import { dirname, resolve } from 'node:path'

const ler = p => readFileSync(p, 'utf8')
const normal = s => s.toLowerCase().normalize('NFD').replace(/\p{Mark}/gu, '').replace(/[^a-z0-9]/g, '')
const identidade = new Set()
function links(file) {
  for (const [, raw] of semBlocos(ler(file)).matchAll(/\]\(([^)]+)\)/g)) {
    if (/^https?:/.test(raw)) continue
    const [alvo, ancora] = decodeURIComponent(raw).split('#')
    const destino = alvo ? resolve(dirname(file), alvo) : file
    assert(existsSync(destino), file + ' · destino ausente ' + raw)
    if (ancora) {
      const titulos = [...ler(destino).matchAll(/^#+ +(.+)$/gm)].map(m => m[1].toLowerCase()
        .replace(/[^\p{L}\p{N} _-]/gu, '').replaceAll(' ', '-'))
      assert(titulos.includes(ancora), file + ' · âncora ' + raw)
    }
  }
}
for (const file of [
  'EDITORIAL.md',
  'docs/direitos/README.md',
  'docs/direitos/marca.md',
  ...['plano', 'memoria', 'exemplos', 'ensaios', 'auditoria-32/README', 'modernidade/README', 'plano-fluxo-de-engenharia', 'fluxo-de-engenharia', 'engenharia/pull-request-modelo', 'engenharia/adr-modelo', 'engenharia/glossario-modelo'].map(p => 'docs/metodologia/' + p + '.md'),
])
  links(file)

const rulesetModelo = JSON.parse(ler('docs/metodologia/engenharia/ruleset-main.json'))
assert.equal(rulesetModelo.enforcement, 'active', 'ruleset-main.json deve estar ativo')
assert(Array.isArray(rulesetModelo.bypass_actors), 'ruleset-main.json deve declarar bypass_actors')
assert(existsSync('docs/metodologia/engenharia/ci-laboratorio.yml'), 'falta ci-laboratorio.yml')

const skills = 'book plan research writing naming project cover review audit modernidade engineering publish'.split(' ')
for (const nome of skills) {
  const id = 'tucanuvem-' + nome
  const file = '.agents/skills/' + id + '/SKILL.md'
  assert(ler(file).startsWith('---\nname: ' + id + '\ndescription: ') &&
    /\ndescription: .{35,}\n---\n/.test(ler(file)), 'skill ' + id)
  links(file)
}
const pastas = ['csharp', 'architecture'].flatMap(categoria => {
  const raiz = 'books/' + categoria
  if (!existsSync(raiz)) return []
  return readdirSync(raiz, {withFileTypes:true}).filter(p => p.isDirectory())
    .map(p => ({name:p.name, base:raiz + '/' + p.name}))
})
assert.equal(new Set(pastas.map(p => p.name)).size, pastas.length, 'Pasta repetida entre categorias')
for (const pasta of pastas) {
  const base = pasta.base
  const livro = JSON.parse(ler(base + '/book.json'))
  assert(['draft','public'].includes(livro.access) && livro.project?.trim(), 'ficha ' + base)
  const id = normal([livro.name, livro.edition, livro.publication].join(' '))
  assert(id && !identidade.has(id), 'identidade ' + base)
  identidade.add(id)
  const projeto = base + '/project/'
  assert(!existsSync(base + '/.git') && !existsSync(projeto + '.git'), 'Git aninhado em ' + base)
  for (const file of ['README.md','m']) assert(existsSync(projeto + file), 'projeto ' + projeto + file)
  assert(statSync(projeto + 'm').mode & 0o111, 'permissão do atalho ' + base)
  if (!['eshop-on-web','mymeetings'].includes(pasta.name))
    assert(['compose.yaml','compose.editorial.yaml'].some(f => existsSync(projeto + f)), 'Docker ' + base)
  const mapaEngenharia = projeto + 'docs/mapa-de-engenharia.md'
  if (existsSync(mapaEngenharia)) {
    links(mapaEngenharia)
    const textoMapa = ler(mapaEngenharia)
    for (const coluna of ['Etapa', 'Estado de partida', 'Defeito controlado', 'Recuperação', 'Marco', 'Origem da evidência'])
      assert(textoMapa.includes(coluna), 'mapa de engenharia incompleto em ' + mapaEngenharia + ' · falta ' + coluna)
  }

  const idioma = base + '/pt-br/'
  const indice = ler(idioma + 'Sumário.md')
  const arquivos = readdirSync(idioma).filter(n => /^\d+[a-z]? .*\.md$/.test(n)).sort()
  assert(arquivos.length, 'capítulos ' + base)
  const ordem = [...indice.matchAll(/\]\(([^)]+\.md)\)/g)].map(m=>decodeURIComponent(m[1]))
  for (const nome of arquivos) assert(ordem.includes(nome), 'sumário ' + base + '/' + nome)
  const montagem = readdirSync(idioma).filter(n => /^Montagem [A-Z] - .+\.md$/.test(n)).sort()
  if (montagem.length) {
    assert.deepEqual([...new Set(ordem)], [...arquivos, ...montagem], 'ordem da montagem ' + base)
    for (const pagina of ['Sumário.md', ...ordem]) links(idioma + pagina)
  }
  if (base.startsWith('books/architecture/')) {
    assert(indice.startsWith('# ' + livro.name + '\n\n- **Autora:** Tucanuvem\n'), 'assinatura ' + base)
    assert.deepEqual([...new Set(ordem)], [...arquivos, ...montagem], 'ordem ' + base)
    for (const pagina of ['Sumário.md', ...ordem]) links(idioma + pagina)
  }
  if (pasta.name === 'cofre') {
    assert(indice.startsWith('# ' + livro.name + '\n\n- **Autora:** Tucanuvem\n'), 'assinatura Cofre')
    assert.deepEqual(ordem, [...arquivos, ...montagem], 'ordem Cofre')
    assert.equal(arquivos.length, readdirSync(projeto + 'aulas').length, 'etapas Cofre')
    for (const nome of arquivos) {
      const passo = nome.slice(0,2)
      const texto = ler(idioma + nome)
      const chamadas = [...texto.matchAll(/\.\/m (?:aula|erro) (\d+)/g)].map(m => m[1])
      assert(texto.includes('./m aula ' + passo) && chamadas.every(n => n === passo) &&
        texto.includes('docker compose run --rm -T dev bash montar ' + passo + ' aula') &&
        existsSync(projeto + 'aulas/' + passo + '/Program.cs'), 'etapa ' + passo)
    }
  }
}
console.log(identidade.size, 'livros com projeto e sumário,', skills.length, 'skills e manual conferidos')
conferirMontagens()
