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
