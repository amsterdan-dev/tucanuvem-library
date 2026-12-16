const dollars = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'USD' })
const date = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'medium', timeZone: 'America/Sao_Paulo' })

export function money(value: number) { return dollars.format(value) }
export function orderDate(value: string) { return date.format(new Date(value)) }

export function orderStatus(status: string) {
  switch (status) {
    case 'AwaitingPayment': return 'Aguardando pagamento'
    case 'Paid': return 'Pago'
    case 'Cancelled': return 'Cancelado'
    default: return status
  }
}
