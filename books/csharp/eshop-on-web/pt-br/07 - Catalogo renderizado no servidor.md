# 7. O catálogo renderizado no servidor

## Mapa do capítulo

- Dividir o trabalho entre o processo ASP.NET Core, o servidor web do TanStack Start e o navegador.
- Usar o cliente do capítulo 6 dentro de uma server function.
- Montar a rota inicial com componentes SolidJS e observar o HTML antes da hidratação.
- Empacotar o frontend e executar os dois processos no mesmo Compose.

## Siga a primeira visita

Quando Ana abre a loja, ela quer ver os produtos. A fonte desses dados continua sendo a API .NET. O navegador abre a página da loja, e o servidor do TanStack Start consulta a API usando o cliente OpenAPI. Ele já devolve o documento com os cartões de produto. Esse trabalho de gerar o HTML no servidor é **SSR**, Server-Side Rendering.

Há três passos. O **loader** da rota pede os dados. Uma **server function** executa no processo web e usa o endereço interno `http://api:8080`. Por fim, o componente SolidJS transforma a resposta em elementos da página. Depois que o documento chega, o JavaScript do cliente hidrata os componentes e liga os eventos. No próximo capítulo, a busca vai usar essa ligação para atualizar a rota sem recarregar o documento inteiro. [Server functions no TanStack Start](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions)

A decisão de manter dois processos permite testar e evoluir a API como um backend independente e usar o servidor web como consumidor. O Compose ainda tem uma única definição de ambiente local. Continue na pasta do capítulo 6, com `generated.ts` e `package-lock.json` já gerados.

![O navegador pede a página à vitrine, que busca os produtos na API e devolve o HTML ao navegador.](imagens/caminho.png)

Leia o desenho de cima para baixo. São duas conversas. Quem pediu a página só precisa conhecer o endereço da vitrine. O nome `api` pertence à rede que o Compose criou para os serviços. É a vitrine que consegue usá-lo para buscar produtos. Quando você desligar a API, marque qual seta deixa de receber uma resposta útil. Se o navegador ainda receber uma página de erro, qual conversa continuou funcionando?

## Monte a aplicação e a árvore de rotas

```bash
mkdir -p apps/storefront/src/routes apps/storefront/src/components apps/storefront/public/catalog
```

**Arquivo `apps/storefront/vite.config.ts`**

```typescript
import { tanstackStart } from '@tanstack/solid-start/plugin/vite'
import { nitro } from 'nitro/vite'
import { defineConfig } from 'vite'
import solid from 'vite-plugin-solid'

export default defineConfig({
  server: { port: 3000, strictPort: true },
  plugins: [tanstackStart(), nitro(), solid({ ssr: true })],
})
```

