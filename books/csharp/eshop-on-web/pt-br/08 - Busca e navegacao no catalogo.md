# 8. Busca e navegação no catálogo

## Mapa do capítulo

- Colocar os filtros e a página na URL para reconstruir uma busca ao recarregar ou compartilhar o link.
- Usar a mesma consulta no primeiro HTML e nas navegações depois da hidratação.
- Abrir o detalhe pelo ID e tratar produtos ausentes como `404`.
- Testar o catálogo com Chromium, incluindo o caminho sem JavaScript.

## Decida onde guardar a busca

Ana filtra `roslyn`, escolhe `Camiseta` e quer mandar a seleção para Bruno. A URL precisa contar o que ela viu. Vamos guardar o estado aplicado na URL para que o servidor reconstrua a página e o histórico do navegador guarde as consultas anteriores.

O formulário contém o que está sendo digitado. Ao enviar, a rota recebe os valores e volta à primeira página. Os botões de paginação mantêm os filtros. Isso evita que alguém esteja na página 6, mude para uma busca com um único resultado e receba uma página vazia. Usamos as server functions tanto no SSR quanto após a hidratação, com o mesmo cliente Orval. O storefront pode consultar suas leituras sem uma rota proxy genérica neste ponto do livro.

## Valide os dados nos dois locais em que entram

**Arquivo `apps/storefront/src/api/catalog-input.ts`**

```typescript
import type { GetCatalogParams } from './generated'

function text(value: unknown, limit: number) {
  if (typeof value !== 'string' && typeof value !== 'number' && typeof value !== 'boolean') return undefined
  return String(value).trim().slice(0, limit) || undefined
}

export function catalogSearch(value: unknown): GetCatalogParams {
  const raw = value && typeof value === 'object' ? value as Record<string, unknown> : {}
  const page = typeof raw.page === 'number' || typeof raw.page === 'string' ? Number(raw.page) : 1
  return {
    q: text(raw.q, 120),
    category: text(raw.category, 80),
    brand: text(raw.brand, 80),
    page: Number.isSafeInteger(page) && page > 1 ? Math.min(page, 10_000) : undefined,
  }
}

export function validProductId(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 1 && value <= 2_147_483_647
}
```

