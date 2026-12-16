import { HeadContent, Link, Outlet, Scripts, createRootRoute } from '@tanstack/solid-router'
import { ShoppingBag, UserRound } from 'lucide-solid'
import { Show, Suspense } from 'solid-js'
import { HydrationScript } from 'solid-js/web'
import type { JSX } from 'solid-js'
import { loadSession } from '../api/queries'
import { Brand, Empty } from '../components/ui'
import styles from '../styles.css?url'

export const Route = createRootRoute({
  loader: () => loadSession(),
  headers: () => ({ 'cache-control': 'private, no-store' }),
  head: () => ({
    meta: [
      { charSet: 'utf-8' },
      { name: 'referrer', content: 'same-origin' },
      { name: 'viewport', content: 'width=device-width, initial-scale=1' },
      { name: 'description', content: 'Loja de demonstração da comunidade .NET.' },
      { title: 'eShop · Loja da comunidade .NET' },
    ],
    links: [{ rel: 'stylesheet', href: styles }, { rel: 'icon', href: '/favicon.ico' }],
  }),
  shellComponent: Document,
  component: Layout,
  notFoundComponent: () => <div class="wrap section"><Empty title="Página não encontrada"><Link to="/">Ir para a loja</Link></Empty></div>,
  errorComponent: () => <div class="wrap section"><Empty title="A loja está temporariamente indisponível"><a href="/">Tentar novamente</a></Empty></div>,
})

function Layout() {
  const session = Route.useLoaderData()
  return <>
    <a href="#principal" class="skip">Ir para o conteúdo</a>
    <header class="top"><div class="wrap top-inner">
      <Link to="/" class="logo-link" aria-label="eShop, início"><Brand /></Link>
      <nav aria-label="Menu principal">
        <Show when={session()?.signedIn}><Link to="/pedidos">Pedidos</Link></Show>
        <Show when={session()?.admin}><Link to="/admin">Administração</Link></Show>
        <Link to="/conta"><UserRound size={18} aria-hidden="true" /><span>{session()?.signedIn ? 'Conta' : 'Entrar'}</span></Link>
        <Link to="/carrinho"><ShoppingBag size={18} aria-hidden="true" /><span>Carrinho</span></Link>
      </nav>
    </div></header>
    <main id="principal"><Outlet /></main>
    <footer class="footer"><div class="wrap"><Brand /><span>Loja de demonstração · Comunidade .NET</span></div></footer>
  </>
}

function Document(props: { children: JSX.Element }) {
  return <html lang="pt-BR">
    <head><HydrationScript /><HeadContent /></head>
    <body><Suspense>{props.children}</Suspense><Scripts /></body>
  </html>
}
