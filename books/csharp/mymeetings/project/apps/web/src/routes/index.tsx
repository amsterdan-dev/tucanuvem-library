import { Link, createFileRoute, useRouter } from '@tanstack/solid-router'
import { ArrowRight, ArrowUpRight, RefreshCw, Search, UsersRound } from 'lucide-solid'
import { For, Show, createMemo, createSignal } from 'solid-js'
import { loadGroups } from '../api/queries'
import { createAction } from '../components/action'
import { Empty, FormError, Location } from '../components/ui'

export const Route = createFileRoute('/')({
  loader: ({ context }) => context.session?.canBrowse ? loadGroups() : [],
  component: Home,
})

function Home() {
  const context = Route.useRouteContext()
  const groups = Route.useLoaderData()
  const router = useRouter()
  const refresh = createAction()
  const [search, setSearch] = createSignal('')
  const filter = createMemo(() => {
    const term = searchable(search().trim())
    return groups().filter(group =>
      [group.name, group.description, group.locationCity, group.locationCountryCode]
        .some(value => value != null && searchable(value).includes(term)),
    )
  })

  return <div class="wrap page">
    <Show when={context().session} fallback={<GuestHero />}>
      <Show when={context().session?.canBrowse} fallback={
        <div class="welcome">
          <h1>Área de administração</h1>
          <p>Consulte a fila de propostas e decida quais grupos serão abertos para a comunidade.</p>
          <Show when={context().session?.canReview}>
            <Link class="button primary" to="/administracao">Revisar propostas <ArrowRight size={17} aria-hidden="true" /></Link>
          </Show>
        </div>
      }>
        <header class="directory-header">
          <div class="page-intro">
            <h1>Encontre seu grupo</h1>
            <p>Explore os grupos que já fazem parte da comunidade.</p>
          </div>
          <Show when={context().session?.canPropose}>
            <Link class="button primary" to="/propor">Propor grupo <ArrowRight size={17} aria-hidden="true" /></Link>
          </Show>
        </header>
        <div class="search-field">
          <Search size={18} aria-hidden="true" />
          <input type="search" aria-label="Buscar grupos" placeholder="Buscar por grupo ou cidade" value={search()}
            onInput={event => setSearch(event.currentTarget.value)} />
        </div>
        <div class="list-heading">
          <h2>Grupos da comunidade</h2>
          <button type="button" class="button secondary" disabled={refresh.busy()}
            onClick={() => void refresh.run(() => router.invalidate())}>
            <RefreshCw size={17} aria-hidden="true" /> Atualizar
          </button>
        </div>
        <FormError message={refresh.error()} />
        <div class="group-grid">
          <For each={filter()} fallback={
            <Empty title={search().trim() ? 'Nenhum grupo encontrado' : 'Os primeiros grupos ainda estão chegando'}>
              {search().trim() ? 'Tente outro nome ou cidade.' : 'Grupos aprovados aparecem aqui.'}
            </Empty>
          }>{group =>
            <Show when={group.id}>{id =>
              <Link class="group-card" to="/grupos/$groupId" params={{ groupId: id() }}>
                <div class="group-card-top">
                  <span class="illustration-icon"><UsersRound size={23} aria-hidden="true" /></span>
                  <ArrowUpRight size={20} aria-hidden="true" />
                </div>
                <h3>{group.name}</h3>
                <Location city={group.locationCity} country={group.locationCountryCode} />
                <p>{group.description}</p>
              </Link>
            }</Show>
          }</For>
        </div>
      </Show>
    </Show>
  </div>
}

function searchable(value: string) {
  return value.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLocaleLowerCase('pt-BR')
}

function GuestHero() {
  return <section class="hero">
    <div class="hero-copy">
      <span class="hero-mark"><UsersRound size={21} aria-hidden="true" /> Grupos e encontros</span>
      <h1>Boas conversas começam com um encontro.</h1>
      <p>Encontre pessoas com interesses em comum ou proponha um grupo para reunir a sua comunidade.</p>
      <div class="hero-actions">
        <Link class="button primary" to="/cadastro">Criar minha conta <ArrowRight size={18} aria-hidden="true" /></Link>
        <Link class="button secondary" to="/entrar">Já tenho conta</Link>
      </div>
    </div>
    <img class="hero-image" src="/encontro.webp" width="1200" height="900" fetchpriority="high"
      alt="Pessoas conversando ao redor de uma mesa em um café" />
  </section>
}
