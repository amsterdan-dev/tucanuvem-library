// Este módulo lê os exemplos. Nunca executa o Markdown.
import assert from 'node:assert/strict'
import { readdirSync, readFileSync } from 'node:fs'
import { basename, join } from 'node:path'

const linhas = [
  { canal: '10.0', sdk: '10.0.405', runtime: '10.0.16' },
  { canal: '11.0', sdk: '11.0.101', runtime: '11.0.1' }
]
const ler = f => readFileSync(f, 'utf8')
const raiz = 'books/csharp'
function *arquivos(dir) {
  for (const f of readdirSync(dir, { withFileTypes: true })) {
    const caminho = join(dir, f.name)
    if (f.isDirectory() && !['.git', '.estado', 'obj', 'bin', 'node_modules', '.output', '.pacotes'].includes(f.name))
      yield *arquivos(caminho)
    if (f.isFile()) yield caminho
  }
}

function conferirVersoes(f, s) {
  const { sdk, runtime, canal } = linhas[0]
  const dlls = [...s.matchAll(/<TargetFrameworks?>\s*([^<]+)</gi)]
  for (const [, alvo] of dlls) assert.equal(alvo.trim(), 'net' + canal, f)
  if (basename(f) === 'global.json') assert.equal(JSON.parse(s).sdk.version, sdk, f)
  const imagens = [...s.matchAll(/mcr\.microsoft\.com\/dotnet\/(sdk|aspnet|runtime):([^\s"'@]+)/g)]
  for (const [, tipo, tag] of imagens) assert.equal(tag, tipo === 'sdk' ? sdk : runtime, f)
  for (const [, img] of s.matchAll(/^\s*(?:FROM\s+(?:--platform=\S+\s+)?|image:\s*)["']?([^"'\s]+)/gmi))
    assert(!/:latest(?:@|$)/i.test(img), f + ' · imagem latest')
  if (/NuGetAudit\s*[=>]\s*["']?false/i.test(s)) {
    // O Dockerfile do Cofre restaura com auditoria antes da repetição sem rede.
    assert(f.endsWith('/cofre/project/montar') &&
      s.split('\n').filter(l => /NuGetAudit/i.test(l)).join('\n') ===
        'dotnet restore --locked-mode -p:NuGetAudit=false --source /tmp/cache', f)
  }
  return { sdk: imagens.some(m => m[1] === 'sdk'), dlls: dlls.length }
}

function comparar(indice, hoje) {
  const revisar = []
  for (const { canal, sdk, runtime } of linhas) {
    const dados = indice['releases-index'].find(c => c['channel-version'] === canal)
    assert(dados && /^\d{4}-\d\d-\d\d$/.test(dados['eol-date']), 'Canal sem prazo ' + canal)
    if (dados['latest-sdk'] !== sdk || dados['latest-runtime'] !== runtime)
      revisar.push(canal + ' · conferir patch do SDK e do runtime no índice da Microsoft')
    if (Date.parse(dados['eol-date']) - hoje <= 90 * 86_400_000)
      revisar.push(canal + ' · revisar suporte até ' + dados['eol-date'])
  }
  return revisar
}

for (const ruim of ['<TargetFramework>net9.0</TargetFramework>', 'FROM postgres:latest',
    'image: "node:latest"', 'FROM mcr.microsoft.com/dotnet/sdk:10.0', '<NuGetAudit>false</NuGetAudit>'])
  assert.throws(() => conferirVersoes('controle', ruim), assert.AssertionError)
const controle = { 'releases-index': linhas.map(l => ({
  'channel-version': l.canal, 'latest-sdk': l.sdk, 'latest-runtime': l.runtime, 'eol-date': '2028-11-14'
})) }
assert.deepEqual(comparar(controle, Date.parse('2026-12-20')), [])
controle['releases-index'][0]['latest-sdk'] = '10.0.999'
assert.equal(comparar(controle, Date.parse('2028-11-01')).length, 3)

let total = 0, alvos = 0, travas = 0
for (const pasta of readdirSync(raiz, {withFileTypes:true}).filter(p => p.isDirectory())) {
  const dir = join(raiz, pasta.name, 'project')
  let achouSDK = false
  for (const f of arquivos(dir)) {
    if (basename(f) === 'packages.lock.json') {
      assert.deepEqual(Object.keys(JSON.parse(ler(f)).dependencies), ['net' + linhas[0].canal], f)
      travas++
    }
    if (!/^(global\.json|Dockerfile.*|.*\.(?:csproj|props|targets|ya?ml|sh)|m|montar|validar)$/.test(basename(f))) continue
    const v = conferirVersoes(f, ler(f))
    achouSDK ||= v.sdk
    alvos += v.dlls
  }
  assert(achouSDK, dir + ' · verificar como o aluno obtém o SDK')
  total++
}
for (const [livro, etapa, nome] of [['mymeetings','04','Propostas'],['eshop-on-web','06','Produto']]) {
  const dir = join(raiz, livro)
  const pt = join(dir, 'pt-br')
  const texto = ler(join(pt, readdirSync(pt).find(f => f.startsWith(etapa + ' '))))
  const fonte = ler(join(dir, 'project/docs/modernidade', nome + '.cs'))
  assert(texto.includes('```csharp\n' + fonte + '```'), 'Bancada diferente da página de ' + livro)
  const forSDK = 'for sdk in ' + linhas.map(l => l.sdk).join(' ') + '; do'
  for (const conteudo of [texto, ler('.github/contratos.sh')]) assert(conteudo.includes(forSDK), livro)
}
console.log(total, 'projetos com SDK,', alvos, 'declarações de destino e', travas, 'travas NuGet conferidas')
if (process.argv.includes('--consultar')) {
  const res = await fetch('https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json',
    { signal: AbortSignal.timeout(30000), redirect: 'error' })
  assert(res.ok, 'Índice de versões indisponível')
  const pendencias = comparar(await res.json(), Date.now())
  for (const msg of pendencias) console.error(msg)
  assert.equal(pendencias.length, 0, 'Atualize a matriz após testar o novo patch ou planeje a migração')
  console.log('Patches conferidos e mais de 90 dias de suporte nos dois canais')
}
