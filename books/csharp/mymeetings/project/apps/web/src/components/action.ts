import { createSignal } from 'solid-js'
import { errorMessage } from '../api/http'

export function createAction() {
  const [busy, setBusy] = createSignal(false)
  const [error, setError] = createSignal('')

  async function run(action: () => Promise<unknown>, message?: (error: unknown) => string) {
    if (busy()) return
    setBusy(true)
    setError('')
    try {
      await action()
    } catch (failure) {
      setError(message ? message(failure) : errorMessage(failure))
    } finally {
      setBusy(false)
    }
  }

  return { busy, error, run }
}
