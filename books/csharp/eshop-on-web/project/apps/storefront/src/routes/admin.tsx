import { Link, createFileRoute, useRouter } from '@tanstack/solid-router'
import { For, Show, createSignal } from 'solid-js'
import type { CatalogItem, ProductInput } from '../api/generated'
import { createProduct, updateProduct } from '../api/generated'
import { errorMessage } from '../api/http'
import { loadAdminCatalog } from '../api/queries'
import { money } from '../components/format'
import { Empty, Notice } from '../components/ui'

export const Route = createFileRoute('/admin')({
  validateSearch: (input: Record<string, unknown>): { page?: number } => ({
    page: Number.isSafeInteger(input.page) && Number(input.page) > 1 ? Number(input.page) : undefined,
  }),
  loaderDeps: ({ search }) => search,
  loader: ({ deps }) => loadAdminCatalog({ data: deps.page ?? 1 }),
  component: Admin,
})

function Admin() {
  const catalog = Route.useLoaderData()
  const router = useRouter()
  const [selected, setSelected] = createSignal<CatalogItem | null | undefined>()
  const [busy, setBusy] = createSignal(false)
  const [message, setMessage] = createSignal('')
  const [error, setError] = createSignal('')
  async function save(event: SubmitEvent & { currentTarget: HTMLFormElement }) {
    event.preventDefault()
    const product = selected()
    const form = new FormData(event.currentTarget)
    const input: ProductInput = {
      name: String(form.get('name')), description: String(form.get('description')),
      category: String(form.get('category')), brand: String(form.get('brand')), image: String(form.get('image')),
      price: Number(form.get('price')), available: Number(form.get('available')), active: form.has('active'),
      revision: product?.revision ?? null,
    }
    setBusy(true)
    setError('')
    setMessage('')
    try {
      if (product) await updateProduct(product.id, input)
      else await createProduct(input)
      setSelected(undefined)
      await router.invalidate()
      setMessage('Produto salvo.')
    } catch (error) { setError(errorMessage(error)) }
    finally { setBusy(false) }
  }
  return <section class="wrap section">
    <h1>Administração do catálogo</h1>
    <Show when={catalog()} fallback={<Empty title="Acesso restrito"><Link to="/conta">Ver conta e configurar verificação em duas etapas</Link></Empty>}>{(page) =>
      <>
        <Notice error={error()} message={message()} />
        <div class="actions section-heading"><h2>Produtos</h2><button class="button primary" onClick={() => setSelected(null)}>Novo produto</button></div>
        <Show when={selected() !== undefined}>
          <form method="post" class="form-panel admin-editor" onSubmit={(event) => void save(event)}>
            <h2>{selected() ? 'Editar produto' : 'Novo produto'}</h2>
            <div class="field-row">
              <label>Nome<input name="name" required maxlength={120} value={selected()?.name ?? ''} /></label>
              <label>Categoria<input name="category" required maxlength={80} value={selected()?.category ?? ''} /></label>
            </div>
            <label>Descrição<textarea name="description" required maxlength={1500} value={selected()?.description ?? ''} /></label>
            <div class="field-row">
              <label>Marca<input name="brand" required maxlength={80} value={selected()?.brand ?? ''} /></label>
              <label>Imagem<select name="image" value={selected()?.image ?? '/catalog/1.png'}>
                <For each={Array.from({ length: 12 }, (_, index) => index + 1)}>
                  {(index) => <option value={`/catalog/${index}.png`}>Imagem {index}</option>}
                </For>
              </select></label>
            </div>
            <div class="field-row">
              <label>Preço em USD<input name="price" type="number" min="0" step="0.01" required value={selected()?.price ?? 0} /></label>
              <label>Quantidade em estoque<input name="available" type="number" min="0" max={Math.max(1_000_000, selected()?.available ?? 0)} required value={selected()?.available ?? 0} /></label>
            </div>
            <label class="checkbox"><input name="active" type="checkbox" checked={selected()?.active ?? true} /> Visível no catálogo</label>
            <div class="actions">
              <button class="button primary" disabled={busy()}>Salvar produto</button>
              <button type="button" class="button secondary" onClick={() => setSelected(undefined)}>Fechar</button>
            </div>
          </form>
        </Show>
        <div class="line-list"><For each={page().items}>{(product) => <article class="line-item">
          <img src={product.image} alt="" width="72" height="72" />
          <div><strong>{product.name}</strong><p>{money(product.price)} · {product.available} em estoque · {product.active ? 'Visível' : 'Oculto'}</p></div>
          <button class="button secondary" onClick={() => { setError(''); setSelected(product) }}>Editar</button>
        </article>}</For></div>
        <nav class="pagination" aria-label="Páginas da administração">
          <Show when={page().page > 1}><Link to="/admin" search={{ page: page().page - 1 }}>Anterior</Link></Show>
          <span>Página {page().page}</span>
          <Show when={page().page * page().pageSize < page().count}><Link to="/admin" search={{ page: page().page + 1 }}>Próxima</Link></Show>
        </nav>
      </>
    }</Show>
  </section>
}
