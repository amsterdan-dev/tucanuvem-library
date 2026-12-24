import { Link, createFileRoute, redirect } from '@tanstack/solid-router'
import { For, Show, createSignal, onMount } from 'solid-js'
import { checkout, getCheckoutAttempt } from '../api/generated'
import type { CheckoutConflict, CheckoutSummary, OrderView } from '../api/generated'
import { ShopHttpError, errorMessage, success } from '../api/http'
import { loadCart, loadSession } from '../api/queries'
import { money } from '../components/format'
import { Notice } from '../components/ui'

export const Route = createFileRoute('/checkout')({
  beforeLoad: async () => {
    const session = await loadSession()
    if (!session.signedIn || !session.accountId) throw redirect({ to: '/conta', search: { next: 'checkout' } })
    return { accountId: session.accountId }
  },
  loader: () => loadCart(),
  component: Checkout,
})

function Checkout() {
  const basket = Route.useLoaderData()
  const navigate = Route.useNavigate()
  const context = Route.useRouteContext()
  const storageKey = () => `eshop.checkout.${context().accountId}`
  const [busy, setBusy] = createSignal(true)
  const [error, setError] = createSignal('')
  const [message, setMessage] = createSignal('')
  const [attempt, setAttempt] = createSignal<string>()
  const [updatedSummary, setUpdatedSummary] = createSignal<CheckoutSummary>()
  const summary = () => updatedSummary() ?? basket()

  onMount(async () => {
    const saved = pendingCheckout(storageKey())
    if (saved) {
      setAttempt(saved)
      await recover(saved)
    } else {
      setBusy(false)
    }
  })

  async function openOrder(order: OrderView) {
    const key = storageKey()
    await navigate({ to: '/pedidos/$orderId', params: { orderId: order.id } })
    pendingCheckout(key, null)
  }

  async function recover(requestId: string) {
    setBusy(true)
    setError('')
    setMessage('')
    try {
      await openOrder(success(await getCheckoutAttempt(requestId)))
    } catch (error) {
      if (error instanceof ShopHttpError && error.status === 404)
        setMessage('Ainda não há pedido confirmado para esta tentativa.')
      else
        setError(errorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  async function submit(event: SubmitEvent & { currentTarget: HTMLFormElement }) {
    event.preventDefault()
    if (busy()) return
    const form = new FormData(event.currentTarget)
    const requestId = attempt() ?? crypto.randomUUID()
    setAttempt(requestId)
    pendingCheckout(storageKey(), requestId)
    setBusy(true)
    setError('')
    setMessage('')
    try {
      await openOrder(success(await checkout({
        requestId, recipient: String(form.get('recipient')), street: String(form.get('street')),
        city: String(form.get('city')), postalCode: String(form.get('postalCode')),
        confirmedItems: summary().items.map(({ productId, quantity, unitPrice, name }) => ({ productId, quantity, unitPrice, name })),
      })))
    } catch (error) {
      if (error instanceof ShopHttpError && error.status === 409) {
        const conflict = error.data as CheckoutConflict | undefined
        if (conflict?.summary) {
          setUpdatedSummary(conflict.summary)
          setAttempt(undefined)
          pendingCheckout(storageKey(), null)
          setMessage(conflict.detail)
          return
        }
      }
      setError(errorMessage(error))
    } finally { setBusy(false) }
  }
  return <section class="wrap section">
    <Link to="/carrinho" class="back-link">← Carrinho</Link>
    <h1>Entrega</h1>
    <Notice error={error()} message={message()} />
    <Show when={attempt()}>{(id) =>
      <button class="button secondary" type="button" disabled={busy()} onClick={() => void recover(id())}>
        Verificar tentativa
      </button>
    }</Show>
    <Show when={summary().items.length} fallback={<p>Seu carrinho está vazio. Se você já enviou a reserva, consulte <Link to="/pedidos">seus pedidos</Link>.</p>}>
      <div class="two-columns">
        <form method="post" class="form-panel" onSubmit={(event) => void submit(event)}>
          <h2>Endereço</h2>
          <label>Nome de quem recebe<input name="recipient" autocomplete="name" required maxlength={120} /></label>
          <label>Rua, número e complemento<input name="street" autocomplete="street-address" required maxlength={220} /></label>
          <div class="field-row">
            <label>Cidade<input name="city" autocomplete="address-level2" required maxlength={100} /></label>
            <label>CEP<input name="postalCode" autocomplete="postal-code" required maxlength={24} /></label>
          </div>
          <p class="muted">O estoque fica reservado por 30 minutos enquanto o pedido aguarda pagamento.</p>
          <button class="button primary" disabled={busy()}>{busy() ? 'Reservando…' : updatedSummary() ? 'Confirmar resumo e criar pedido' : 'Reservar e criar pedido'}</button>
        </form>
        <aside class="summary"><h2>Resumo</h2>
          <For each={summary().items}>{(item) => <p class="summary-row"><span>{item.quantity} × {item.name}</span>{money(item.unitPrice * item.quantity)}</p>}</For>
          <p class="total"><span>Total</span>{money(summary().total)}</p>
        </aside>
      </div>
    </Show>
  </section>
}

function pendingCheckout(key: string, value?: string | null) {
  try {
    if (value === null) sessionStorage.removeItem(key)
    else if (value !== undefined) sessionStorage.setItem(key, value)
    else {
      const saved = sessionStorage.getItem(key)
      if (saved && /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(saved)) return saved
    }
  } catch {
    // Private browsing policies can disable storage. The live form still keeps its key.
  }
}
