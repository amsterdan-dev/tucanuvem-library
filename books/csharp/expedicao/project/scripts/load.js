import http from 'k6/http'
import { check, sleep } from 'k6'

export const options = {
  vus: 4,
  duration: '8s',
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.01'],
    checks: ['rate==1'],
    iterations: ['count>=40']
  }
}

let original

export default function () {
  const shipment = '11111111-1111-4111-8111-' + String(__VU).padStart(12, '0')
  const body = JSON.stringify({ shipment, grams: 501 })
  const send = () => http.post('http://api:8080/etiquetas', body, {
    headers: { 'Content-Type': 'application/json' }, timeout: '2s'
  })
  const first = send()
  const again = send()
  check([first, again], {
    'duas respostas válidas para a mesma etiqueta': pair => {
      if (pair.some(r => r.status !== 200)) return false
      try {
        const [a, b] = pair.map(r => r.json())
        if (![a, b].every(item => item.shipment === shipment && item.grams === 501
          && Number.isInteger(item.number) && item.number > 0)) return false
        if (original === undefined) original = a.number
        return a.number === original && b.number === original
      } catch {
        return false
      }
    }
  })
  sleep(0.1)
}
