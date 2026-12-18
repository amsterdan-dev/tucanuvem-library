// Execute na imagem de docs/capas/Dockerfile. Por padrão, verifica sem escrever.
const fs = require('node:fs')
const assert = require('node:assert/strict')
const { chromium } = require('playwright')
const livros = require('./colecao.json')
const raiz = 'books/csharp'
const arte = 'docs/capas/arte'
const [modo = 'conferir', ...importar] = process.argv.slice(2)
const gerar = modo === 'gerar'

function validar() {
  assert(gerar || modo === 'conferir', 'Use gerar ou conferir')
  assert(importar.every(p => gerar && Object.hasOwn(livros, p)), 'Confira as pastas para importação')
  assert.deepEqual(Object.keys(livros).sort(), fs.readdirSync(raiz, { withFileTypes: true })
    .filter(d => d.isDirectory()).map(d => d.name).sort(), 'Atualize a lista de capas')
  const fundos = new Set(), projetos = new Set()
  for (const [pasta, { projeto, fundo, linhas }] of Object.entries(livros)) {
    assert.match(fundo, /^#[0-9A-F]{6}$/)
    assert(!fundos.has(fundo), 'Fundo repetido em ' + pasta)
    fundos.add(fundo)
    const nome = projeto.normalize('NFD').replace(/\p{Mark}/gu, '').toLowerCase()
    assert(!projetos.has(nome), 'Projeto repetido em ' + pasta)
    projetos.add(nome)
    const titulo = fs.readFileSync(raiz + '/' + pasta + '/pt-br/Sumário.md', 'utf8').split(/\r?\n/)[0]
    const nomeEdicao = JSON.parse(fs.readFileSync(raiz + '/' + pasta + '/book.json', 'utf8')).name
    // readTitle na revisão e68a6a0 exige dois espaços. Sem eles o leitor adota o nome da edição.
    const exibido = titulo.match(/^# [ \t]+(.+)$/)?.[1] ?? nomeEdicao
    assert.match(titulo, /^# +\S/)
    assert.equal(linhas.join(' '), titulo.replace(/^# +/, ''), 'Título divergente em ' + pasta)
    assert.equal(linhas.join(' '), exibido, 'Confira os dois espaços após # em ' + pasta)
  }
}

const dados = (arquivo, tipo) => 'data:' + tipo + ';base64,' + fs.readFileSync(arquivo).toString('base64')
const bytes = url => Buffer.from(url.split(',')[1], 'base64')
function salvarOuConferir(caminho, url) {
  const conteudo = bytes(url)
  assert.equal(conteudo.toString('ascii', 8, 12), 'WEBP')
  if (gerar) {
    fs.mkdirSync(require('node:path').dirname(caminho), { recursive: true })
    fs.writeFileSync(caminho, conteudo)
  } else {
    assert(fs.readFileSync(caminho).equals(conteudo), 'Renderização divergente em ' + caminho)
  }
}

async function executar() {
  validar()
  const navegador = await chromium.launch()
  try {
    const pagina = await navegador.newPage()
    const fonte = dados('/opt/capas/node_modules/@fontsource-variable/manrope/files/manrope-latin-wght-normal.woff2', 'font/woff2')
    await pagina.evaluate(async url => {
      const familia = new FontFace('Manrope', 'url(' + url + ')', { weight: '200 800' })
      document.fonts.add(await familia.load())
    }, fonte)
    const capas = []
    for (const [pasta, livro] of Object.entries(livros)) {
      const arquivo = arte + '/' + pasta + '.webp'
      if (importar.includes(pasta)) {
        const desenho = await pagina.evaluate(async url => {
          const imagem = new Image()
          imagem.src = url
          await imagem.decode()
          const c = document.createElement('canvas')
          c.width = 1200
          c.height = Math.round(c.width * imagem.height / imagem.width)
          const ctx = c.getContext('2d')
          ctx.imageSmoothingQuality = 'high'
          ctx.drawImage(imagem, 0, 0, c.width, c.height)
          return c.toDataURL('image/webp', 0.95)
        }, dados('/entrada/' + pasta + '.png', 'image/png'))
        salvarOuConferir(arquivo, desenho)
      }

      const resultado = await pagina.evaluate(async ({ projeto, fundo, linhas, url }) => {
        const desenho = new Image()
        desenho.src = url
        await desenho.decode()
        const c = document.createElement('canvas')
        c.width = 1024
        c.height = 1536
        const ctx = c.getContext('2d')
        ctx.imageSmoothingQuality = 'high'
        ctx.drawImage(desenho, 0, 0, 100, 100)
        const pixels = ctx.getImageData(0, 0, 100, 100).data
        if (pixels[3] || pixels[399] || pixels[39603] || pixels[39999])
          throw Error('Confira a transparência dos quatro cantos de ' + projeto)
        const tinta = '#FFF4DC'
        const luz = hex => hex.slice(1).match(/../g).reduce((l, n, i) => {
          const v = parseInt(n, 16) / 255
          const linear = v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4
          return l + linear * [0.2126, 0.7152, 0.0722][i]
        }, 0)
        const contraste = (luz(tinta) + 0.05) / (luz(fundo) + 0.05)
        if (contraste < 4.5) throw Error('Contraste insuficiente em ' + projeto)
        ctx.fillStyle = fundo
        ctx.fillRect(0, 0, c.width, c.height)
        ctx.fillStyle = tinta
        const fonte = (n, peso, espaco) => {
          ctx.font = peso + ' ' + n + 'px Manrope'
          ctx.letterSpacing = espaco + 'px'
        }
        // Duas páginas abertas. As coordenadas são em pixels da capa final.
        for (const lado of [-1, 1]) {
          ctx.beginPath()
          ctx.moveTo(102 + lado * 3, 75)
          ctx.lineTo(102 + lado * 29, 66)
          ctx.lineTo(102 + lado * 29, 105)
          ctx.lineTo(102 + lado * 3, 114)
          ctx.fill()
        }
        fonte(31, 800, 5)
        ctx.fillText('MARGEM', 152, 103)
        ctx.textAlign = 'right'
        fonte(32, 700, 1)
        ctx.fillText('C#  /  .NET', 952, 103)
        ctx.textAlign = 'left'
        ctx.globalAlpha = 0.55
        ctx.fillRect(72, 154, 880, 2)
        ctx.globalAlpha = 1

        if (linhas.length < 2 || linhas.length > 4) throw Error('Reveja as quebras de ' + projeto)
        let tamanho = [0, 0, 158, 129, 100][linhas.length]
        for (; tamanho >= 82; tamanho--) {
          fonte(tamanho, 800, -0.038 * tamanho)
          if (linhas.every(l => ctx.measureText(l).width <= 880)) break
        }
        if (tamanho < 82) throw Error('Título extenso em ' + projeto)
        const passo = Math.round(tamanho * 1.08)
        const topo = 408 - (linhas.length - 1) * passo / 2 + tamanho * 0.32
        linhas.forEach((linha, i) => ctx.fillText(linha, 68, topo + i * passo))

        const escala = Math.min(966 / desenho.width, 670 / desenho.height)
        const w = desenho.width * escala, h = desenho.height * escala
        ctx.drawImage(desenho, (1024 - w) / 2, 980 - h / 2, w, h)
        fonte(28, 800, 4)
        ctx.fillText('PROJETO', 72, 1445)
        fonte(62, 800, -1.8)
        const inicio = 952 - ctx.measureText(projeto).width
        if (inicio < 330) throw Error('Nome extenso em ' + projeto)
        ctx.fillText(projeto, inicio, 1454)
        ctx.globalAlpha = 0.55
        ctx.fillRect(258, 1434, inicio - 288, 2)
        return { capa: c.toDataURL('image/webp', 0.94), tamanho, contraste: contraste.toFixed(2) }
      }, { ...livro, url: dados(arquivo, 'image/webp') })
      console.log(pasta, livro.fundo, resultado.tamanho + 'px', resultado.contraste + ':1')
      salvarOuConferir(raiz + '/' + pasta + '/pt-br/imagens/capa.webp', resultado.capa)
      capas.push(resultado.capa)
    }

    const painel = await pagina.evaluate(async capas => {
      const c = document.createElement('canvas')
      c.width = 4 * 304 + 24
      c.height = Math.ceil(capas.length / 4) * 444 + 24
      const ctx = c.getContext('2d')
      ctx.imageSmoothingQuality = 'high'
      ctx.fillStyle = '#EEE8DE'
      ctx.fillRect(0, 0, c.width, c.height)
      for (const [i, url] of capas.entries()) {
        const img = new Image()
        img.src = url
        await img.decode()
        ctx.drawImage(img, 24 + i % 4 * 304, 24 + Math.floor(i / 4) * 444, 280, 420)
      }
      return c.toDataURL('image/webp', 0.93)
    }, capas)
    salvarOuConferir('docs/capas/colecao.webp', painel)
  } finally {
    await navegador.close()
  }
}

executar().catch(erro => { console.error(erro.message); process.exitCode = 1 })
