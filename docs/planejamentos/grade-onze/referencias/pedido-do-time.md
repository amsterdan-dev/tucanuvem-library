# Quando o corte pode começar?

Fonte do estudo interativo original sobre a escalação, o kit, a arte e a numeração. Para estudar fora do leitor, salve o conteúdo do bloco em `pedido-do-time.html` e abra o arquivo no navegador. A integração opcional com a sessão original só guarda a seleção quando a interface estiver disponível.

````html
<div id="tuca-time-lote">
  <h3>O time já pode mandar produzir?</h3>
  <div class="text-small text-muted">Cenário de planejamento · 10 conjuntos pagos</div>
  <div class="time-campo" aria-label="Nove uniformes de linha e um de goleiro" role="img"></div>
  <div class="viz-controls">
    <label class="form-label">Regra da confecção
      <select class="form-select" data-field="oferta">
        <option value="kit">Kit de 9 de linha + 1 goleiro</option>
        <option value="cor">Mínimo de 10 por cor</option>
      </select>
    </label>
    <label class="form-label">Aprovação do capitão
      <select class="form-select" data-field="arte">
        <option value="nova">Patrocinador mudou após o aceite</option>
        <option value="ok">Arte atual aprovada</option>
      </select>
    </label>
  </div>
  <label class="form-check">
    <input class="form-check-input" type="checkbox" data-field="numero">
    <span class="form-check-label">Dois atletas pediram a camisa 10</span>
  </label>
  <table class="table table-sm">
    <thead><tr><th>Conferência</th><th>Resultado</th></tr></thead>
    <tbody>
      <tr><th scope="row">Quantidade</th><td data-show="oferta"></td></tr>
      <tr><th scope="row">Numeração</th><td data-show="numero"></td></tr>
      <tr><th scope="row">Patrocínio</th><td data-show="arte"></td></tr>
    </tbody>
  </table>
  <div class="viz-row" aria-live="polite"><strong data-show="final"></strong></div>
  <div class="text-small text-muted">Premissas · Números exclusivos por atleta, material e horário reservados.</div>
</div>
<style>
#tuca-time-lote{display:grid;gap:12px}
#tuca-time-lote h3{padding-right:62px}
#tuca-time-lote .time-campo{display:grid;gap:9px;grid-template-columns:repeat(10,minmax(0,1fr));justify-items:center;padding:7px 0}
#tuca-time-lote .time-campo svg{display:block;width:100%;max-width:60px}
#tuca-time-lote .time-uniforme{text-align:center;min-width:0;color:var(--foreground)}
#tuca-time-lote [data-show=final]{font-weight:500}
@container (max-width:520px){#tuca-time-lote .time-campo{grid-template-columns:repeat(5,minmax(0,1fr))}}
@media(max-width:520px){#tuca-time-lote .time-campo{grid-template-columns:repeat(5,minmax(0,1fr))}}
</style>
<script>
(()=>{
  const root=document.getElementById('tuca-time-lote')
  const field=k=>root.querySelector('[data-field="'+k+'"]')
  const output=(k,v)=>{root.querySelector('[data-show="'+k+'"]').textContent=v}
  const grid=root.querySelector('.time-campo')
  const state=()=>({oferta:field('oferta').value,arte:field('arte').value,numero:field('numero').checked})
  function draw(){
    const {oferta,arte,numero}=state()
    const shirts=['02','03','04','05','06','07','08',numero?'10':'09','10','01']
    grid.replaceChildren()
    shirts.forEach((n,i)=>{
      const conflict=n==='10'&&numero
      const color=conflict?'var(--red)':i===9?'var(--viz-series-2)':'var(--viz-series-1)'
      const el=document.createElement('div')
      el.className='time-uniforme'
      el.innerHTML='<svg aria-hidden="true" viewBox="0 0 62 59"><path d="M20 3Q31 15 42 3L50 7L61 17L53 27L47 23V57H15V23L9 27L1 17L12 7Z" fill="color-mix(in srgb, '+color+' 27%,var(--background))" stroke="'+color+'" stroke-width="1.7" stroke-linejoin="round"/><text x="31" y="39" text-anchor="middle" fill="var(--foreground)" font-size="20" font-weight="500">'+n+'</text></svg><span class="text-small">'+(i===9?'Goleiro':'Linha')+'</span>'
      grid.append(el)
    })
    grid.setAttribute('aria-label','Nove de linha e um goleiro. Números '+shirts.join(', '))
    output('oferta',oferta==='kit'?'Atende à composição do kit':'Faltam 1 de linha e 9 de goleiro para os mínimos')
    output('numero',numero?'O capitão precisa resolver a disputa pela 10':'Dez números diferentes')
    output('arte',arte==='ok'?'Versão atual aprovada':'O capitão precisa aprovar a nova arte')
    const pendencias=Number(oferta!=='kit')+Number(numero)+Number(arte!=='ok')
    output('final',pendencias?'Produção em espera · '+pendencias+(pendencias===1?' pendência':' pendências'):'Lote liberado · 10 conjuntos')
  }
  function apply(st){
    const s=st?.privateContent
    field('oferta').value=s?.oferta==='cor'?'cor':'kit'
    field('arte').value=s?.arte==='ok'?'ok':'nova'
    field('numero').checked=s?.numero===true
    draw()
  }
  root.addEventListener('change',()=>{
    draw()
    window.openai?.setWidgetState?.({modelContent:{cenarioUniformes:state()},privateContent:state()}).catch(()=>{})
  })
  window.addEventListener('openai:set_globals',e=>{
    const g=e.detail?.globals
    if(g&&'widgetState' in g)apply(g.widgetState)
  })
  apply(window.openai?.widgetState)
})()
</script>
````
