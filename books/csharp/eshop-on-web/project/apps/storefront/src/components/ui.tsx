import { Asterisk, PackageOpen, ShoppingBag } from 'lucide-solid'
import { Show, createSignal, onMount } from 'solid-js'
import type { JSX } from 'solid-js'
import { addCartItem } from '../api/generated'
import { errorMessage } from '../api/http'

export function Brand() {
  return <span class="brand"><span class="brand-icon"><Asterisk size={25} strokeWidth={2.75} /></span> eShop<span class="brand-period">.</span></span>
}

export function Notice(props: { error?: string; message?: string }) {
  return <>
    <Show when={props.error}><p class="notice error" role="alert">{props.error}</p></Show>
    <Show when={props.message}><p class="notice" role="status">{props.message}</p></Show>
  </>
}

export function Empty(props: { title: string; children?: JSX.Element }) {
  return <section class="empty"><PackageOpen size={28} aria-hidden="true" /><h2>{props.title}</h2>{props.children}</section>
}

export function useInteractive() {
  const [interactive, setInteractive] = createSignal(false)
  onMount(() => setInteractive(true))
  return interactive
}

// Assigned only by browser click handlers. No session data lives on the SSR server.
let cartWrites = Promise.resolve()
function enqueueAdd(id: number) {
  const next = cartWrites.then(() => addCartItem(id))
  cartWrites = next.then(() => undefined, () => undefined)
  return next
}

export function AddToCart(props: { id: number; available: number }) {
  const interactive = useInteractive()
  const [busy, setBusy] = createSignal(false)
  const [error, setError] = createSignal('')
  const [added, setAdded] = createSignal(false)
  async function add() {
    setError('')
    setAdded(false)
    setBusy(true)
    try {
      await enqueueAdd(props.id)
      setAdded(true)
    } catch (error) { setError(errorMessage(error)) }
    finally { setBusy(false) }
  }
  return <div>
    <button class="button primary" disabled={!interactive() || busy() || !props.available} onClick={add}>
      <ShoppingBag size={17} aria-hidden="true" />{busy() ? 'Adicionando…' : props.available ? 'Adicionar ao carrinho' : 'Sem estoque'}
    </button>
    <Show when={added()}><span class="added" role="status">Adicionado</span></Show>
    <Show when={error()}><p class="small-error" role="alert">{error()}</p></Show>
  </div>
}
