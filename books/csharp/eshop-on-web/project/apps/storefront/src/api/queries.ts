import { createServerFn } from '@tanstack/solid-start'
import { getRequestHeader } from '@tanstack/solid-start/server'
import { backendOrigin } from './backend.server'
import { getAdminCatalog, getCart, getCatalog, getOrder, getOrders, getProduct, getSession } from './generated'
import type { GetCatalogParams } from './generated'
import { ShopHttpError, success } from './http'

function ssrOptions() {
  const cookie = getRequestHeader('cookie')
  return { shopOrigin: backendOrigin().origin, headers: cookie ? { cookie } : undefined }
}

async function permitted<T>(request: Promise<T>) {
  try { return await request }
  catch (error) {
    if (error instanceof ShopHttpError && (error.status === 401 || error.status === 403 || error.status === 404))
      return null
    throw error
  }
}

export const loadSession = createServerFn({ method: 'GET' }).handler(async () => success(await getSession(ssrOptions())))
export const loadCatalog = createServerFn({ method: 'GET' }).validator((data: GetCatalogParams) => data)
  .handler(async ({ data }) => success(await getCatalog(data, ssrOptions())))
export const loadProduct = createServerFn({ method: 'GET' }).validator((data: number) => data)
  .handler(async ({ data }) => {
    const result = await permitted(getProduct(data, ssrOptions()))
    return result ? success(result) : null
  })
// Only browser event handlers enqueue writes. The server never retains any cart data.
let cartWrites = Promise.resolve()
export function waitForCartWrites() { return cartWrites }
export function enqueueCartWrite(write: () => Promise<unknown>) {
  const next = cartWrites.then(write)
  cartWrites = next.then(() => undefined, () => undefined)
  return next
}

const readCart = createServerFn({ method: 'GET' }).handler(async () => success(await getCart(ssrOptions())))
export async function loadCart() {
  await waitForCartWrites()
  return readCart()
}

export const loadOrders = createServerFn({ method: 'GET' }).handler(async () => {
  const result = await permitted(getOrders(ssrOptions()))
  return result ? success(result) : null
})
export const loadOrder = createServerFn({ method: 'GET' }).validator((data: string) => data)
  .handler(async ({ data }) => {
    const result = await permitted(getOrder(data, ssrOptions()))
    return result ? success(result) : null
  })
export const loadAdminCatalog = createServerFn({ method: 'GET' }).validator((data: number) => data)
  .handler(async ({ data }) => {
    const result = await permitted(getAdminCatalog({ page: data }, ssrOptions()))
    return result ? success(result) : null
  })