O plugin do Start descobre as rotas e separa o código que fica no servidor. O plugin do Solid compila JSX também para SSR. O Nitro empacota os arquivos públicos e o processo Node que atenderá ao HTTP na imagem final. O build cria `src/routeTree.gen.ts` e `.output`. Guarde os arquivos de rota que você escreveu. A árvore gerada pode ser atualizada pelo próximo build. [Deploy do TanStack Start](https://tanstack.com/start/latest/docs/framework/solid/guide/hosting)

**Arquivo `apps/storefront/src/router.tsx`**

```tsx
import { createRouter } from '@tanstack/solid-router'
import { routeTree } from './routeTree.gen'

export function getRouter() {
  return createRouter({ routeTree, scrollRestoration: true })
}

declare module '@tanstack/solid-router' {
  interface Register { router: ReturnType<typeof getRouter> }
}
```

`getRouter` cria a instância que o Start usa. A declaração de módulo registra seu tipo para que `Link` consiga verificar rotas e parâmetros. O roteamento parte dos arquivos do diretório `routes`. `__root.tsx` envolve as páginas e `index.tsx` ocupa `/`.

**Arquivo `apps/storefront/src/start.ts`**

```typescript
import { createCsrfMiddleware, createStart } from '@tanstack/solid-start'

const csrf = createCsrfMiddleware({ filter: (context) => context.handlerType === 'serverFn' })
export const startInstance = createStart(() => ({ requestMiddleware: [csrf] }))
```

Mantemos o middleware de proteção contra CSRF para as server functions. A função de catálogo é uma leitura. Quando o storefront ganhar operações que alteram estado, o middleware fará parte da proteção da fronteira web, junto das verificações que o backend exige. [Middleware de server functions](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions)

**Arquivo `apps/storefront/src/routes/__root.tsx`**

```tsx
import { HeadContent, Link, Outlet, Scripts, createRootRoute } from '@tanstack/solid-router'
import { ShoppingBag } from 'lucide-solid'
import { Suspense } from 'solid-js'
import type { JSX } from 'solid-js'
import { HydrationScript } from 'solid-js/web'
import stylesheet from '../styles.css?url'

export const Route = createRootRoute({
  headers: () => ({ 'cache-control': 'private, no-store' }),
  head: () => ({
    meta: [
      { charSet: 'utf-8' },
      { name: 'viewport', content: 'width=device-width, initial-scale=1' },
      { title: 'eShop · Loja da comunidade .NET' },
    ],
    links: [{ rel: 'stylesheet', href: stylesheet }],
  }),
  shellComponent: Document,
  component: Layout,
  notFoundComponent: () => <section class="message"><h1>Página não encontrada</h1><Link to="/">Voltar ao catálogo</Link></section>,
  errorComponent: () => <section class="message"><h1>A loja está temporariamente indisponível</h1><a href="/">Tentar novamente</a></section>,
})

function Layout() {
  return <>
    <a class="skip" href="#principal">Ir para o conteúdo</a>
    <header class="top"><div class="wrap">
      <Link class="brand" to="/" aria-label="eShop, início"><ShoppingBag size={20} aria-hidden="true" /> eShop</Link>
    </div></header>
    <main class="wrap" id="principal"><Outlet /></main>
  </>
}

function Document(props: { children: JSX.Element }) {
  return <html lang="pt-BR">
    <head><HydrationScript /></head>
    <body><HeadContent /><Suspense>{props.children}</Suspense><Scripts /></body>
  </html>
}
```

`Outlet` recebe o componente da rota atual. O `head` da rota fornece título, viewport e CSS. Com a versão do Solid Router que usamos, `HeadContent` fica no `body` para participar da árvore reativa depois da hidratação. Ele coloca os metadados no `head` do documento e acompanha as mudanças de rota, como o título de um detalhe de produto. `HydrationScript` prepara a hidratação do Solid e `Scripts` inclui a entrada do cliente. O `lang` e o link que pula para o conteúdo já chegam no primeiro HTML.

## Ligue a primeira leitura ao cliente gerado

**Arquivo `apps/storefront/src/api/backend.server.ts`**

```typescript
export function backendOrigin() {
  return new URL(process.env.SHOP_API_URL ?? 'http://127.0.0.1:5214').origin
}
```

**Arquivo `apps/storefront/src/api/queries.ts`**

```typescript
import { createServerFn } from '@tanstack/solid-start'
import { backendOrigin } from './backend.server'
import { getCatalog } from './generated'

export const loadCatalog = createServerFn({ method: 'GET' }).handler(async () => {
  const result = await getCatalog(undefined, { shopOrigin: backendOrigin() })
  if (result.status !== 200) throw new Error('Resposta inesperada do catálogo.')
  return result.data
})
```

`getCatalog` é a função gerada pelo Orval. O mutator recebe o caminho `/api/catalog` e usa a origem que a função de servidor escolheu. Durante SSR, o loader pode executar a server function dentro do processo. Quando a hidratação já ocorreu e a navegação é feita pelo navegador, o Start pode acionar uma server function pelo próprio servidor web. Nos dois casos, o acesso ao endereço interno da API fica no servidor. Um arquivo `.server.ts` deixa essa fronteira explícita. [Modelo de execução do TanStack Start](https://tanstack.com/start/latest/docs/framework/solid/guide/execution-model)

**Arquivo `apps/storefront/src/components/CatalogGrid.tsx`**

```tsx
import { For } from 'solid-js'
import type { CatalogItem } from '../api/generated'

const dollars = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'USD' })

export function money(value: number) {
  return dollars.format(value)
}

export function CatalogGrid(props: { items: CatalogItem[] }) {
  return <div class="grid">
    <For each={props.items}>{(item) => <article class="product">
      <img src={item.image} alt="" width={300} height={300} loading="lazy" />
      <div class="product-body">
        <p class="muted">{item.category} · {item.brand}</p>
        <h2>{item.name}</h2>
        <p class="price">{money(item.price)}</p>
      </div>
    </article>}</For>
  </div>
}
```

**Arquivo `apps/storefront/src/routes/index.tsx`**

```tsx
import { createFileRoute } from '@tanstack/solid-router'
import { loadCatalog } from '../api/queries'
import { CatalogGrid } from '../components/CatalogGrid'

export const Route = createFileRoute('/')({
  loader: () => loadCatalog(),
  component: Catalog,
  errorComponent: () => <section class="message"><h1>O catálogo está temporariamente indisponível</h1><a href="/">Tentar novamente</a></section>,
})

function Catalog() {
  const catalog = Route.useLoaderData()
  return <section class="catalog" aria-labelledby="catalog-title">
    <h1 id="catalog-title">Catálogo</h1>
    <p class="summary">{catalog().count} produtos da coleção .NET</p>
    <CatalogGrid items={catalog().items} />
  </section>
}
```

No Solid, `catalog` é um accessor. Chamamos `catalog()` onde a interface precisa ler o dado. `<For>` repete a apresentação de cada produto com o seu item. O tipo `CatalogItem` vem do cliente, e o componente fica responsável pelo HTML e pela formatação. `Intl.NumberFormat` apresenta os preços em português mantendo a moeda de demonstração `USD`. Formatar moeda muda a exibição. Converter moeda exigiria outro valor e outra regra no domínio.

**Arquivo `apps/storefront/src/styles.css`**

```css
:root { font-family: system-ui, sans-serif; color: #1c2823; background: #f7f8f4; line-height: 1.5; }
* { box-sizing: border-box; }
body { margin: 0; }
a { color: #236049; }
img { display: block; max-width: 100%; }
.wrap { width: min(100% - 2rem, 68rem); margin-inline: auto; }
.top { background: #fff; border-bottom: 1px solid #d9e3db; padding-block: 1rem; }
.brand { display: inline-flex; align-items: center; gap: .5rem; font-weight: 800; text-decoration: none; }
.skip { position: absolute; inset: .5rem auto auto .5rem; padding: .5rem; background: #fff; transform: translateY(-180%); }
.skip:focus { transform: none; }
.catalog, .message { padding-block: 2.25rem; }
.catalog h1, .message h1 { font-size: clamp(2rem, 6vw, 3.25rem); line-height: 1.1; margin: 0 0 .4rem; }
.summary, .muted { color: #49594f; }
.grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 15rem), 1fr)); gap: 1rem; }
.product { background: #fff; border: 1px solid #d9e3db; border-radius: .65rem; overflow: hidden; }
.product img { width: 100%; height: auto; aspect-ratio: 1; object-fit: contain; background: #eef1ed; }
.product-body { padding: 1rem; }
.product-body p { margin: 0; }
.product h2 { font-size: 1.05rem; margin: .25rem 0; }
.price { font-weight: 750; }
```

Baixe as [12 imagens do catálogo e a licença MIT](arquivos/balcao-catalogo.tar.gz). O primeiro comando lista os caminhos e permite conferir o destino. O segundo extrai. `:ro` impede que o container altere o anexo. `-m` dá aos arquivos a data da extração para que o compilador perceba a substituição.

```bash
archive="$HOME/Downloads/balcao-catalogo.tar.gz"
docker run --rm --network none -v "$archive:/anexo:ro" node:24-bookworm-slim tar -tzf /anexo
docker run --rm --network none --user "$(id -u):$(id -g)" -v "$PWD:/workspace" -w /workspace \
  -v "$archive:/anexo:ro" node:24-bookworm-slim tar -xmzf /anexo
```

Do capítulo 9 em diante você vai receber mudanças de código desse jeito. Guarde as duas operações antes de `*)` em `m`. Use somente os anexos desta edição e caminhos absolutos. A opção `aplicar` pode sobrescrever o que você escreveu. Guarde uma cópia da sua solução antes de comparar.

```bash
# Balcão · comando
  listar|aplicar)
    [[ $# == 1 && $1 == /* && -f $1 ]] || { echo "Informe o caminho absoluto do anexo" >&2; exit 2; }
    flags=-tzf
    if [[ $cmd == aplicar ]]; then flags=-xmzf; fi
    exec docker run "${work[@]}" --network none -v "$1:/anexo:ro" \
      node:24-bookworm-slim tar "$flags" /anexo ;;
```

Confira `./m listar "$archive"`. Os doze PNGs e `LICENSE.txt` ficam em `apps/storefront/public/catalog`. Se você já os extraiu com o comando completo, não precisa repetir `./m aplicar "$archive"`.

Os arquivos dentro de `public/catalog` serão servidos pelo frontend no endereço `/catalog`. A API guarda esse caminho como dado do produto. O navegador baixa a imagem da mesma origem da página. [Projeto e licença de referência](https://github.com/MicrosoftLearning/eShopOnWeb/tree/4306a451e8e376ab4c11bb68ceb894f55b3947f8)

## Empacote e execute o storefront

**Arquivo `Dockerfile.storefront`**

```dockerfile
FROM node:24-bookworm-slim AS source
RUN mkdir /src && chown node:node /src
WORKDIR /src
USER node
COPY --chown=node:node package.json package-lock.json ./
COPY --chown=node:node apps/storefront/package.json apps/storefront/
RUN npm ci --no-fund
COPY --chown=node:node apps/storefront apps/storefront

FROM source AS development
EXPOSE 3000
CMD ["npm", "run", "dev", "-w", "@shop/storefront", "--", "--host", "0.0.0.0", "--port", "3000"]

FROM source AS build
RUN npm run build && npm run check

FROM node:24-bookworm-slim
ENV NODE_ENV=production HOST=0.0.0.0 PORT=3000
WORKDIR /app
COPY --from=build --chown=node:node /src/apps/storefront/.output ./
USER node
EXPOSE 3000
CMD ["node", "server/index.mjs"]
```

Primeiro copiamos os manifests porque o cache do Docker pode reutilizar a instalação sempre que essas entradas forem iguais. O estágio de desenvolvimento roda o Vite. O estágio de build gera a árvore de rotas, cria o bundle e roda a verificação de tipos. A imagem final executa o artefato do Nitro sem precisar abrir o Vite. A pasta `public` entra no build e chega com a saída que o servidor pode servir.

**Arquivo `compose.yaml`**

```yaml
name: eshop-livro
x-api: &api
  build:
    context: .
    dockerfile: Dockerfile.api
  environment:
    ASPNETCORE_ENVIRONMENT: Development
    ConnectionStrings__Shop: Host=database;Database=eshop;Username=shop;Password=${POSTGRES_PASSWORD:?Run scripts/setup-local.sh};GSS Encryption Mode=Disable
services:
  database:
    image: postgres:18.7-alpine
    environment:
      POSTGRES_USER: shop
      POSTGRES_DB: eshop
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?Run scripts/setup-local.sh}
    volumes:
      - postgres-data:/var/lib/postgresql
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "shop", "-d", "eshop"]
      interval: 3s
      timeout: 3s
      retries: 20
  init:
    <<: *api
    depends_on:
      database:
        condition: service_healthy
    entrypoint: ["/bin/sh", "-ec"]
    command: ["dotnet Shop.Api.dll migrate && dotnet Shop.Api.dll seed-demo"]
  api:
    <<: *api
    depends_on:
      init:
        condition: service_completed_successfully
    ports:
      - 127.0.0.1:${ESHOP_API_PORT:-5214}:8080
  storefront:
    build:
      context: .
      dockerfile: Dockerfile.storefront
    depends_on:
      api:
        condition: service_started
    environment:
      SHOP_API_URL: http://api:8080
    ports:
      - 127.0.0.1:${ESHOP_WEB_PORT:-5115}:3000
volumes:
  postgres-data:
```

Dentro da rede do Compose, `api` é um nome de serviço e `8080` é a porta do Kestrel naquele container. O navegador abre `127.0.0.1:5115`, que encaminha para o Node na porta `3000`. `SHOP_API_URL` fica no ambiente do storefront. Como o navegador trabalha com a origem da loja, a busca que faremos no próximo capítulo não exige expor `api:8080` ao navegador nem configurar CORS entre essas duas portas. A porta local `5214` continua útil para inspecionar a API diretamente.

**Arquivo `compose.dev.yaml`**

```yaml
services:
  api:
    build:
      target: development
    environment:
      DOTNET_WATCH_SUPPRESS_STATIC_FILE_HANDLING: 'true'
    develop:
      watch:
        - action: sync
          path: ./src
          target: /src/src
          ignore: ['**/bin/', '**/obj/', '**/*.csproj', '**/packages.lock.json']
        - action: rebuild
          path: ./src
          include: ['**/*.csproj', '**/packages.lock.json']
  storefront:
    build:
      target: development
    develop:
      watch:
        - action: sync
          path: ./apps/storefront
          target: /src/apps/storefront
          ignore: [node_modules/, .output/, .tanstack/, .nitro/, package.json, src/routeTree.gen.ts]
        - { action: rebuild, path: ./apps/storefront/package.json }
        - { action: rebuild, path: ./package.json }
        - { action: rebuild, path: ./package-lock.json }
        - { action: rebuild, path: ./Dockerfile.storefront }
```

O mesmo `scripts/setup-local.sh` aceita `--watch` para escolher os dois estágios de desenvolvimento. Salvar um componente ou CSS vai sincronizar a alteração com o Vite. Um manifesto ou lockfile alterado exige um rebuild para reinstalar dependências. O serviço `init` mantém o estágio de execução, pois sua função é aplicar as tarefas de banco e terminar.

## Exercícios

### 1. Procure um produto no HTML antes da hidratação

Suba as imagens de execução e espere a API. `service_started` ordena a partida dos containers. A consulta explícita de `ready` confirma que o banco e as migrations estão disponíveis.

```bash
bash scripts/setup-local.sh
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/ready
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5115/ -o .local/catalogo.html
grep -Fq '<h1 id="catalog-title">Catálogo</h1>' .local/catalogo.html
grep -Fq '<h2>Roslyn Red T-Shirt</h2>' .local/catalogo.html
./m curl -fsSI http://127.0.0.1:5115/catalog/7.png
```

Os dois `grep` terminam com sucesso, e a imagem retorna `200` com `content-type: image/png`. A busca pelo elemento `h2` mostra que o nome chegou no HTML da página. O `curl` não executa o JavaScript. Você também pode desabilitar JavaScript nas ferramentas do navegador, recarregar e conferir a grade. No capítulo 8 vamos transformar essa verificação em um teste de navegador.

### 2. Veja o que a loja consegue informar sem o backend

```bash
docker compose stop api
./m curl -sS -o .local/catalogo-indisponivel.html -w '%{http_code}\n' http://127.0.0.1:5115/
grep -Fq 'O catálogo está temporariamente indisponível' .local/catalogo-indisponivel.html
docker compose up -d api
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/ready
./m curl -fsS http://127.0.0.1:5115/ -o .local/catalogo.html
grep -Fq '<h2>Roslyn Red T-Shirt</h2>' .local/catalogo.html
```

O storefront ainda atende ao HTTP e mostra sua página de erro quando a consulta falha. Após a API voltar, a requisição seguinte consegue renderizar os produtos. Isso permite distinguir uma falha do processo web de uma falha na dependência usada pelo loader. Em uma agenda, a mesma estrutura serve para distinguir a interface que carregou da leitura de horários que falhou.

### 3. Acompanhe um salvamento em desenvolvimento

Encerre as imagens de execução e suba os estágios de desenvolvimento.

```bash
docker compose down
bash scripts/setup-local.sh --watch
```

Mantenha esse terminal aberto. Na primeira inicialização, o Vite pode anunciar que está pronto enquanto o `dotnet watch` ainda compila a API. Em outro terminal, aguarde a prontidão e confirme que o catálogo original já aparece.

```bash
./m curl -fsS --retry 40 --retry-all-errors --retry-delay 2 \
  http://127.0.0.1:5214/health/ready
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 2 \
  http://127.0.0.1:5115/ -o .local/catalogo-watch.html
grep -Fq '<h1 id="catalog-title">Catálogo</h1>' .local/catalogo-watch.html
```

Em `apps/storefront/src/routes/index.tsx`, troque apenas `Catálogo` no `h1` por `Catálogo da comunidade` e salve. Observe a sincronização no terminal e recarregue a página no navegador, ou use o comando abaixo em outro terminal. O texto no HTML precisa acompanhar o arquivo salvo. Restaure o título original ao terminar.

```bash
./m curl -fsS http://127.0.0.1:5115/ -o .local/catalogo-watch.html
grep -Fq '<h1 id="catalog-title">Catálogo da comunidade</h1>' .local/catalogo-watch.html
```

## Confira e guarde

Encerre o modo watch com Ctrl+C e rode `docker compose -f compose.yaml -f compose.dev.yaml down`. Preserve o volume para o próximo capítulo. O catálogo já chega como HTML com produtos e imagens. Vamos agora manter os filtros na URL, navegar entre páginas e abrir um produto individual.

[Voltar ao capítulo 6](06%20-%20OpenAPI%20e%20o%20cliente%20da%20loja.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Busca e navegação no catálogo](08%20-%20Busca%20e%20navegacao%20no%20catalogo.md)
