import { Link, createFileRoute, redirect, useRouter } from '@tanstack/solid-router'
import { Check, RefreshCw, ShieldCheck } from 'lucide-solid'
import { For, Show, createMemo, createSignal } from 'solid-js'
import { approveProposal } from '../api/generated'
import { loadReviewQueue } from '../api/queries'
import { createAction } from '../components/action'
import { Empty, FormError, Location, ProposalDate, ProposalStatus } from '../components/ui'

export const Route = createFileRoute('/administracao')({
  beforeLoad: ({ context }) => {
    if (!context.session) throw redirect({ to: '/entrar' })
  },
  loader: ({ context }) => context.session?.canReview ? loadReviewQueue() : null,
  component: Review,
})

function Review() {
  const proposals = Route.useLoaderData()
  const router = useRouter()
  const action = createAction()
  const [pendingOnly, setPendingOnly] = createSignal(true)
  const [selected, setSelected] = createSignal<string>()
  const [notice, setNotice] = createSignal('')
  const visible = createMemo(() => (proposals() ?? []).filter(proposal => !pendingOnly() || proposal.statusCode === 'ToVerify'))

  return <section class="wrap page">
    <Show when={proposals() !== null} fallback={<Empty title="Acesso restrito">
      <p>Somente contas com permissão de aprovação podem revisar propostas.</p>
      <Link to="/">Voltar aos grupos</Link>
    </Empty>}>
      <header class="directory-header">
        <div class="page-intro">
          <span class="metadata"><ShieldCheck size={17} aria-hidden="true" /> Administração</span>
          <h1>Revisar propostas</h1>
          <p>Os grupos ficam visíveis para os membros após a aprovação.</p>
        </div>
        <button type="button" class="button secondary" disabled={action.busy()}
          onClick={() => void action.run(() => router.invalidate())}>
          <RefreshCw size={17} aria-hidden="true" /> Atualizar
        </button>
      </header>

      <div class="filter-bar" aria-label="Filtrar propostas">
        <button type="button" class="filter-button" aria-pressed={pendingOnly()} onClick={() => setPendingOnly(true)}>Pendentes</button>
        <button type="button" class="filter-button" aria-pressed={!pendingOnly()} onClick={() => setPendingOnly(false)}>Todas</button>
      </div>
      <FormError message={action.error()} />
      <Show when={notice()}><p class="feedback success" role="status">{notice()}</p></Show>
      <div class="proposal-list">
        <For each={visible()} fallback={<Empty title={pendingOnly() ? 'Nenhuma proposta pendente' : 'Nenhuma proposta recebida'} />}>
          {proposal =>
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
                <Show when={proposal.statusCode === 'ToVerify' && proposal.id}>{id =>
                  <Show when={selected() === id()} fallback={
                    <button type="button" class="button secondary" disabled={action.busy()}
                      onClick={() => setSelected(id())}>Aprovar</button>
                  }>
                    <div class="actions">
                      <button type="button" class="button secondary" disabled={action.busy()}
                        onClick={() => setSelected(undefined)}>Cancelar</button>
                      <button type="button" class="button primary" disabled={action.busy()} onClick={() => {
                        setNotice('')
                        void action.run(async () => {
                          await approveProposal(id())
                          setSelected(undefined)
                          setNotice('Proposta aprovada. O grupo aparecerá no catálogo em instantes.')
                          await router.invalidate()
                        })
                      }}><Check size={17} aria-hidden="true" /> Confirmar aprovação</button>
                    </div>
                  </Show>
                }</Show>
              </div>
            </article>
          }
        </For>
      </div>
    </Show>
  </section>
}
