import assert from 'node:assert/strict'
const ler=async url=>(await fetch('http://127.0.0.1:'+url)).json()
let spans=[]
for(let i=0;i<15;i++){
  await new Promise(r=>setTimeout(r,1000))
  try{
    const t=await ler('16686/api/traces/'+process.argv[2])
    spans=t.data[0].spans
    if(spans.length>=2)break
  }catch{}
}
assert.ok(spans.length>=2)
for(const s of spans)console.log(s.operationName,s.duration/1000,'ms',s.traceID)
assert.ok(spans.some(s=>s.tags.some(t=>t.key.startsWith('db.'))))
for(const expr of ['up','patio_conexoes','patio_http_seconds_count','patio_erros_total']){
  const r=await ler('9090/api/v1/query?query='+encodeURIComponent(expr))
  assert.equal(r.data.result.length,2)
  console.log(expr,r.data.result.map(x=>x.metric.app+'='+x.value[1]))
  if(expr==='up')assert.ok(r.data.result.every(x=>x.value[1]==='1'))
}
