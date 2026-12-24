import { Link, createFileRoute, useRouter } from '@tanstack/solid-router'
import { For, Match, Show, Switch, createSignal } from 'solid-js'
import {
  confirmEmail, enableMfa, forgotPassword, login, loginMfa, logout, recoverMfa, register, resendConfirmation, resetPassword, setupMfa,
} from '../api/generated'
import type { AuthenticatorView } from '../api/generated'
import { errorMessage, success } from '../api/http'
import { loadSession, waitForCartWrites } from '../api/queries'
import { Notice, useInteractive } from '../components/ui'

type AccountSearch = { action?: 'confirm' | 'reset'; email?: string; token?: string; next?: 'checkout' | 'orders' }

type Mode = 'login' | 'register' | 'forgot' | 'resend' | 'mfa' | 'recover'

export const Route = createFileRoute('/conta')({
  validateSearch: (input: Record<string, unknown>): AccountSearch => ({
    action: input.action === 'confirm' || input.action === 'reset' ? input.action : undefined,
    email: typeof input.email === 'string' ? input.email : undefined,
    token: typeof input.token === 'string' ? input.token : undefined,
    next: input.next === 'checkout' || input.next === 'orders' ? input.next : undefined,
  }),
  loader: () => loadSession(),
  component: Account,
})

