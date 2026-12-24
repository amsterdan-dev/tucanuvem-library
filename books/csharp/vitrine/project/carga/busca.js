import http from 'k6/http'
import exec from 'k6/execution'
import { Counter, Rate, Trend } from 'k6/metrics'

const boas = new Rate('boas')
const corretas = new Rate('corretas')
const tempos = new Trend('tempos', true)
const segunda = new Trend('segunda', true)
const n = new Counter('amostras')
const loja2 = new Counter('amostras_loja2')
const atrasos2 = new Counter('atrasos_loja2')
const porLoja = [1, 2].map(id => ({
  corretas: new Rate('corretas' + id),
  boas: new Rate('boas' + id)
}))
export const options = {
  scenarios: {
    busca: { executor: 'constant-arrival-rate', rate: 5, timeUnit: '1s',
      duration: '10s', preAllocatedVUs: 10, gracefulStop: '5s' }
  },
  thresholds: {
    amostras: ['count==50'], amostras_loja2: ['count==5'], dropped_iterations: ['count==0'],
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
      itens.every((p, j) => p.codigo === j + 1 && p.centavos === loja * 1000 + j + 1 &&
        (__ENV.NOVA === 'true'
          ? p.revisao === (loja === 1 ? [1, 4, 1, 7, 1][j] : 1)
          : p.revisao === undefined))
  } catch { ok = false }
  n.add(1)
  loja2.add(loja === 2 ? 1 : 0)
  atrasos2.add(loja === 2 && ms >= 250 ? 1 : 0)
  corretas.add(ok)
  const boa = ok && ms < 250
  boas.add(boa)
  porLoja[loja - 1].corretas.add(ok)
  porLoja[loja - 1].boas.add(boa)
  tempos.add(ms)
  if (loja === 2) segunda.add(ms)
}

export function handleSummary({ metrics: m }) {
  const resultado = {
    n: m.amostras.values.count, n2: m.amostras_loja2.values.count,
    atrasos2: m.atrasos_loja2.values.count, corretas: m.corretas.values.rate,
    boas: m.boas.values.rate, media: m.tempos.values.avg,
    p95: m.tempos.values['p(95)'], loja2: m.segunda.values.avg,
    corretas1: m.corretas1?.values.rate ?? null, boas1: m.boas1?.values.rate ?? null,
    corretas2: m.corretas2?.values.rate ?? null, boas2: m.boas2?.values.rate ?? null,
    perdidas: m.dropped_iterations.values.count
  }
  return { stdout: 'VITRINE ' + JSON.stringify(resultado) + '\n' }
}
