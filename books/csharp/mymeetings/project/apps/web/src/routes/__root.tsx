import { HeadContent, Link, Outlet, Scripts, createRootRoute, useNavigate, useRouter } from '@tanstack/solid-router'
import { LogOut } from 'lucide-solid'
import { Show, Suspense } from 'solid-js'
import { HydrationScript } from 'solid-js/web'
import type { JSX } from 'solid-js'
import { signOut } from '../api/generated'
import { loadSession } from '../api/queries'
import { createAction } from '../components/action'
import { Brand, Empty, FormError } from '../components/ui'
import styles from '../styles.css?url'

export const Route = createRootRoute({
  beforeLoad: async () => ({ session: await loadSession() }),
  headers: () => ({ 'cache-control': 'private, no-store' }),
  head: () => ({
    meta: [
      { charSet: 'utf-8' },
      { name: 'referrer', content: 'same-origin' },
      { name: 'viewport', content: 'width=device-width, initial-scale=1' },
      { name: 'description', content: 'Encontre grupos e proponha encontros com o MyMeetings.' },
      { title: 'MyMeetings · Grupos e encontros' },
    ],
    links: [{ rel: 'stylesheet', href: styles }],
  }),
  shellComponent: Document,
  component: Layout,
  errorComponent: () => <main class="wrap page"><Empty title="O MyMeetings está temporariamente indisponível.">
    <a class="button primary" href="/">Tentar novamente</a>
  </Empty></main>,
  notFoundComponent: () => <section class="wrap page"><Empty title="Página não encontrada">
    <Link class="button primary" to="/">Voltar ao início</Link>
  </Empty></section>,
})

function Layout() {
  const context = Route.useRouteContext()
  const router = useRouter()
  const navigate = useNavigate()
  const action = createAction()

  return <>
    <a href="#principal" class="skip">Ir para o conteúdo</a>
    <header class="site-header">
      <div class="wrap header-inner">
        <Link to="/" class="home-link" aria-label="MyMeetings, início"><Brand /></Link>
        <nav aria-label="Menu principal" class="nav">
          <Show when={context().session?.canBrowse}><Link to="/">Grupos</Link></Show>
          <Show when={context().session?.canPropose}><Link to="/propostas">Minhas propostas</Link></Show>
          <Show when={context().session?.canReview}><Link to="/administracao">Administração</Link></Show>
          <Show when={context().session} fallback={<>
            <Link to="/entrar">Entrar</Link>
            <Link class="button primary nav-action" to="/cadastro">Criar conta</Link>
          </>}>{session =>
            <div class="account">
              <span class="account-name">{session().name}</span>
              <button class="icon-button" type="button" aria-label="Sair" title="Sair"
                disabled={action.busy()} onClick={() => void action.run(async () => {
                  await signOut()
                  await router.invalidate()
                  await navigate({ to: '/' })
                })}><LogOut size={18} aria-hidden="true" /></button>
            </div>
          }</Show>
        </nav>
      </div>
    </header>
    <main id="principal">
      <Show when={action.error()}><div class="wrap"><FormError message={action.error()} /></div></Show>
      <Outlet />
    </main>
    <footer class="wrap footer"><Link class="home-link" to="/" aria-label="MyMeetings, início"><Brand /></Link></footer>
  </>
}

function Document(props: { children: JSX.Element }) {
  return <html lang="pt-BR">
    <head><HydrationScript /><HeadContent /></head>
    <body><Suspense>{props.children}</Suspense><Scripts /></body>
  </html>
}
