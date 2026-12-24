import { Link, createFileRoute, useRouter } from '@tanstack/solid-router'
import { Trash2 } from 'lucide-solid'
import { For, Show, createSignal } from 'solid-js'
import { setCartQuantity } from '../api/generated'
import { errorMessage } from '../api/http'
import { enqueueCartWrite, loadCart } from '../api/queries'
import { money } from '../components/format'
import { Empty, Notice } from '../components/ui'

export const Route = createFileRoute('/carrinho')({ loader: () => loadCart(), component: Cart })

function Cart() {
  const basket = Route.useLoaderData()
  const router = useRouter()
  const [busy, setBusy] = createSignal(false)
  const [error, setError] = createSignal('')
  async function update(id: number, quantity: number) {
    setBusy(true)
    setError('')
    try { await enqueueCartWrite(() => setCartQuantity(id, { quantity })); await router.invalidate() }
    catch (error) { setError(errorMessage(error)) }
    finally { setBusy(false) }
  }
  return <section class="wrap section">
    <Link to="/" hash="catalogo" class="back-link">← Continuar comprando</Link>
    <h1>Carrinho</h1><Notice error={error()} />
    <Show when={basket().items.length} fallback={<Empty title="Seu carrinho está vazio"><Link to="/" hash="catalogo">Ver catálogo</Link></Empty>}>
      <div class="two-columns">
        <div class="line-list">
          <For each={basket().items}>{(item) => <article class="line-item">
            <img src={item.image} alt="" width="72" height="72" />
            <div>
              <Link to="/produto/$productId" params={{ productId: String(item.productId) }}><strong>{item.name}</strong></Link>
              <p>{money(item.unitPrice)}</p>
              <Show when={!item.available}><p class="small-error">A quantidade solicitada ficou indisponível.</p></Show>
            </div>
            <form method="post" class="quantity" onSubmit={(event) => {
              event.preventDefault()
              const data = new FormData(event.currentTarget)
              void update(item.productId, Number(data.get('quantity')))
            }}>
              <label><span class="sr-only">Quantidade de {item.name}</span>
                <input name="quantity" type="number" min="1" max="20" required value={item.quantity} /></label>
              <button class="button secondary" disabled={busy()}>Atualizar</button>
              <button type="button" class="icon-button" disabled={busy()} aria-label={`Remover ${item.name}`}
                onClick={() => void update(item.productId, 0)}><Trash2 size={17} /></button>
            </form>
          </article>}</For>
        </div>
        <aside class="summary"><h2>Resumo</h2><p class="total"><span>Total</span>{money(basket().total)}</p>
          <Show when={basket().items.every((item) => item.available)}
            fallback={<p>Atualize os itens indisponíveis para continuar.</p>}>
            <Link to="/checkout" class="button primary">Ir para entrega</Link>
          </Show>
        </aside>
      </div>
    </Show>
  </section>
}
