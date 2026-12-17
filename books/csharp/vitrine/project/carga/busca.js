import http from 'k6/http'
import exec from 'k6/execution'
import { Counter, Rate, Trend } from 'k6/metrics'

const boas = new Rate('boas')
const corretas = new Rate('corretas')
const tempos = new Trend('tempos', true)
const segunda = new Trend('segunda', true)
const n = new Counter('amostras')
export const options = {
  scenarios: {
    busca: { executor: 'constant-arrival-rate', rate: 5, timeUnit: '1s',
      duration: '10s', preAllocatedVUs: 10, gracefulStop: '5s' }
  },
  thresholds: {
    amostras: ['count==50'], dropped_iterations: ['count==0'],
    corretas: ['rate==1'], boas: ['rate>=0.99'], tempos: ['p(95)<250']
  }
}

export default function () {
  const i = exec.scenario.iterationInTest
  if (i >= 50) return
  const loja = i % 10 === 0 ? 2 : 1
  const inicio = Date.now()
  const r = http.get(__ENV.ALVO + '/busca/' + loja, { timeout: '3s' })
  const ms = Date.now() - inicio
  let ok = false
  try {
    const itens = r.json()
    ok = r.status === 200 && Array.isArray(itens) && itens.length === 5 &&
      itens.every((p, j) => p.codigo === j + 1 && p.centavos === loja * 1000 + j + 1)
  } catch { ok = false }
  n.add(1)
  corretas.add(ok)
  boas.add(ok && ms < 250)
  tempos.add(ms)
  if (loja === 2) segunda.add(ms)
}

export function handleSummary({ metrics: m }) {
  const resultado = {
    n: m.amostras.values.count, corretas: m.corretas.values.rate,
    boas: m.boas.values.rate, media: m.tempos.values.avg,
    p95: m.tempos.values['p(95)'], loja2: m.segunda.values.avg,
    perdidas: m.dropped_iterations.values.count
  }
  return { stdout: 'VITRINE ' + JSON.stringify(resultado) + '\n' }
}
