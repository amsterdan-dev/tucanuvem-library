import { Link, createFileRoute, notFound } from '@tanstack/solid-router'
import { loadProduct } from '../api/queries'
import { money } from '../components/format'
import { AddToCart } from '../components/ui'

export const Route = createFileRoute('/produto/$productId')({
  loader: async ({ params }) => {
    const id = Number(params.productId)
    if (!Number.isSafeInteger(id) || id < 1) throw notFound()
    const product = await loadProduct({ data: id })
    if (!product) throw notFound()
    return product
  },
  head: ({ loaderData }) => ({ meta: [{ title: loaderData ? `${loaderData.name} · eShop` : 'Produto · eShop' }] }),
  component: Product,
})

function Product() {
  const product = Route.useLoaderData()
  return <section class="wrap section">
    <Link to="/" hash="catalogo" class="back-link">← Catálogo</Link>
    <div class="product-detail">
      <div class="detail-image"><img src={product().image} alt={product().name} /></div>
      <div>
        <p class="muted">{product().category} · {product().brand}</p>
        <h1>{product().name}</h1>
        <p>{product().description}</p>
        <p class="price">{money(product().price)}</p>
        <AddToCart id={product().id} available={product().available} />
      </div>
    </div>
  </section>
}
