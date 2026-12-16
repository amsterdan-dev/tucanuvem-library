import { CalendarDays, CalendarHeart, Inbox, MapPin } from 'lucide-solid'
import { Show } from 'solid-js'
import type { JSX } from 'solid-js'

export function Brand() {
  return <span class="brand"><span class="brand-icon"><CalendarHeart size={19} aria-hidden="true" /></span>MyMeetings</span>
}

export function Empty(props: { title: string; children?: JSX.Element }) {
  return <div class="empty">
    <span class="illustration-icon"><Inbox size={26} aria-hidden="true" /></span>
    <h2>{props.title}</h2>
    <Show when={props.children}><div class="empty-content">{props.children}</div></Show>
  </div>
}

export function FormError(props: { message: string }) {
  return <Show when={props.message}><p class="feedback error" role="alert">{props.message}</p></Show>
}

export function Location(props: { city?: string | null; country?: string | null }) {
  const label = () => [props.city, props.country].filter(Boolean).join(', ')
  return <Show when={label()}>
    <span class="metadata"><MapPin size={16} aria-hidden="true" /> {label()}</span>
  </Show>
}

export function ProposalDate(props: { date?: string }) {
  const label = () => props.date && new Intl.DateTimeFormat('pt-BR', {
    day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC',
  }).format(new Date(props.date))
  return <Show when={label()}>{text =>
    <time class="metadata" datetime={props.date}><CalendarDays size={16} aria-hidden="true" /> {text()}</time>
  }</Show>
}

export function ProposalStatus(props: { code?: string | null }) {
  const accepted = () => props.code === 'Accepted' || props.code === 'Verified'
  const rejected = () => props.code === 'Rejected'
  const label = () => accepted() ? 'Aprovada' : rejected() ? 'Recusada' : 'Em análise'
  return <span class="pill" classList={{ accepted: accepted(), rejected: rejected() }}>{label()}</span>
}

export function FormLayout(props: { title: string; intro?: string; children: JSX.Element }) {
  return <section class="page-narrow wrap">
    <header class="page-intro">
      <h1>{props.title}</h1>
      <Show when={props.intro}><p>{props.intro}</p></Show>
    </header>
    <div class="form-card">{props.children}</div>
  </section>
}
