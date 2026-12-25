// A CI lê. --propor só imprime um candidato, que ainda exige revisão das origens.
import { semBlocos } from './montagem.mjs'
import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { existsSync, lstatSync, readdirSync, readFileSync } from 'node:fs'
import { join } from 'node:path'

const texto = f => readFileSync(f, 'utf8')
const json = f => JSON.parse(texto(f))
const pastas = dir => readdirSync(dir, { withFileTypes: true }).filter(e => e.isDirectory()).map(e => e.name).sort()
const digest = path => createHash('sha256').update(readFileSync(path)).digest('hex')
const covers = json('docs/capas/colecao.json')
const estudos = {
  'eshop-on-web': '.NET Foundation and Contributors',
  mymeetings: '2019 Kamil Grzybek',
}
const imagens = json('docs/direitos/encontros.json')
const capturas = new Map([
  ['books/csharp/resma/pt-br/imagens/mesa-resma.png', 'project/src/Resma.Web/Pages/Mesa.cshtml'],
])
const site = 'https://tucanuvem.up.railway.app'
const codigo = texto('docs/direitos/codigo-mit.txt')
assert(codigo.includes('Copyright (c) 2026 Amsterdan Vasconcelos (Tucanuvem)'))
assert(codigo.includes(site + '/termos'), 'Conferir o endereço dos termos na licença')
const filtro = process.env.TUCANUVEM_LIVROS && new Set(JSON.parse(process.env.TUCANUVEM_LIVROS))
const incluir = dir => !filtro || filtro.has(dir.split('/').slice(1,3).join('/'))
const inventario = {}
const total = { edicoes: 0, paginas: 0, recursos: 0 }
for (const categoria of pastas('books')) {
  for (const pasta of pastas(join('books', categoria))) {
    const base = join('books', categoria, pasta)
    if (!incluir(base)) continue
    const livro = json(join(base, 'book.json'))
    if (livro.access !== 'public') continue
    const titular = estudos[pasta]
    for (const lingua of pastas(base).filter(p => p !== 'project')) {
      const dir = join(base, lingua)
      const paginas = readdirSync(dir).filter(f => f.endsWith('.md')).sort()
      const sumario = texto(join(dir, 'Sumário.md'))
      assert(sumario.split('\n').includes('- **Autora:** Tucanuvem') && sumario.includes('**Como esta edição foi feita.**')
        && sumario.includes('publicação independente'), 'Revisar o expediente de ' + dir)
      assert(sumario.includes('https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br')
        && sumario.includes('](' + site + '/codigo-mit.txt)')
        && sumario.includes('](' + site + '/termos)')
        && sumario.includes('ilustrações próprias têm direitos reservados'), 'Licenças de ' + dir)
      assert.equal(texto(join(base, 'project/LICENSE-CODE.txt')), codigo, 'Licença do código em ' + base)
      if (titular) {
        const licenca = texto(join(base, 'project/LICENSE'))
        const normal = text => text.replace(/^> ?/gm, '').replace(/\s+/g, ' ').trim()
        assert(licenca.includes(titular) && normal(sumario).includes(normal(licenca)), 'Licença no sumário de ' + dir)
        assert(sumario.includes('AVISO-MIT.txt'), 'Explicar o aviso nos anexos de ' + dir)
      }
      const dominios = new Set()
      for (const f of paginas) {
        const body = semBlocos(texto(join(dir, f)))
        assert(!/!\[[^\]]*\]\(\s*<?(?:https?:|\/\/|data:)/i.test(body), 'Confirmar a origem da imagem em ' + f)
        for (const m of body.matchAll(/\]\(<?(https?:\/\/[^\s)>]+)/gi)) dominios.add(new URL(m[1]).hostname)
      }
      const recursos = {}
      for (const tipo of ['imagens', 'arquivos']) {
        const raiz = join(dir, tipo)
        if (!existsSync(raiz)) continue
        for (const file of readdirSync(raiz, { recursive: true }).sort()) {
          const local = join(raiz, file)
          const info = lstatSync(local)
          if (info.isDirectory()) continue
          assert(info.isFile(), 'Recurso deve ser arquivo regular em ' + local)
          const relative = tipo + '/' + file
          let origem
          if (tipo === 'arquivos') {
            origem = titular ? 'Estudo com aviso MIT' : 'Projeto da edição'
          } else if (file === 'capa.webp') {
            assert.equal(covers[pasta]?.projeto, livro.project)
            origem = 'Capa · ' + covers[pasta].animal
          } else {
            const fonte = file.replace(/\.png$/, '.mmd')
            const mmd = ['project/diagramas/', 'project/docs/diagramas/'].map(p => p + fonte)
              .find(p => fonte.endsWith('.mmd') && existsSync(join(base, p)))
            const tela = capturas.get(local)
            if (tela) assert(existsSync(join(base, tela)), 'Página de origem ausente em ' + local)
            origem = mmd || (tela && 'Captura própria · ' + tela) || (pasta === 'mymeetings' && imagens[file])
          }
          assert(origem, 'Documentar a origem de ' + local)
          recursos[relative] = { origem, sha256: digest(local) }
          total.recursos++
        }
      }
      assert(recursos['imagens/capa.webp'], 'Capa ausente em ' + dir)
      inventario[dir] = { projeto: livro.project, paginas: paginas.length, referencias: [...dominios].sort(), recursos }
      total.edicoes++
      total.paginas += paginas.length
    }
  }
}
if (process.argv.includes('--propor')) {
  console.log(JSON.stringify(inventario, null, 2))
} else {
  const esperado = json('docs/direitos/inventario.json')
  assert.deepEqual(Object.keys(esperado).filter(incluir), Object.keys(inventario), 'Conferir a lista de edições públicas')
  for (const dir in inventario) {
    assert.deepEqual(inventario[dir], esperado[dir], 'Revisar fontes, imagens e pacotes de ' + dir)
  }
  console.log('Inventário conferido', total)
}
