import { Link, createFileRoute, notFound, redirect, useRouter } from '@tanstack/solid-router'
import { For, Show, createSignal } from 'solid-js'
import { cancelOrder, payOrder } from '../api/generated'
import { ShopHttpError, errorMessage } from '../api/http'
import { loadOrder, loadSession } from '../api/queries'
import { money, orderDate, orderStatus } from '../components/format'
import { Notice } from '../components/ui'

export const Route = createFileRoute('/pedidos/$orderId')({
  beforeLoad: async () => {
    const session = await loadSession()
    if (!session.signedIn) throw redirect({ to: '/conta', search: { next: 'orders' } })
    return { sandboxPayments: session.sandboxPayments }
  },
  loader: async ({ params }) => {
    if (!/^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(params.orderId)) throw notFound()
    const order = await loadOrder({ data: params.orderId })
    if (!order) throw notFound()
    return order
  },
  component: Order,
})

function Order() {
  const order = Route.useLoaderData()
  const context = Route.useRouteContext()
  const router = useRouter()
  const [busy, setBusy] = createSignal(false)
  const [error, setError] = createSignal('')
  async function update(pay: boolean) {
    setBusy(true)
    setError('')
    try {
      if (pay) await payOrder(order().id)
      else await cancelOrder(order().id)
      await router.invalidate()
    } catch (error) {
      setError(errorMessage(error))
      if (error instanceof ShopHttpError && error.status === 409) await router.invalidate()
    } finally { setBusy(false) }
  }
  return <section class="wrap section">
    <Link to="/pedidos" class="back-link">← Seus pedidos</Link>
    <div class="section-heading"><div><h1>Pedido {order().id.slice(0, 8).toUpperCase()}</h1><p>{orderDate(order().placedAt)}</p></div>
      <span class="status-chip" data-status={order().status}>{orderStatus(order().status)}</span></div>
    <div class="two-columns">
      <div class="line-list"><For each={order().items}>{(item) => <article class="summary-row order-item">
        <span>{item.quantity} × {item.name}</span><strong>{money(item.unitPrice * item.quantity)}</strong>
      </article>}</For></div>
      <aside class="summary">
        <h2>Entrega</h2>
        <address>{order().recipient}<br />{order().street}<br />{order().city} · {order().postalCode}</address>
        <p class="total"><span>Total</span>{money(order().total)}</p>
        <Notice error={error()} />
        <Show when={order().status === 'AwaitingPayment'}>
          <div class="actions">
            <Show when={context().sandboxPayments}>
              <button class="button primary" disabled={busy()} onClick={() => void update(true)}>Simular pagamento</button>
            </Show>
            <button class="button secondary" disabled={busy()} onClick={() => void update(false)}>Cancelar pedido</button>
          </div>
        </Show>
      </aside>
    </div>
  </section>
}
