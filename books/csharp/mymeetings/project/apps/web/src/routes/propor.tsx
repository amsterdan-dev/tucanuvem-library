import { Link, createFileRoute, redirect, useNavigate, useRouter } from '@tanstack/solid-router'
import { ArrowLeft, Send } from 'lucide-solid'
import { For } from 'solid-js'
import { submitProposal } from '../api/generated'
import { loadCountries } from '../api/queries'
import { createAction } from '../components/action'
import { errorMessage } from '../api/http'
import { FormError, FormLayout } from '../components/ui'

export const Route = createFileRoute('/propor')({
  beforeLoad: ({ context }) => {
    if (!context.session) throw redirect({ to: '/entrar' })
    if (!context.session.canPropose) throw redirect({ to: '/' })
  },
  loader: () => loadCountries(),
  component: Propose,
})

function Propose() {
  const countries = Route.useLoaderData()
  const router = useRouter()
  const navigate = useNavigate()
  const action = createAction()

  return <FormLayout title="Proponha um grupo"
    intro="Conte o que vai reunir as pessoas. A administração revisará sua proposta antes de publicar o grupo.">
    <form class="form-stack" onSubmit={event => {
      event.preventDefault()
      const form = new FormData(event.currentTarget)
      void action.run(async () => {
        await submitProposal({
          name: String(form.get('name')).trim(),
          description: String(form.get('description')).trim(),
          locationCity: String(form.get('city')).trim(),
          locationCountryCode: String(form.get('country')),
        })
        await router.invalidate()
        await navigate({ to: '/propostas' })
      }, error => errorMessage(error, 'Não foi possível enviar a proposta. Confira os dados e tente novamente.'))
    }}>
      <label>Nome do grupo<input name="name" maxlength={255} required /></label>
      <label>Descrição<textarea name="description" rows={4} maxlength={200} required /></label>
      <div class="form-row">
        <label>Cidade<input name="city" autocomplete="address-level2" maxlength={50} required /></label>
        <label>País<select name="country" autocomplete="country" required>
          <option value="">Selecione um país</option>
          <For each={countries()}>{country => <option value={country.code ?? ''}>{country.name}</option>}</For>
        </select></label>
      </div>
      <FormError message={action.error()} />
      <button class="button primary" type="submit" disabled={action.busy()}>
        <Send size={17} aria-hidden="true" /> {action.busy() ? 'Enviando…' : 'Enviar proposta'}
      </button>
      <Link class="back-link" to="/propostas"><ArrowLeft size={16} aria-hidden="true" /> Voltar às propostas</Link>
    </form>
  </FormLayout>
}
