import http from 'k6/http'
import { check } from 'k6'
const rotas={api:'/api/itens',web:'/',lenta:'/api/espera'}
const caminho=rotas[__ENV.ROTA || 'api']
if(typeof caminho!=='string') throw new Error('Rota inválida')
const endereco=__ENV.PERFIL==='vm'?'10.77.40.10':'127.0.0.1'
export const options={
  hosts:{'travessa.test':endereco},maxRedirects:0,
  scenarios:{amostra:{executor:'constant-arrival-rate',rate:3,timeUnit:'1s',duration:'10s',
    preAllocatedVUs:3,maxVUs:5,gracefulStop:'6s'}},
  summaryTrendStats:['med','p(95)','p(99)','max'],
  thresholds:{checks:['rate==1'],http_req_failed:['rate==0'],dropped_iterations:['count==0']}
}
function ler(){
  const r=http.get('https://travessa.test:8443'+caminho,{timeout:'5s',redirects:0})
  check(r,{'resposta útil':x=>x.status===200 && (caminho==='/api/espera' ||
    (x.body||'').includes('Pintar a travessa'))})
}
export default function(){ler()}
