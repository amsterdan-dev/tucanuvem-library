// Dentro de docs/capas/Dockerfile. O padrão é conferir com o acervo somente para leitura.
const fs = require('node:fs')
const assert = require('node:assert/strict')
const { createHash } = require('node:crypto')
const { chromium } = require('playwright')
const registro = 'docs/capas/colecao.json'
const inventario = 'docs/titulos-e-capas.md'
const raiz = 'books/csharp'
const ler = caminho => fs.readFileSync(caminho, 'utf8')
const livros = JSON.parse(ler(registro))
const [modo = 'conferir', ...importar] = process.argv.slice(2)
const gerar = modo === 'gerar'
const cor = /^#[0-9A-F]{6}$/
const chave = s => s.normalize('NFD').replace(/\p{Mark}/gu, '').toLowerCase().replace(/[^a-z0-9]/g, '')

function reservar(mapa, valor, pasta, tipo) {
  const outra = mapa.get(valor)
  assert(!outra, tipo + ' repetido em ' + pasta + ' e ' + outra)
  mapa.set(valor, pasta)
}

function validar() {
  assert(gerar || modo === 'conferir', 'Use gerar ou conferir')
  assert(importar.every(p => gerar && Object.hasOwn(livros, p)), 'Confira as pastas para importação')
  assert.deepEqual(Object.keys(livros).sort(), fs.readdirSync(raiz, { withFileTypes: true })
    .filter(d => d.isDirectory()).map(d => d.name).sort(), 'Atualize o registro de capas')
  const titulos = new Map(), projetos = new Map(), animais = new Map(), paletas = new Map(), fundos = new Map()
  for (const [pasta, livro] of Object.entries(livros)) {
    const { projeto, titulo, situacao, animal, paleta, fundo, amostra, reservadas = [] } = livro
    assert.match(pasta, /^[a-z0-9]+(-[a-z0-9]+)*$/)
    for (const campo of [projeto, titulo, situacao, animal, paleta]) {
      assert(typeof campo === 'string' && chave(campo) && !/[\r\n|]/.test(campo), 'Texto inválido em ' + pasta)
    }
    reservar(titulos, chave(titulo), pasta, 'Título')
    reservar(projetos, chave(projeto), pasta, 'Projeto')
    reservar(animais, chave(animal), pasta, 'Animal')
    reservar(paletas, chave(paleta), pasta, 'Nome de paleta')
    assert(Array.isArray(reservadas), 'Reservas inválidas em ' + pasta)
    for (const hex of reservadas) {
      assert.match(hex, cor)
      reservar(fundos, hex, pasta, 'Fundo histórico')
    }
    assert(Array.isArray(amostra) && amostra.length === 2 && amostra.every((n, i) =>
      Number.isInteger(n) && n >= 0 && n < [1024, 1536][i]), 'Amostra inválida em ' + pasta)
    if (!gerar || fundo !== '') assert.match(fundo, cor)
    const base = raiz + '/' + pasta
    const h1 = ler(base + '/pt-br/Sumário.md').split(/\r?\n/)[0]
    assert.match(h1, /^# +\S/)
    assert.equal(titulo, h1.replace(/^# +/, ''), 'Título divergente em ' + pasta)
    assert.equal(projeto, JSON.parse(ler(base + '/book.json')).project, 'Projeto divergente em ' + pasta)
  }
  return fundos
}

function gerarInventario() {
  const texto = ler(inventario)
  const inicio = '<!-- capas:inicio -->', fim = '<!-- capas:fim -->'
  assert(texto.split(inicio).length === 2 && texto.split(fim).length === 2 &&
    texto.indexOf(inicio) < texto.indexOf(fim), 'Confira os delimitadores do inventário')
  const tabela = [
    '![Capas na ordem da tabela](capas/colecao.webp)',
    '',
    '| Livro | Projeto | Situação para lembrar | Animal e capa | Cor de fundo |',
    '| --- | --- | --- | --- | --- |',
  ]
  for (const [pasta, { projeto, titulo, situacao, animal, paleta, fundo }] of Object.entries(livros)) {
    const base = '../' + raiz + '/' + pasta
    const sumario = '[' + titulo + '](' + base + '/pt-br/Sum%C3%A1rio.md)'
    const codigo = '[' + projeto + '](' + base + '/project/README.md)'
    const capa = '[' + animal + '](' + base + '/pt-br/imagens/capa.webp)'
    tabela.push('| ' + [sumario, codigo, situacao, capa, paleta + ' `' + fundo + '`'].join(' | ') + ' |')
  }
  return texto.slice(0, texto.indexOf(inicio)) + inicio + '\n\n' + tabela.join('\n') +
    '\n\n' + texto.slice(texto.indexOf(fim))
}

const url = (tipo, conteudo) => 'data:image/' + tipo + ';base64,' + conteudo.toString('base64')
const bytes = dados => Buffer.from(dados.split(',')[1], 'base64')

async function abrir(pagina, caminho, png, amostra) {
  const dados = fs.readFileSync(caminho)
  if (png) assert.equal(dados.toString('ascii', 1, 4), 'PNG', caminho)
  else assert.equal(dados.toString('ascii', 8, 12), 'WEBP', caminho)
  return pagina.evaluate(async ({ src, png, amostra }) => {
    const imagem = new Image()
    const carregar = async dados => {
      imagem.src = dados
      await imagem.decode()
      if (imagem.naturalWidth !== 1024 || imagem.naturalHeight !== 1536) throw Error('Exija 1024 × 1536')
    }
    await carregar(src)
    const tela = document.createElement('canvas')
    tela.width = 1024
    tela.height = 1536
    const ctx = tela.getContext('2d', { willReadFrequently: true })
    ctx.drawImage(imagem, 0, 0)
    const pixels = ctx.getImageData(0, 0, tela.width, tela.height).data
    for (let i = 3; i < pixels.length; i += 4) {
      if (pixels[i] !== 255) throw Error('A ilustração deve preencher toda a capa, sem transparência')
    }
    // Meça a cor na versão que o leitor recebe, depois da compressão.
    if (png) {
      src = tela.toDataURL('image/webp', 0.97)
      await carregar(src)
      ctx.drawImage(imagem, 0, 0)
    }
    const rgb = ctx.getImageData(...amostra, 1, 1).data.slice(0, 3)
    return { src, hex: '#' + Array.from(rgb, n => n.toString(16).padStart(2, '0')).join('').toUpperCase() }
  }, { src: url(png ? 'png' : 'webp', dados), png, amostra })
}

async function executar() {
  const fundos = validar(), artes = new Map(), capas = [], saidas = new Map()
  const navegador = await chromium.launch()
  try {
    const pagina = await navegador.newPage()
    for (const [pasta, livro] of Object.entries(livros)) {
      const arquivo = raiz + '/' + pasta + '/pt-br/imagens/capa.webp'
      const png = importar.includes(pasta)
      const caminho = png ? '/entrada/' + pasta + '.png' : arquivo
      const { src, hex } = await abrir(pagina, caminho, png, livro.amostra)
        .catch(e => { throw Error(pasta + ' — ' + e.message) })
      const conteudo = bytes(src)
      assert.equal(conteudo.toString('ascii', 8, 12), 'WEBP')
      reservar(artes, createHash('sha256').update(conteudo).digest('hex'), pasta, 'Arquivo de capa')
      if (gerar && livro.fundo === '') livro.fundo = hex
      reservar(fundos, livro.fundo, pasta, 'Fundo')
      assert.equal(livro.fundo, hex, pasta + ' — a cor da amostra na capa é ' + hex)
      if (png) saidas.set(arquivo, conteudo)
      capas.push(src)
      console.log(pasta, livro.animal, livro.paleta, hex)
    }
    const painel = await pagina.evaluate(async urls => {
      const c = document.createElement('canvas')
      const colunas = 5, largura = 280, altura = 420, espaco = 16
      c.width = colunas * (largura + espaco) + espaco
      c.height = Math.ceil(urls.length / colunas) * (altura + espaco) + espaco
      const ctx = c.getContext('2d')
      ctx.fillStyle = '#F5F3EF'
      ctx.fillRect(0, 0, c.width, c.height)
      ctx.imageSmoothingQuality = 'high'
      for (const [i, src] of urls.entries()) {
        const imagem = new Image()
        imagem.src = src
        await imagem.decode()
        ctx.drawImage(imagem, espaco + i % colunas * (largura + espaco),
          espaco + Math.floor(i / colunas) * (altura + espaco), largura, altura)
      }
      return c.toDataURL('image/webp', 0.96)
    }, capas)
    saidas.set('docs/capas/colecao.webp', bytes(painel))
    saidas.set(inventario, Buffer.from(gerarInventario()))
    if (gerar) saidas.set(registro, Buffer.from(JSON.stringify(livros, null, 2) + '\n'))
    // Só escreva após a coleção inteira passar, sem recomprimir os WebP existentes.
    for (const [destino, conteudo] of saidas) {
      if (gerar) {
        fs.mkdirSync(require('node:path').dirname(destino), { recursive: true })
        fs.writeFileSync(destino, conteudo)
      } else assert(fs.readFileSync(destino).equals(conteudo), 'Desatualizado — ' + destino)
    }
    console.log(capas.length + ' capas conferidas')
  } finally {
    await navegador.close()
  }
}

executar().catch(erro => { console.error(erro.message); process.exitCode = 1 })
