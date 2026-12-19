#!/usr/bin/env bash
set -euo pipefail
gateway=$1
ca=$2
host=$3
port=$4
for ((i=0; i<40; i++)); do
  docker cp "$gateway:/data/caddy/pki/authorities/local/root.crt" "$ca" >/dev/null 2>&1 && break
  sleep 2
done
[[ -s $ca ]] || { echo "A CA do Caddy ainda não está pronta." >&2; exit 1; }
docker run --rm -i --network "container:$gateway" --user "$(id -u):$(id -g)" \
  -v "$ca:/ca.crt:ro" -e NODE_EXTRA_CA_CERTS=/ca.crt -e SITE="$host" -e PORT="$port" \
  node:24-bookworm-slim node --input-type=module <<'JS'
import { get } from 'node:https'
const { SITE, PORT } = process.env
function request(path) {
  return new Promise((resolve, reject) => {
    get({host:'127.0.0.1', port:8443, servername:SITE, path,
      headers:{host:SITE+':'+PORT}, signal:AbortSignal.timeout(8000)}, response => {
      let text=''
      response.on('data', chunk => text+=chunk)
      response.on('end', () => response.statusCode===200
        ? resolve({text,headers:response.headers}) : reject(Error('HTTP '+response.statusCode)))
    }).on('error', reject)
  })
}
for (let attempt=0; attempt<40; attempt++) {
  try {
    await request('/health/ready')
    const {text}=await request('/')
    const {headers}=await request('/backend/api/userAccess/session/csrf')
    if (!text.includes('MyMeetings') || !headers['strict-transport-security'] ||
        !headers['set-cookie']?.some(c=>/;\s*secure\b/i.test(c)&&/;\s*httponly\b/i.test(c)))
      throw Error('Confira HTML, HSTS e cookie antifalsificação')
    console.log('HTTPS, prontidão, HTML, HSTS e cookie conferidos.')
    process.exit(0)
  } catch (error) {
    if (attempt===39) throw error
    await new Promise(r=>setTimeout(r,2000))
  }
}
JS
