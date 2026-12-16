import { Link, createFileRoute } from '@tanstack/solid-router'
import { ArrowDown, ArrowRight, Search } from 'lucide-solid'
import { For, Show } from 'solid-js'
import type { GetCatalogParams } from '../api/generated'
import { loadCatalog } from '../api/queries'
import { money } from '../components/format'
import { AddToCart, Empty } from '../components/ui'

export const Route = createFileRoute('/')({
  validateSearch: (raw: Record<string, unknown>): GetCatalogParams => ({
    q: text(raw.q, 120), category: text(raw.category, 80), brand: text(raw.brand, 80),
    page: Number.isSafeInteger(raw.page) && Number(raw.page) > 1 ? Number(raw.page) : undefined,
  }),
  loaderDeps: ({ search }) => search,
  loader: ({ deps }) => loadCatalog({ data: deps }),
  component: Catalog,
})

function text(value: unknown, max: number) {
  return typeof value === 'string' ? value.trim().slice(0, max) || undefined : undefined
}

function Catalog() {
  const catalog = Route.useLoaderData()
  const search = Route.useSearch()
  const navigate = Route.useNavigate()
  return <>
    <section class="wrap hero">
      <div>
        <span class="hero-kicker">Coleção da comunidade .NET</span>
        <h1>Algo de que<br />você gosta<span>.</span></h1>
        <p>Camisetas, moletons e acessórios para quem gosta de criar com .NET.</p>
        <a class="button hero-button" href="#catalogo">Ver catálogo <ArrowDown size={17} aria-hidden="true" /></a>
      </div>
      <div class="hero-photo" aria-hidden="true"><img src="/catalog/1.png" alt="" fetchpriority="high" /></div>
    </section>
    <section class="wrap section" id="catalogo">
      <div class="section-heading"><h2>Catálogo</h2><p>{catalog().count} {catalog().count === 1 ? 'produto' : 'produtos'}</p></div>
      <form class="filters" role="search" onSubmit={(event) => {
        event.preventDefault()
        const data = new FormData(event.currentTarget)
        void navigate({ search: {
          q: text(data.get('q'), 120), category: text(data.get('category'), 80), brand: text(data.get('brand'), 80),
        }, resetScroll: false, hash: 'catalogo' })
      }}>
        <label class="search-control"><span>Buscar</span><span class="with-icon"><Search size={17} aria-hidden="true" />
          <input name="q" type="search" placeholder="Buscar um produto" value={search().q ?? ''} maxlength={120} /></span></label>
        <label>Categoria<select name="category" value={search().category ?? ''}>
          <option value="">Todas as categorias</option>
          <For each={catalog().categories}>{(value) => <option value={value}>{value}</option>}</For>
        </select></label>
        <label>Marca<select name="brand" value={search().brand ?? ''}>
          <option value="">Todas as marcas</option>
          <For each={catalog().brands}>{(value) => <option value={value}>{value}</option>}</For>
        </select></label>
        <button class="button primary" type="submit">Aplicar filtros</button>
        <Show when={search().q || search().brand || search().category}>
          <Link to="/" hash="catalogo" class="quiet-link">Limpar</Link>
        </Show>
      </form>
      <Show when={catalog().items.length} fallback={<Empty title="Nenhum produto encontrado"><Link to="/" hash="catalogo">Ver todos os produtos</Link></Empty>}>
        <div class="product-grid">
          <For each={catalog().items}>{(item) => <article class="product">
            <Link to="/produto/$productId" params={{ productId: String(item.id) }} class="product-image" aria-label={item.name}>
              <img src={item.image} alt={item.name} loading="lazy" width="300" height="300" />
            </Link>
            <div class="product-info">
              <p class="muted">{item.category} · {item.brand}</p>
              <Link to="/produto/$productId" params={{ productId: String(item.id) }}><h3>{item.name}</h3></Link>
              <p class="price">{money(item.price)}</p>
              <AddToCart id={item.id} available={item.available} />
            </div>
          </article>}</For>
        </div>
        <Show when={catalog().page > 1 || catalog().count > catalog().pageSize}>
          <nav class="pagination" aria-label="Páginas do catálogo">
            <Show when={catalog().page > 1}><Link to="/" hash="catalogo" search={{ ...search(), page: catalog().page - 1 }}>Anterior</Link></Show>
            <span>Página {catalog().page}</span>
            <Show when={catalog().page * catalog().pageSize < catalog().count}>
              <Link to="/" hash="catalogo" search={{ ...search(), page: catalog().page + 1 }}>Próxima <ArrowRight size={16} /></Link>
            </Show>
          </nav>
        </Show>
      </Show>
    </section>
  </>
}
