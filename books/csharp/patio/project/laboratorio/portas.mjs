import {readFileSync} from 'node:fs'

const grupos = {
  base: {db:[], porta:['*:80:80/tcp','*:443:443/tcp','*:443:443/udp']},
  app: {api:[],web:[]},
  obs: {node:[],prom:['127.0.0.1:9090:9090/tcp'],grafana:['127.0.0.1:3300:3000/tcp']},
}
const alvo = process.argv[2]
const regra = grupos[alvo]
const {services} = JSON.parse(readFileSync(0, 'utf8'))
const iguais = (a,b)=>JSON.stringify(a.sort())===JSON.stringify(b.sort())
if (!regra || !iguais(Object.keys(regra),Object.keys(services))) throw Error('Conjunto inesperado de serviços')
for(const [nome, s] of Object.entries(services)){
  const portas = (s.ports ?? []).map(p=>(p.host_ip||'*')+':'+p.published+':'+p.target+'/'+p.protocol)
  if(s.network_mode || s.privileged || !iguais(portas,regra[nome])){
    console.error('Rever entrada de rede de '+nome)
    process.exit(4)
  }
  console.log(nome, portas.join(', ') || 'sem publicação')
}
