import { Link, createFileRoute, redirect, useRouter } from '@tanstack/solid-router'
import { Plus, RefreshCw } from 'lucide-solid'
import { For, Show } from 'solid-js'
import { loadGroups, loadMyProposals } from '../api/queries'
import { createAction } from '../components/action'
import { Empty, FormError, Location, ProposalDate, ProposalStatus } from '../components/ui'

export const Route = createFileRoute('/propostas')({
  beforeLoad: ({ context }) => {
    if (!context.session) throw redirect({ to: '/entrar' })
    if (!context.session.canPropose) throw redirect({ to: '/' })
  },
  loader: async ({ context }) => {
    const [proposals, groups] = await Promise.all([
      loadMyProposals(),
      context.session?.canBrowse ? loadGroups() : [],
    ])
    return { proposals, published: groups.map(group => group.id) }
  },
  component: Proposals,
})

function Proposals() {
  const data = Route.useLoaderData()
  const router = useRouter()
  const refresh = createAction()
  return <section class="wrap page">
    <header class="directory-header">
      <div class="page-intro">
        <h1>Minhas propostas</h1>
        <p>Acompanhe os grupos que você enviou para análise.</p>
      </div>
      <div class="actions">
        <button type="button" class="button secondary" disabled={refresh.busy()}
          onClick={() => void refresh.run(() => router.invalidate())}>
          <RefreshCw size={17} aria-hidden="true" /> Atualizar
        </button>
        <Link class="button primary" to="/propor"><Plus size={18} aria-hidden="true" /> Propor grupo</Link>
      </div>
    </header>
    <FormError message={refresh.error()} />
    <div class="proposal-list">
      <For each={data().proposals} fallback={<Empty title="Você ainda não enviou propostas">
        <Link to="/propor">Propor meu primeiro grupo</Link>
      </Empty>}>{proposal =>
        <article class="proposal-card">
          <div>
            <h2>{proposal.name}</h2>
            <p>{proposal.description}</p>
            <div class="metadata-row">
              <Location city={proposal.locationCity} country={proposal.locationCountryCode} />
              <ProposalDate date={proposal.proposalDate} />
            </div>
          </div>
          <div class="proposal-side">
            <ProposalStatus code={proposal.statusCode} />
            <Show when={proposal.statusCode === 'Accepted' && proposal.id}>{id =>
              <Show when={data().published.includes(id())} fallback={<span class="metadata">Publicando grupo…</span>}>
                <Link to="/grupos/$groupId" params={{ groupId: id() }}>Ver grupo</Link>
              </Show>
            }</Show>
          </div>
        </article>
      }</For>
    </div>
  </section>
}
