import { Link, createFileRoute, redirect } from '@tanstack/solid-router'
import { MailCheck } from 'lucide-solid'
import { Show, createSignal } from 'solid-js'
import { registerUser } from '../api/generated'
import { errorMessage } from '../api/http'
import { createAction } from '../components/action'
import { FormError, FormLayout } from '../components/ui'

export const Route = createFileRoute('/cadastro')({
  beforeLoad: ({ context }) => {
    if (context.session) throw redirect({ to: '/' })
  },
  component: Registration,
})

function Registration() {
  const action = createAction()
  const [recipient, setRecipient] = createSignal('')

  return <FormLayout title={recipient() ? 'Confira seu e-mail' : 'Crie sua conta'}
    intro={recipient() ? undefined : 'Use seu e-mail para participar dos grupos e propor encontros.'}>
    <Show when={!recipient()} fallback={
      <div class="success-panel" role="status">
        <MailCheck size={34} aria-hidden="true" />
        <p>Enviamos o link de confirmação para <strong>{recipient()}</strong>.</p>
        <Link class="button secondary" to="/entrar">Ir para o login</Link>
      </div>
    }>
      <form class="form-stack" onSubmit={event => {
        event.preventDefault()
        const form = new FormData(event.currentTarget)
        const email = String(form.get('email')).trim()
        void action.run(async () => {
          await registerUser({
            login: email, email, password: String(form.get('password')),
            firstName: String(form.get('firstName')).trim(),
            lastName: String(form.get('lastName')).trim(),
          })
          setRecipient(email)
        }, error => errorMessage(error, 'Não foi possível criar a conta. Confira os dados e tente novamente.'))
      }}>
        <div class="form-row">
          <label>Nome<input name="firstName" autocomplete="given-name" maxlength={50} required /></label>
          <label>Sobrenome<input name="lastName" autocomplete="family-name" maxlength={50} required /></label>
        </div>
        <label>E-mail<input name="email" type="email" autocomplete="username" maxlength={100} required /></label>
        <label>Senha<input name="password" type="password" autocomplete="new-password" minlength={8} maxlength={128} required />
          <span class="hint">Use pelo menos 8 caracteres.</span>
        </label>
        <FormError message={action.error()} />
        <button class="button primary" type="submit" disabled={action.busy()}>
          {action.busy() ? 'Criando conta…' : 'Criar conta'}
        </button>
      </form>
      <p class="form-footer">Já tem conta? <Link to="/entrar">Entrar</Link></p>
    </Show>
  </FormLayout>
}
