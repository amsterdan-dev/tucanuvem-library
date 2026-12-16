import { Link, createFileRoute, redirect } from '@tanstack/solid-router'
import { ArrowRight } from 'lucide-solid'
import { For, Show } from 'solid-js'
import { loadOrders } from '../api/queries'
import { money, orderDate, orderStatus } from '../components/format'
import { Empty } from '../components/ui'

export const Route = createFileRoute('/pedidos/')({
  loader: async () => {
    const orders = await loadOrders()
    if (!orders) throw redirect({ to: '/conta', search: { next: 'orders' } })
    return orders
  },
  component: Orders,
})

function Orders() {
  const orders = Route.useLoaderData()
  return <section class="wrap section">
    <h1>Seus pedidos</h1>
    <Show when={orders().length} fallback={<Empty title="Você ainda não tem pedidos"><Link to="/">Ver catálogo</Link></Empty>}>
      <div class="line-list">
        <For each={orders()}>{(order) => <Link class="order-row" to="/pedidos/$orderId" params={{ orderId: order.id }}>
          <div><strong>Pedido {order.id.slice(0, 8).toUpperCase()}</strong><p>{orderDate(order.placedAt)}</p></div>
          <span class="status-chip" data-status={order.status}>{orderStatus(order.status)}</span>
          <strong>{money(order.total)}</strong><ArrowRight size={18} aria-hidden="true" />
        </Link>}</For>
      </div>
    </Show>
  </section>
}
