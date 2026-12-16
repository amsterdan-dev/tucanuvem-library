import { Link, createFileRoute, notFound, redirect } from '@tanstack/solid-router'
import { ArrowLeft, UsersRound } from 'lucide-solid'
import { loadGroup } from '../../api/queries'
import { Location } from '../../components/ui'

export const Route = createFileRoute('/grupos/$groupId')({
  beforeLoad: ({ context }) => {
    if (!context.session) throw redirect({ to: '/entrar' })
    if (!context.session.canBrowse) throw redirect({ to: '/' })
  },
  loader: async ({ params }) => {
    if (!/^[a-fA-F0-9-]{36}$/.test(params.groupId)) throw notFound()
    const group = await loadGroup({ data: params.groupId })
    if (!group) throw notFound()
    return group
  },
  component: Group,
})

function Group() {
  const group = Route.useLoaderData()
  return <article class="wrap page group-detail">
    <Link class="back-link" to="/"><ArrowLeft size={17} aria-hidden="true" /> Voltar aos grupos</Link>
    <header>
      <span class="illustration-icon"><UsersRound size={26} aria-hidden="true" /></span>
      <h1>{group().name}</h1>
      <Location city={group().locationCity} country={group().locationCountryCode} />
    </header>
    <section>
      <h2>Sobre o grupo</h2>
      <p>{group().description}</p>
    </section>
  </article>
}
