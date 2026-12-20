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
  check(r,{'resposta útil':util})
}
function util(r){
  if(r.status!==200)return false
  const tipo=r.headers['Content-Type']||''
  if(caminho==='/'){
    const html=(r.body||'').replace(/<!--[^>]*-->/g,'')
    return tipo.includes('text/html') && html.includes('<h1>Tarefas</h1>') &&
      html.includes('<strong>Pintar a travessa</strong>') &&
      /<footer>Web v1 · API v[12] · app0[12]<\/footer>/.test(html)
  }
  if(!tipo.includes('application/json'))return false
  try{
    const d=r.json()
    if(!['app01','app02'].includes(d.no))return false
    if(caminho==='/api/espera')return true
    return d.app==='tarefas' && ['v1','v2'].includes(d.revisao) &&
      Array.isArray(d.itens) && d.itens.some(i=>i.id===1 && i.nome==='Pintar a travessa' && i.categoria==='Esmalte')
  }catch{return false}
}
export default function(){ler()}
