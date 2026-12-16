import { Link, createFileRoute } from '@tanstack/solid-router'
import { CircleCheck } from 'lucide-solid'
import { Show, createSignal } from 'solid-js'
import { confirmRegistration } from '../../api/generated'
import { errorMessage } from '../../api/http'
import { createAction } from '../../components/action'
import { FormError, FormLayout } from '../../components/ui'

export const Route = createFileRoute('/confirmar/$registrationId')({ component: Confirmation })

function Confirmation() {
  const params = Route.useParams()
  const action = createAction()
  const [confirmed, setConfirmed] = createSignal(false)
  const valid = () => /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i.test(params().registrationId)

  return <FormLayout title={confirmed() ? 'Cadastro confirmado' : 'Confirme seu cadastro'}>
    <Show when={valid()} fallback={<p>O link de confirmação é inválido. Confira o e-mail do cadastro.</p>}>
      <Show when={confirmed()} fallback={
        <div class="form-stack">
          <p>Confirme que este endereço de e-mail é seu para ativar a conta no MyMeetings.</p>
          <FormError message={action.error()} />
          <button class="button primary" type="button" disabled={action.busy()} onClick={() => void action.run(async () => {
            await confirmRegistration(params().registrationId)
            setConfirmed(true)
          }, error => errorMessage(error, 'Confira se o link é válido ou se a conta já foi confirmada.'))}>
            {action.busy() ? 'Confirmando…' : 'Confirmar meu cadastro'}
          </button>
        </div>
      }>
        <div class="success-panel" role="status">
          <CircleCheck size={34} aria-hidden="true" />
          <p>Você já pode entrar. A ativação da conta pode levar alguns segundos.</p>
          <Link class="button primary" to="/entrar">Ir para o login</Link>
        </div>
      </Show>
    </Show>
  </FormLayout>
}
