import { Link, createFileRoute, redirect, useNavigate, useRouter } from '@tanstack/solid-router'
import { ArrowRight } from 'lucide-solid'
import { ApiError, errorMessage } from '../api/http'
import { signIn } from '../api/generated'
import { createAction } from '../components/action'
import { FormError, FormLayout } from '../components/ui'

export const Route = createFileRoute('/entrar')({
  beforeLoad: ({ context }) => {
    if (context.session) throw redirect({ to: '/' })
  },
  component: Login,
})

function Login() {
  const action = createAction()
  const router = useRouter()
  const navigate = useNavigate()

  return <FormLayout title="Entrar no MyMeetings">
    <form class="form-stack" onSubmit={event => {
      event.preventDefault()
      const form = new FormData(event.currentTarget)
      void action.run(async () => {
        await signIn({ login: String(form.get('email')).trim(), password: String(form.get('password')) })
        await router.invalidate()
        await navigate({ to: '/' })
      }, error => error instanceof ApiError && error.status === 401
        ? 'Confira o e-mail e a senha. Se acabou de criar a conta, confirme o cadastro pelo e-mail.'
        : errorMessage(error, 'Não foi possível entrar. Tente novamente.'))
    }}>
      <label>E-mail<input name="email" type="email" autocomplete="username" maxlength={100} required /></label>
      <label>Senha<input name="password" type="password" autocomplete="current-password" required /></label>
      <FormError message={action.error()} />
      <button class="button primary" type="submit" disabled={action.busy()}>
        {action.busy() ? 'Entrando…' : 'Entrar'} <ArrowRight size={17} aria-hidden="true" />
      </button>
    </form>
    <p class="form-footer">Ainda não tem conta? <Link to="/cadastro">Crie sua conta</Link></p>
  </FormLayout>
}