function Account() {
  const interactive = useInteractive()
  const router = useRouter()
  const navigate = Route.useNavigate()
  const session = Route.useLoaderData()
  const query = Route.useSearch()
  const [mode, setMode] = createSignal<Mode>('login')
  const [busy, setBusy] = createSignal(false)
  const [error, setError] = createSignal('')
  const [message, setMessage] = createSignal('')
  const [authenticator, setAuthenticator] = createSignal<AuthenticatorView>()
  const [recovery, setRecovery] = createSignal<string[]>([])
  const [loginEmail, setLoginEmail] = createSignal('')
  function switchMode(value: Mode) {
    setError('')
    setMessage('')
    setMode(value)
  }
  async function run(action: () => Promise<void>) {
    setBusy(true)
    setError('')
    setMessage('')
    try { await action() }
    catch (error) { setError(errorMessage(error)) }
    finally { setBusy(false) }
  }
  async function finishLogin() {
    await router.invalidate()
    if (query().next === 'checkout') await navigate({ to: '/checkout' })
    else if (query().next === 'orders') await navigate({ to: '/pedidos' })
    else setMessage('Você entrou na sua conta.')
  }
  async function send(event: SubmitEvent & { currentTarget: HTMLFormElement }) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const email = String(form.get('email') ?? '')
    const password = String(form.get('password') ?? '')
    const code = String(form.get('code') ?? '')
    await run(async () => {
      switch (mode()) {
        case 'register': setLoginEmail(email); setMessage(success(await register({ email, password })).detail); break
        case 'forgot': setLoginEmail(email); setMessage(success(await forgotPassword({ email })).detail); break
        case 'resend': setLoginEmail(email); setMessage(success(await resendConfirmation({ email })).detail); break
        case 'mfa': await waitForCartWrites(); await loginMfa({ code }); await finishLogin(); break
        case 'recover': await waitForCartWrites(); await recoverMfa({ code }); await finishLogin(); break
        case 'login':
          setLoginEmail(email)
          await waitForCartWrites()
          if (success(await login({ email, password })).requiresTwoFactor) switchMode('mfa')
          else await finishLogin()
          break
      }
    })
  }
  async function consumeLink(password?: string) {
    const { action, email, token, next } = query()
    if (!email || !token) return
    await run(async () => {
      const result = action === 'confirm' ? await confirmEmail({ email, token }) : await resetPassword({ email, token, password: password ?? null })
      setMessage(success(result).detail)
      setLoginEmail(email)
      await navigate({ to: '/conta', search: { next }, replace: true })
    })
  }
  return <section class="wrap section account">
    <h1>Conta</h1>
    <noscript>Ative JavaScript para entrar ou cadastrar uma conta.</noscript>
    <Notice error={error()} message={message()} />
    <Switch>
      <Match when={query().action === 'confirm' && query().token && query().email}>
        <div class="form-panel"><h2>Confirme seu e-mail</h2><p>{query().email}</p>
          <button class="button primary" disabled={!interactive() || busy()} onClick={() => void consumeLink()}>Confirmar e-mail</button></div>
      </Match>
      <Match when={query().action === 'reset' && query().token && query().email}>
        <form method="post" class="form-panel" onSubmit={(event) => {
          event.preventDefault()
          void consumeLink(String(new FormData(event.currentTarget).get('password')))
        }}><h2>Nova senha</h2>
          <label>Senha<input name="password" type="password" autocomplete="new-password" required minlength={12} maxlength={128} /></label>
          <button class="button primary" disabled={!interactive() || busy()}>Redefinir senha</button>
        </form>
      </Match>
      <Match when={session().signedIn}>
        <div class="form-panel">
          <h2>{session().email}</h2>
          <div class="actions">
            <Link class="button secondary" to="/pedidos">Seus pedidos</Link>
            <button class="button secondary" disabled={!interactive() || busy()} onClick={() => void run(async () => {
              await logout(); setRecovery([]); setAuthenticator(undefined); switchMode('login'); await router.invalidate()
            })}>Sair</button>
          </div>
        </div>
        <div class="form-panel mfa-panel">
          <h2>Verificação em duas etapas</h2>
          <Show when={session().mfaEnabled} fallback={
            <Show when={authenticator()} fallback={<form method="post" onSubmit={(event) => {
              event.preventDefault()
              const password = String(new FormData(event.currentTarget).get('password'))
              void run(async () => { setAuthenticator(success(await setupMfa({ password }))) })
            }}>
              <label>Confirme sua senha<input type="password" name="password" required autocomplete="current-password" /></label>
              <button class="button primary" disabled={!interactive() || busy()}>Configurar autenticador</button>
            </form>}>{(details) => <form method="post" onSubmit={(event) => {
              event.preventDefault()
              const code = String(new FormData(event.currentTarget).get('code'))
              void run(async () => {
                const result = success(await enableMfa({ code }))
                setRecovery(result.codes)
                setAuthenticator(undefined)
                await router.invalidate()
              })
            }}>
              <p>No autenticador, adicione uma conta e copie esta chave:</p>
              <code class="secret">{details().key}</code>
              <label>Código do autenticador<input name="code" autocomplete="one-time-code" inputmode="numeric" required /></label>
              <button class="button primary" disabled={!interactive() || busy()}>Ativar verificação</button>
            </form>}</Show>
          }><p>Ativa. Para administrar o catálogo, entre com a senha e um código do autenticador.</p></Show>
          <Show when={recovery().length}>
            <p>Guarde estes códigos de recuperação agora. Cada código pode ser usado uma vez.</p>
            <ul class="recovery"><For each={recovery()}>{(code) => <li><code>{code}</code></li>}</For></ul>
          </Show>
        </div>
      </Match>
      <Match when={true}>
        <form method="post" class="form-panel" onSubmit={(event) => void send(event)}>
          <h2>{({ login: 'Entre na loja', register: 'Criar conta', forgot: 'Recuperar senha', resend: 'Reenviar confirmação',
            mfa: 'Código do autenticador', recover: 'Código de recuperação' })[mode()]}</h2>
          <Show when={mode() === 'mfa' || mode() === 'recover'} fallback={
            <label>E-mail<input name="email" type="email" autocomplete="email" required maxlength={254} value={loginEmail()} /></label>
          }><label>Código<input name="code" autocomplete="one-time-code" inputmode={mode() === 'mfa' ? 'numeric' : 'text'} required /></label></Show>
          <Show when={mode() === 'login' || mode() === 'register'}>
            <label>Senha<input name="password" type="password" autocomplete={mode() === 'login' ? 'current-password' : 'new-password'}
              required minlength={mode() === 'register' ? 12 : 1} maxlength={128} /></label>
          </Show>
          <button class="button primary" disabled={!interactive() || busy()}>{busy() ? 'Aguarde…' : mode() === 'login' ? 'Entrar' : 'Continuar'}</button>
        </form>
        <div class="account-actions">
          <Show when={mode() === 'login'} fallback={<button class="text-button" disabled={!interactive()} onClick={() => switchMode('login')}>Voltar para entrar</button>}>
            <button class="text-button" disabled={!interactive()} onClick={() => switchMode('register')}>Criar conta</button>
            <button class="text-button" disabled={!interactive()} onClick={() => switchMode('forgot')}>Esqueci minha senha</button>
            <button class="text-button" disabled={!interactive()} onClick={() => switchMode('resend')}>Reenviar confirmação</button>
          </Show>
          <Show when={mode() === 'mfa'}><button class="text-button" disabled={!interactive()} onClick={() => switchMode('recover')}>Usar código de recuperação</button></Show>
        </div>
      </Match>
    </Switch>
  </section>
}
