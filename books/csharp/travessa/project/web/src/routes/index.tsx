import { createFileRoute } from '@tanstack/solid-router'
import { createServerFn } from '@tanstack/solid-start'
import { createSignal, For, Show } from 'solid-js'

type Lista = {app:string, no:string, revisao:string, itens:{id:number,nome:string,categoria:string,anexo:boolean}[]}
const carregar = createServerFn({method:'GET'}).handler(async () => {
  const r = await fetch(process.env.API_INTERNA + '/api/itens', {signal:AbortSignal.timeout(4000)})
  if (!r.ok) throw new Error('Falha ao consultar itens')
  const lista: Lista = await r.json()
  if (lista.app !== process.env.APP || lista.no !== (process.env.NO ?? 'app01')) throw new Error('Destino incorreto')
  return {...lista, web: process.env.REVISAO ?? 'local', bancada: lista.no}
})
export const Route = createFileRoute('/')({
  loader: () => carregar(),
  component: Inicio,
  errorComponent: () => <main><h1>Lista indisponível</h1><p>Consulte a prontidão da API.</p></main>
})

function Inicio() {
  const dados = Route.useLoaderData()
  const [aviso, mostrar] = createSignal('')
  const [ocupado, enviar] = createSignal(false)
  async function criar(form: HTMLFormElement) {
    const campos = new FormData(form)
    enviar(true)
    try {
      const r = await fetch('/api/itens',{method:'POST',headers:{'Content-Type':'application/json'},
        body: JSON.stringify({nome:campos.get('nome'),categoria:campos.get('categoria')})})
      if (r.status !== 201) throw new Error()
      location.reload()
    } catch { mostrar('Confira a lista antes de tentar novamente.'); enviar(false) }
  }
  return <main>
    <header>ATELIÊ · TRAVESSA</header>
    <h1>{dados().app === 'tarefas' ? 'Tarefas' : 'Catálogo'}</h1>
    <form onSubmit={e=>{e.preventDefault(); void criar(e.currentTarget)}}>
      <label>Nome<input name="nome" maxlength="90" required/></label>
      <label>Categoria<input name="categoria" maxlength="40" required/></label>
      <button disabled={ocupado()}>Adicionar</button>
    </form>
    <p role="status">{aviso()}</p>
    <ul><For each={dados().itens} fallback={<li>A lista está vazia.</li>}>{item=>
      <li><strong>{item.nome}</strong><span>{item.categoria}</span>
      <Show when={item.anexo}><a href={'/api/itens/'+item.id+'/arquivo'}>Anexo</a></Show></li>
    }</For></ul>
    <footer>Web {dados().web} · API {dados().revisao} · {dados().bancada}</footer>
  </main>
}