O router pode entregar valores já interpretados ao validar a URL. `text` aceita valores escalares e os converte em texto. A página padrão fica ausente da URL. A validação de ID limita o identificador ao intervalo positivo de um `int` do backend. A API continua responsável por validar quem a chama diretamente. [Search params no TanStack Router](https://tanstack.com/router/latest/docs/guide/search-params)

**Arquivo `apps/storefront/src/api/queries.ts`**

```typescript
import { createServerFn } from '@tanstack/solid-start'
import { backendOrigin } from './backend.server'
import { catalogSearch, validProductId } from './catalog-input'
import { getCatalog, getProduct } from './generated'
import { ShopHttpError } from './http'

export const loadCatalog = createServerFn({ method: 'GET' })
  .validator((value: unknown) => catalogSearch(value))
  .handler(async ({ data }) => {
    const result = await getCatalog(data, { shopOrigin: backendOrigin() })
    if (result.status !== 200) throw new Error('Resposta inesperada do catálogo.')
    return result.data
  })

export const loadProduct = createServerFn({ method: 'GET' })
  .validator((value: unknown) => {
    if (!validProductId(value)) throw new Error('Identificador de produto inválido.')
    return value
  })
  .handler(async ({ data }) => {
    try {
      const result = await getProduct(data, { shopOrigin: backendOrigin() })
      if (result.status !== 200) throw new Error('Resposta inesperada do produto.')
      return result.data
    } catch (error) {
      if (error instanceof ShopHttpError && error.status === 404) return null
      throw error
    }
  })
```

Uma server function também recebe dados da rede. Por isso ela tem seu próprio validator, mesmo que a rota já tenha validado os valores. No detalhe, somente o `404` do catálogo vira `null`. A falha de conexão chega ao tratamento de erro da aplicação, pois indisponibilidade e ausência do produto pedem mensagens diferentes. [Validação nas server functions](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions)

## Ligue os componentes ao estado da rota

**Arquivo `apps/storefront/src/components/CatalogGrid.tsx`**

```tsx
import { Link } from '@tanstack/solid-router'
import { For } from 'solid-js'
import type { CatalogItem } from '../api/generated'

const dollars = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'USD' })

export function money(value: number) {
  return dollars.format(value)
}

export function CatalogGrid(props: { items: CatalogItem[] }) {
  return <div class="grid">
    <For each={props.items}>{(item) => <article class="product">
      <Link class="product-link" to="/produto/$productId" params={{ productId: String(item.id) }}>
        <img src={item.image} alt="" width={300} height={300} loading="lazy" />
        <div class="product-body">
          <p class="muted">{item.category} · {item.brand}</p>
          <h2>{item.name}</h2>
          <p class="price">{money(item.price)}</p>
        </div>
      </Link>
    </article>}</For>
  </div>
}
```

**Arquivo `apps/storefront/src/routes/index.tsx`**

```tsx
import { Link, createFileRoute } from '@tanstack/solid-router'
import { For, Show } from 'solid-js'
import { catalogSearch } from '../api/catalog-input'
import { loadCatalog } from '../api/queries'
import { CatalogGrid } from '../components/CatalogGrid'
import './catalog.css'

export const Route = createFileRoute('/')({
  validateSearch: catalogSearch,
  loaderDeps: ({ search }) => search,
  loader: ({ deps }) => loadCatalog({ data: deps }),
  component: Catalog,
  errorComponent: () => <section class="message"><h1>O catálogo está temporariamente indisponível</h1><a href="/">Tentar novamente</a></section>,
})

function Catalog() {
  const catalog = Route.useLoaderData()
  const search = Route.useSearch()
  const navigate = Route.useNavigate()

  return <section class="catalog" aria-labelledby="catalog-title">
    <h1 id="catalog-title">Catálogo</h1>
    <p class="summary">{catalog().count} {catalog().count === 1 ? 'produto' : 'produtos'}</p>

    <form class="filters" role="search" method="get" action="/" onSubmit={(event) => {
      event.preventDefault()
      const values = Object.fromEntries(new FormData(event.currentTarget))
      void navigate({ search: catalogSearch(values), resetScroll: false })
    }}>
      <label>Buscar<input name="q" type="search" maxlength={120} value={search().q ?? ''} /></label>
      <label>Categoria<select name="category">
        <option value="" selected={!search().category}>Todas as categorias</option>
        <For each={catalog().categories}>{(category) => <option value={category} selected={search().category === category}>{category}</option>}</For>
      </select></label>
      <label>Marca<select name="brand">
        <option value="" selected={!search().brand}>Todas as marcas</option>
        <For each={catalog().brands}>{(brand) => <option value={brand} selected={search().brand === brand}>{brand}</option>}</For>
      </select></label>
      <button type="submit">Aplicar filtros</button>
      <Show when={search().q || search().category || search().brand}>
        <Link to="/" search={{}}>Limpar filtros</Link>
      </Show>
    </form>

    <Show when={catalog().items.length > 0} fallback={
      <section class="message">
        <h2>{catalog().count ? 'Nenhum produto nesta página' : 'Nenhum produto encontrado'}</h2>
        <Link to="/" search={{}}>Ver todos os produtos</Link>
      </section>
    }>
      <CatalogGrid items={catalog().items} />
    </Show>

    <Show when={catalog().page > 1 || catalog().count > catalog().pageSize}>
      <nav class="pagination" aria-label="Páginas do catálogo">
        <Show when={catalog().page > 1}>
          <Link to="/" search={{ ...search(), page: catalog().page === 2 ? undefined : catalog().page - 1 }}>Anterior</Link>
        </Show>
        <span>Página {catalog().page}</span>
        <Show when={catalog().page * catalog().pageSize < catalog().count}>
          <Link to="/" search={{ ...search(), page: catalog().page + 1 }}>Próxima</Link>
        </Show>
      </nav>
    </Show>
  </section>
}
```

`validateSearch` dá à rota uma forma conhecida de `search`. `loaderDeps` indica quais valores identificam a consulta. Se `q` ou `page` muda, o loader pede dados para essa combinação. O histórico consegue voltar pelos filtros porque o router usa a URL. Ao entrar diretamente no link, o servidor percorre o mesmo loader durante o SSR.

O formulário com `method="get"` faz uma navegação normal se o JavaScript estiver desabilitado. Depois da hidratação, `onSubmit` cancela essa navegação e chama o router para atualizar a URL e os dados. A busca funciona nos dois casos. A paginação fica fora do bloco que mostra os itens para que seja possível voltar quando a página pedida estiver vazia.

Categoria e marca usam `selected` nas opções. Assim o HTML já diz qual opção o navegador precisa exibir ao abrir ou recarregar um link filtrado. O texto da busca vem de `value` no `input`. Esses detalhes fazem a interface mostrar o mesmo estado que serviu para consultar o catálogo.

**Arquivo `apps/storefront/src/routes/produto.$productId.tsx`**

```tsx
import { Link, createFileRoute, notFound } from '@tanstack/solid-router'
import { validProductId } from '../api/catalog-input'
import { loadProduct } from '../api/queries'
import { money } from '../components/CatalogGrid'
import './catalog.css'

export const Route = createFileRoute('/produto/$productId')({
  loader: async ({ params }) => {
    const id = Number(params.productId)
    if (!/^\d+$/.test(params.productId) || !validProductId(id)) throw notFound()
    const product = await loadProduct({ data: id })
    if (!product) throw notFound()
    return product
  },
  head: ({ loaderData }) => ({ meta: [{ title: loaderData ? `${loaderData.name} · eShop` : 'Produto · eShop' }] }),
  component: Product,
})

function Product() {
  const product = Route.useLoaderData()
  return <section class="catalog">
    <Link to="/" search={{}}>← Catálogo</Link>
    <div class="detail">
      <img src={product().image} alt={product().name} width={300} height={300} />
      <div>
        <p class="muted">{product().category} · {product().brand}</p>
        <h1>{product().name}</h1>
        <p>{product().description}</p>
        <p class="price">{money(product().price)}</p>
      </div>
    </div>
  </section>
}
```

O nome do arquivo define o segmento dinâmico. `Link` recebe o valor de `$productId` em `params`. A rota leva o produto ao HTML e adapta o título. Lançar `notFound()` permite ao router responder com `404` numa visita direta. O CSS da vitrine é importado pelas duas rotas para que o detalhe tenha estilo mesmo quando o leitor entra por um link compartilhado. [Parâmetros de rota no TanStack Router](https://tanstack.com/router/latest/docs/guide/path-params)

**Arquivo `apps/storefront/src/routes/catalog.css`**

```css
.filters { display: flex; align-items: end; flex-wrap: wrap; gap: .8rem; margin-block: 1.35rem; }
.filters label { display: grid; gap: .25rem; min-width: min(100%, 10rem); }
.filters input, .filters select, .filters button { font: inherit; min-height: 2.6rem; border: 1px solid #829288; border-radius: .3rem; padding: .35rem .6rem; }
.filters input, .filters select { color: inherit; background: #fff; }
.filters button { color: #fff; background: #236049; cursor: pointer; }
.filters a { margin-block: .5rem; }
.product-link { display: block; color: inherit; text-decoration: none; }
.product-link:hover h2 { color: #236049; text-decoration: underline; }
.pagination { display: flex; gap: 1rem; align-items: center; margin-block: 1.25rem; }
.detail { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 18rem), 1fr)); gap: 2rem; margin-top: 1.25rem; }
.detail img { width: 100%; height: auto; }
:focus-visible { outline: 2px solid #236049; outline-offset: 3px; }
```

## Exercícios

### 1. Compare navegação, refresh e detalhe

Depois do encerramento da aula 7, execute este bloco para subir a loja com a nova navegação, esperar a API e conferir o HTML.

```bash
bash scripts/setup-local.sh
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 http://127.0.0.1:5214/health/ready
./m curl -fsS --retry 20 --retry-all-errors --retry-delay 1 \
  'http://127.0.0.1:5115/?q=roslyn&category=Camiseta&brand=Roslyn' -o .local/catalogo-filtrado.html
grep -Fq '<h2>Roslyn Red T-Shirt</h2>' .local/catalogo-filtrado.html
./m curl -fsS http://127.0.0.1:5115/produto/7 -o .local/produto.html
./m curl -sS -o .local/produto-ausente.html -w '%{http_code}\n' http://127.0.0.1:5115/produto/999999
```

Abra `http://127.0.0.1:5115/`. Na aba Rede do navegador, preserve o histórico e filtre por documento. Com o JavaScript desabilitado, envie a busca por `roslyn`. Guarde a URL e a quantidade de solicitações de documento. Agora habilite o JavaScript, recarregue a página inicial, espere os controles responderem e repita a busca. A primeira forma pede outra página inteira. A segunda pode atualizar a rota sem pedir outro documento. Compare os resultados, cole a URL em uma aba nova e confira se a seleção sobreviveu. Um pedido de dados não conta como um novo documento.

Aplique também os filtros de camiseta e marca Roslyn no formulário. A URL passa a guardar o termo e os filtros. Atualize a aba e confira o mesmo produto. Clique na camiseta, confira o título da página e use o botão Voltar do navegador para recuperar a consulta. O produto ausente imprime `404` no terminal. Uma busca válida sem correspondências devolve uma lista vazia com `200`.

### 2. Confira a segunda página

No seed de 12 produtos, abra `http://127.0.0.1:5115/?page=2`. A página indica que não há produtos nessa posição e oferece `Anterior`. Depois, insira as duas amostras do exercício 2 do capítulo 5. Abra a vitrine, clique em **Próxima** e confira as duas amostras. Volte com **Anterior** e remova as amostras com o comando daquele capítulo antes do teste seguinte.

### 3. Rode a verificação do navegador no Docker

O Playwright usa um Chromium de verdade. O container de teste acessa o storefront pelo nome do serviço na rede do Compose. Ele lê o workspace e escreve os artefatos temporários em `/tmp` no container. A versão da imagem corresponde ao pacote declarado no capítulo 6. [Playwright com Docker](https://playwright.dev/docs/docker)

```bash
mkdir -p tests/e2e
```

**Arquivo `compose.browser.yaml`**

```yaml
services:
  browser:
    image: mcr.microsoft.com/playwright:v1.66.0-noble
    working_dir: /workspace
    environment:
      ESHOP_URL: http://storefront:3000
    volumes:
      - .:/workspace:ro
    init: true
    ipc: host
    command: ["node", "node_modules/@playwright/test/cli.js", "test"]
```

**Arquivo `playwright.config.ts`**

```typescript
import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: 'tests/e2e',
  outputDir: '/tmp/eshop-playwright',
  reporter: 'list',
  use: {
    baseURL: process.env.ESHOP_URL ?? 'http://127.0.0.1:5115',
    browserName: 'chromium',
  },
})
```

**Arquivo `tests/e2e/catalog.spec.ts`**

```typescript
import { expect, test } from '@playwright/test'

test.describe('sem JavaScript', () => {
  test.use({ javaScriptEnabled: false })

  test('renderiza o catálogo e aceita um GET do formulário', async ({ page }) => {
    const response = await page.goto('/')
    expect(response?.status()).toBe(200)
    await expect(page.getByRole('heading', { name: 'Catálogo', exact: true })).toBeVisible()
    await expect(page.getByRole('heading', { name: 'Roslyn Red T-Shirt' })).toBeVisible()
    expect((await page.request.get('/catalog/7.png')).headers()['content-type']).toContain('image/png')
    await page.getByRole('searchbox', { name: 'Buscar' }).fill('roslyn')
    await page.getByRole('button', { name: 'Aplicar filtros' }).click()
    await expect(page.getByText('2 produtos', { exact: true })).toBeVisible()
    await page.goto('/?q=roslyn&category=Camiseta&brand=Roslyn')
    await expect(page.getByLabel('Categoria')).toHaveValue('Camiseta')
    await expect(page.getByLabel('Marca')).toHaveValue('Roslyn')
  })
})

test('hidrata, filtra, recarrega e abre o detalhe', async ({ page }) => {
  const documents: string[] = []
  page.on('request', (request) => {
    if (request.isNavigationRequest() && request.resourceType() === 'document') documents.push(request.url())
  })
  await page.goto('/')
  await page.getByRole('searchbox', { name: 'Buscar' }).fill('roslyn')
  await page.getByLabel('Categoria').selectOption('Camiseta')
  await page.getByLabel('Marca').selectOption('Roslyn')
  await page.getByRole('button', { name: 'Aplicar filtros' }).click()
  await expect(page).toHaveURL((url) => url.searchParams.get('q') === 'roslyn' &&
    url.searchParams.get('category') === 'Camiseta' && url.searchParams.get('brand') === 'Roslyn')
  await expect(page.getByText('1 produto', { exact: true })).toBeVisible()
  expect(documents).toHaveLength(1)

  await page.reload()
  await expect(page.getByRole('searchbox', { name: 'Buscar' })).toHaveValue('roslyn')
  await expect(page.getByLabel('Categoria')).toHaveValue('Camiseta')
  await expect(page.getByLabel('Marca')).toHaveValue('Roslyn')
  await page.getByRole('link', { name: /Roslyn Red T-Shirt/ }).click()
  await expect(page).toHaveURL(/\/produto\/7$/)
  await expect(page.getByRole('heading', { name: 'Roslyn Red T-Shirt', level: 1 })).toBeVisible()
  await expect(page).toHaveTitle(/Roslyn Red T-Shirt/)
})

test('recupera da página vazia e diferencia um detalhe ausente', async ({ page }) => {
  await page.goto('/?page=2')
  await expect(page.getByRole('heading', { name: 'Nenhum produto nesta página' })).toBeVisible()
  await page.getByRole('link', { name: 'Anterior' }).click()
  await expect(page.getByText('12 produtos', { exact: true })).toBeVisible()
  const response = await page.goto('/produto/999999')
  expect(response?.status()).toBe(404)
  await expect(page.getByRole('heading', { name: 'Página não encontrada' })).toBeVisible()
})
```

```bash
./m npm ci --no-fund
docker compose -f compose.yaml -f compose.browser.yaml run --rm --no-deps browser
```

O primeiro cenário usa o catálogo com JavaScript desabilitado. O segundo distingue a navegação hidratada de um reload contando requisições de documento antes de recarregar de propósito. O terceiro verifica a página vazia e o detalhe ausente como situações diferentes. Em outro projeto, escolha verificações que cumpram o mesmo papel. Confirme que a pessoa consegue completar a tarefa, que o estado sobrevive a um link e que o servidor sinaliza a causa certa quando a operação falha.

## Confira e guarde

Rode `docker compose down` e mantenha o volume. Você consegue seguir a busca da URL até o PostgreSQL e de volta ao HTML. No próximo capítulo, a loja começa a guardar um carrinho para quem ainda está navegando sem conta.

[Voltar ao capítulo 7](07%20-%20Catalogo%20renderizado%20no%20servidor.md) · [Sumário](Sum%C3%A1rio.md) · [Próximo capítulo · Carrinho anônimo](09%20-%20Carrinho%20anonimo.md)
