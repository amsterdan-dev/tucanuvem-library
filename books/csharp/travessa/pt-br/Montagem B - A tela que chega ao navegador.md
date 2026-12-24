# A tela que chega ao navegador

Uma resposta com status 200 pode conter só a moldura vazia da oficina. Abra a rota inicial e encontre um texto que deveria vir no HTML. Guarde-o como controle. Depois compare ver esse texto com receber a confirmação de uma gravação.

## Um ambiente que outro leitor consegue repetir

Grave o manifesto antes da instalação. Ele fixa os pacotes diretos. Cada pacote também faz pedidos próprios e a resolução desses pedidos pode mudar com o tempo. O arquivo de trava que vamos produzir guarda essas escolhas.

### Arquivo `web/package.json`

```json
{
  "name": "patio-web",
  "private": true,
  "type": "module",
  "scripts": {
    "build": "vite build",
    "dev": "vite",
    "check": "tsc --noEmit"
  },
  "dependencies": {
    "@tanstack/solid-router": "1.170.44",
    "@tanstack/solid-start": "1.170.1",
    "nitro": "3.0.261211-rc",
    "solid-js": "1.9.20"
  },
  "devDependencies": {
    "@types/node": "26.6.12",
    "typescript": "7.0.2",
    "vite": "8.4.2",
    "vite-plugin-solid": "2.11.17"
  }
}
```

## Reconstrua a lista de versões

Na raiz do projeto execute o comando abaixo. A imagem fixa a versão do npm. O instante UTC limita as versões consideradas às disponíveis naquele corte da edição. `--package-lock-only` pede apenas a trava, `--ignore-scripts` dispensa os scripts dos pacotes e o diretório gravável é só `web`. A consulta ao registro exige internet. O resultado esperado é `web/package-lock.json`.

```bash
docker run --rm --user "$(id -u):$(id -g)" -e HOME=/tmp \
  -v "$PWD/web:/work" -w /work node:26.14.0-alpine \
  npm install --package-lock-only --ignore-scripts --no-audit --no-fund \
  --before=2026-12-18T12:36:03Z
docker run --rm --network none -v "$PWD/web:/work:ro" -w /work \
  node:26.14.0-alpine sha256sum package-lock.json
```

Compare a primeira coluna com `3ded8ff67788696a8c9a245ffb3818dd6fc3a568dd887a8231c74cc6fe9165ac`. Se mudar, confira o manifesto, a imagem e o instante em uma pasta nova. Persistindo a divergência, registre-a e interrompa a reprodução exata. O registro pode mudar. A cópia pronta do livro conserva a trava desta edição. Não ajuste o resumo esperado para aceitar uma árvore desconhecida. O corte serve para repetir este exercício, não para decidir o que implantar em uma máquina pública.

## Quem entrega o documento

Siga o roteador até a página. Separe aquilo que o servidor pode preencher antes de enviar o HTML daquilo que depende de uma ação de quem abriu a página.

### Arquivo `web/tsconfig.json`

```json
{
  "compilerOptions": {
    "target":"ES2022","module":"ESNext","moduleResolution":"Bundler","strict":true,
    "jsx":"preserve","jsxImportSource":"solid-js","skipLibCheck":true,
    "types":["node","vite/client"],"noEmit":true
  },
  "include":["src","vite.config.ts"]
}
```

### Arquivo `web/vite.config.ts`

```typescript
import { tanstackStart } from '@tanstack/solid-start/plugin/vite'
import { nitro } from 'nitro/vite'
import { defineConfig } from 'vite'
import solid from 'vite-plugin-solid'
export default defineConfig({plugins:[tanstackStart(), nitro(), solid({ssr:true})]})
```

### Arquivo `web/src/router.tsx`

```tsx
import { createRouter } from '@tanstack/solid-router'
import { routeTree } from './routeTree.gen'

export function getRouter() {
  return createRouter({routeTree})
}
declare module '@tanstack/solid-router' {
  interface Register {router: ReturnType<typeof getRouter>}
}
```

### Arquivo `web/src/routes/__root.tsx`

```tsx
import { createRootRoute, HeadContent, Outlet, Scripts } from '@tanstack/solid-router'
import { HydrationScript } from 'solid-js/web'
import { Suspense } from 'solid-js'
import type { JSX } from 'solid-js'
import css from '../estilo.css?url'

export const Route = createRootRoute({
  head: () => ({meta:[{charSet:'utf-8'},{name:'viewport',content:'width=device-width, initial-scale=1'},{title:'Travessa · Ateliê'}],
    links:[{rel:'stylesheet',href:css}]}),
  shellComponent: Pagina,
  component: () => <Outlet/>
})
function Pagina(props: {children: JSX.Element}) {
  return <html lang="pt-BR"><head><HydrationScript/><HeadContent/></head>
    <body><Suspense>{props.children}</Suspense><Scripts/></body></html>
}
```

### Arquivo `web/src/routes/index.tsx`

```tsx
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
```

### Arquivo `web/src/estilo.css`

```css
body{margin:0;background:#fff9ec;color:#153b39;font:1rem/1.55 system-ui}
main{max-width:48rem;margin:6vh auto;padding:1rem}header{font-weight:bold;letter-spacing:.18em}
h1{font:italic bold 3rem Georgia;color:#9a3d27}ul{padding:0}form,li{display:flex;gap:1rem;align-items:end;flex-wrap:wrap}
label{flex:1 1 12rem}button,input{display:block;box-sizing:border-box;font:inherit;padding:.7rem;border:1px solid #245954;border-radius:.4rem}
input{width:100%}button{background:#164440;color:white;cursor:pointer}li{padding:1rem 0;border-bottom:1px solid #decfaf;overflow-wrap:anywhere}
li strong{flex:1}footer{font-size:.85rem;margin-top:3rem}a{color:#873522}
```

## Qual artefato vai para a rua

Procure o comando de instalação que consome a trava. A construção precisa das ferramentas de verificação. O processo que atende as visitas recebe a saída da construção.

### Arquivo `web/.dockerignore`

```text
node_modules
.output
.cache
.tanstack
.env*
dist
```

### Arquivo `web/Dockerfile`

```dockerfile
FROM node:26.14.0-alpine AS build
WORKDIR /web
COPY package*.json ./
RUN npm ci --no-audit --no-fund
COPY . .
RUN npm run build && npm run check
FROM node:26.14.0-alpine
WORKDIR /app
COPY --from=build /web/.output ./.output
ARG REVISAO=local
ENV REVISAO=$REVISAO NODE_ENV=production HOST=0.0.0.0 PORT=3000
USER node
CMD ["node",".output/server/index.mjs"]
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md) · [Continuar em C · A estação recebe a primeira chamada](Montagem%20C%20-%20A%20esta%C3%A7%C3%A3o%20recebe%20a%20primeira%20chamada.md)
