import {readFileSync} from 'node:fs'
import assert from 'node:assert/strict'
const chave = readFileSync('/senha','utf8').trim()
const painel = JSON.parse(readFileSync('/paineis/patio.json','utf8'))
const url = 'http://127.0.0.1:3300/api/dashboards/uid/patio-vps'
for(let i=0; i<30; i++){
  try {
    const r = await fetch(url,{headers:{authorization:'Basic '+Buffer.from('admin:'+chave).toString('base64')}})
    if(r.ok && (await r.json()).dashboard.panels.length===8){console.log('Grafana: 8 painéis');break}
  } catch {}
  if(i===29)throw Error('Painel indisponível')
  await new Promise(r=>setTimeout(r,1000))
}
for(const p of painel.panels){
  const q = p.targets[0].expr
  const url = 'http://127.0.0.1:9090/api/v1/query?query='+encodeURIComponent(q)
  const r = await (await fetch(url)).json()
  assert.equal(r.status,'success')
  const series = r.data.result
  console.log(p.title,series.length,series.map(s=>s.value[1]).join(','))
  assert.ok(series.length>0 && series.every(s=>Number.isFinite(+s.value[1])))
  if(q.includes('patio_')) assert.equal(series.filter(s=>Number.isFinite(+s.value[1])).length,2)
  if(q==='up') assert.ok(series.length===3 && series.every(s=>s.value[1]==='1'))
}
