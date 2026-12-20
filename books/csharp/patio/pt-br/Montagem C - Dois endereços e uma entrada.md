# Dois endereços e uma entrada

Uma única porta pode encaminhar clientes para duas oficinas. Para evitar uma troca silenciosa entre elas, identifique primeiro o nome solicitado e depois a porta interna de destino.

## O desenho da máquina

Estes arquivos descrevem a implantação que estudaremos ao longo do livro. Por enquanto leia e salve. Deixe o modelo de ambiente com o sufixo `.example`. A prova local usa a rede isolada do laboratório, sem configurar DNS público.

### Arquivo `.env.example`

```example
TAREFAS=tarefas.example.org
CATALOGO=catalogo.example.org
PREFIXO=ghcr.io/seu-usuario/seu-repositorio
REDE=10.226
```

### Arquivo `infra/Caddyfile`

```text
(patio) {
    log {
        output stdout
        format json
    }
    header X-Content-Type-Options nosniff
    @publico path /api/viva /api/pronta
    @api path /api /api/*
    route {
        handle @publico {
            reverse_proxy {args[0]} {
                header_up -Authorization
            }
        }
        import /run/secrets/acesso
        handle @api {
            reverse_proxy {args[0]} {
                header_up -Authorization
            }
        }
        handle {
            reverse_proxy {args[1]} {
                header_up -Authorization
            }
        }
    }
}

{$TAREFAS} {
    import patio {$API_A:api-tarefas:8080} {$WEB_A:web-tarefas:3000}
}
{$CATALOGO} {
    import patio {$API_B:api-catalogo:8080} {$WEB_B:web-catalogo:3000}
}
```

### Arquivo `compose.yaml`

```yaml
name: patio-base
x-log: &log
  driver: local
  options: {max-size: "10m", max-file: "3"}
services:
  db:
    image: postgres:18.7-alpine
    restart: unless-stopped
    mem_limit: 1536m
    command: ["postgres", "-c", "max_connections=60", "-c", "shared_buffers=256MB", "-c", "log_lock_waits=on"]
    environment:
      POSTGRES_PASSWORD_FILE: /run/secrets/postgres
    secrets: [postgres, tarefas, catalogo]
    volumes: [dados:/var/lib/postgresql]
    networks: [sql_a, sql_b]
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres"]
      interval: 5s
      timeout: 3s
      retries: 15
    logging: *log
  porta:
    image: caddy:2.11.9-alpine
    restart: unless-stopped
    mem_limit: 256m
    environment:
      TAREFAS: ${TAREFAS:?defina TAREFAS}
      CATALOGO: ${CATALOGO:?defina CATALOGO}
    ports: ["80:80", "443:443", "443:443/udp"]
    volumes:
      - ./infra/Caddyfile:/etc/caddy/Caddyfile:ro
      - certificados:/data
      - configuracao:/config
    secrets: [acesso]
    networks:
      web_a: {ipv4_address: "${REDE:-10.226}.10.2"}
      web_b: {ipv4_address: "${REDE:-10.226}.20.2"}
    logging: *log
networks:
  web_a:
    name: patio-web-tarefas
    ipam: {config: [{subnet: "${REDE:-10.226}.10.0/24"}]}
  web_b:
    name: patio-web-catalogo
    ipam: {config: [{subnet: "${REDE:-10.226}.20.0/24"}]}
  sql_a: {name: patio-sql-tarefas, internal: true}
  sql_b: {name: patio-sql-catalogo, internal: true}
volumes:
  dados:
  certificados:
  configuracao:
secrets:
  postgres: {file: ./.segredos/postgres}
  tarefas: {file: ./.segredos/tarefas}
  catalogo: {file: ./.segredos/catalogo}
  acesso: {file: ./.segredos/acesso}
```

### Arquivo `apps/compose.yaml`

```yaml
x-comum: &comum
  restart: unless-stopped
  security_opt: ["no-new-privileges:true"]
  logging:
    driver: local
    options: {max-size: "10m", max-file: "3"}
services:
  api:
    <<: *comum
    image: ${API:?defina API}
    mem_limit: 512m
    environment:
      APP: ${APP:?defina APP}
      PROXY: ${PROXY:?defina PROXY}
    secrets: [senha]
    networks:
      frente: {aliases: ["api-${APP}"]}
      banco: {}
    healthcheck:
      test: ["CMD","dotnet","Patio.dll","saude"]
      interval: 5s
      timeout: 6s
      retries: 10
  web:
    <<: *comum
    image: ${WEB:?defina WEB}
    mem_limit: 384m
    environment:
      APP: ${APP}
      API_INTERNA: "http://api-${APP}:8080"
    networks:
      frente: {aliases: ["web-${APP}"]}
    depends_on:
      api: {condition: service_healthy}
    healthcheck:
      test: ["CMD","node","-e","fetch('http://127.0.0.1:3000/').then(async r=>{if(!r.ok||!(await r.text()).includes('<footer'))process.exit(1)})"]
      interval: 15s
      timeout: 6s
      retries: 5
networks:
  frente: {external: true, name: "patio-web-${APP}"}
  banco: {external: true, name: "patio-sql-${APP}"}
secrets:
  senha: {file: "../.segredos/${APP}"}
```

## O ensaio antes do domínio

Compare os destinos do Caddy de treino com as duas rotas públicas. Por que usar um terceiro endereço desconhecido como controle? Uma rota padrão permissiva demais poderia entregar a oficina errada com status 200.

### Arquivo `laboratorio/Caddyfile.teste`

```teste
{
    admin off
    local_certs
    skip_install_trust
    auto_https disable_redirects
}
import /modelo/Caddyfile
```

### Arquivo `laboratorio/nginx.conf`

```text
worker_processes 1;
events { worker_connections 64; }
http {
    access_log off;
    server {
        listen 127.0.0.1:18090;
        location /api/ {
            proxy_set_header Authorization "";
            proxy_pass http://127.0.0.1:8082;
        }
    }
    server {
        listen 127.0.0.1:18091;
        location /api/ {
            proxy_set_header Authorization "";
            proxy_pass http://127.0.0.1:8082/;
        }
    }
}
```

### Arquivo `laboratorio/destinos.mjs`

```javascript
import { createServer } from 'node:http'

// Sondas locais. Nunca devolva o valor de uma credencial, nem no log.
for (const [porta, servico] of [[8081,'api-tarefas'],[8082,'api-catalogo'],[3001,'web-tarefas'],[3002,'web-catalogo']]) {
  createServer((req, res) => {
    const temCredencial = req.headers.authorization !== undefined
    const rota = req.url
    const conhecida = servico.startsWith('web') || ['/api/viva','/api/pronta','/api/itens?lote=7'].includes(rota)
    res.writeHead(conhecida ? 200 : 404, {'Content-Type':'text/plain'})
    res.end([servico,rota,req.headers['x-forwarded-proto'] ?? '-',temCredencial?'recebida':'ausente'].join(' ')+'\n')
  }).listen(porta,'127.0.0.1')
}
```

### Executável `laboratorio/fronteira`

```bash
#!/usr/bin/env bash
# Experimento independente da bancada principal. Nenhuma porta publicada.
set -euo pipefail
cd "$(dirname "$0")/.."
umask 077
temp=$(mktemp -d)
origem= frente= outro=
fim(){
  for id in "$outro" "$frente" "$origem"; do
    if [[ -n $id ]];then docker stop -t 3 "$id" >/dev/null || :;fi
  done
  rm -f -- "$temp/acesso" "$temp/ca.crt" "$temp/cliente"
  rmdir "$temp"
}
trap fim EXIT
caddy=caddy:2.11.9-alpine
sdk=mcr.microsoft.com/dotnet/sdk:10.0.405
senha=$(docker run --rm --network none "$sdk" openssl rand -hex 24)
hash=$(printf '%s\n' "$senha" | docker run --rm -i --network none "$caddy" caddy hash-password)
[[ $hash == '$2'* ]]
printf 'basic_auth {\n  operador %s\n}\n' "$hash" > "$temp/acesso"
printf 'default login operador password %s\n' "$senha" > "$temp/cliente"
unset senha hash
origem=$(docker run --rm -d --network none -v "$PWD/laboratorio:/prova:ro" \
  node:26.14.0-alpine node /prova/destinos.mjs)
rede="container:$origem"
frente=$(docker run --rm -d --network "$rede" --tmpfs /data --tmpfs /config \
  -v "$PWD/infra/Caddyfile:/modelo/Caddyfile:ro" \
  -v "$PWD/laboratorio/Caddyfile.teste:/etc/caddy/Caddyfile:ro" \
  -v "$temp/acesso:/run/secrets/acesso:ro" \
  -e TAREFAS=https://tarefas.test:9443 -e CATALOGO=https://catalogo.test:9443 \
  -e API_A=127.0.0.1:8081 -e API_B=127.0.0.1:8082 \
  -e WEB_A=127.0.0.1:3001 -e WEB_B=127.0.0.1:3002 "$caddy")
outro=$(docker run --rm -d --network "$rede" \
  -v "$PWD/laboratorio/nginx.conf:/etc/nginx/nginx.conf:ro" nginx:1.30.2-alpine)
for tentativa in {1..30}; do
  if docker exec "$frente" cat /data/caddy/pki/authorities/local/root.crt >"$temp/ca.crt" 2>/dev/null;then break;fi
  sleep 0.3
done
test -s "$temp/ca.crt"
docker run --rm --network "$rede" -v "$temp/ca.crt:/ca.crt:ro" -v "$temp/cliente:/cliente:ro" \
  -v "$PWD/laboratorio:/prova:ro" "$sdk" bash /prova/confrontar
```

### Arquivo `laboratorio/portas.mjs`

```javascript
import {readFileSync} from 'node:fs'

const grupos = {
  base: {db:[], porta:['*:80:80/tcp','*:443:443/tcp','*:443:443/udp']},
  app: {api:[],web:[]},
  obs: {node:[],prom:['127.0.0.1:9090:9090/tcp'],grafana:['127.0.0.1:3300:3000/tcp']},
}
const alvo = process.argv[2]
const regra = grupos[alvo]
const {services} = JSON.parse(readFileSync(0, 'utf8'))
const iguais = (a,b)=>JSON.stringify(a.sort())===JSON.stringify(b.sort())
if (!regra || !iguais(Object.keys(regra),Object.keys(services))) throw Error('Conjunto inesperado de serviços')
for(const [nome, s] of Object.entries(services)){
  const portas = (s.ports ?? []).map(p=>(p.host_ip||'*')+':'+p.published+':'+p.target+'/'+p.protocol)
  if(s.network_mode || s.privileged || !iguais(portas,regra[nome])){
    console.error('Rever entrada de rede de '+nome)
    process.exit(4)
  }
  console.log(nome, portas.join(', ') || 'sem publicação')
}
```

### Executável `laboratorio/portas`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
validar(){
  docker run --rm -i --network none -v "$PWD/laboratorio/portas.mjs:/portas.mjs:ro" \
    node:26.14.0-alpine node /portas.mjs "$1"
}
modelo(){ docker compose --env-file .env.example -f compose.yaml "$@" config --format json; }
modelo | validar base
for app in tarefas catalogo; do
  echo "$app"
  APP="$app" API=local/api:v1 WEB=local/web:v1 PROXY=192.0.2.2 \
    docker compose --env-file .env.example -f apps/compose.yaml config --format json | validar app
done
docker compose --env-file .env.example -f obs/compose.yaml config --format json | validar obs
# O arquivo adicional só entra em config. Não inicializa serviço algum.
resultado=0
printf '%s\n' 'services:' '  db:' '    ports: ["5432:5432"]' | modelo -f - | validar base || resultado=$?
test "$resultado" = 4
echo 'Recusa esperada de uma publicação de PostgreSQL no modelo.'
```

## O olhar do navegador

Localize o passo que espera a tela e o que confirma o envio. Uma captura da tela inicial sozinha não exercita a gravação. Estes dois arquivos npm pertencem ao navegador de prova. São independentes da aplicação em `web`.

### Arquivo `laboratorio/package.json`

```json
{"name":"patio-navegador","private":true,"version":"1.0.0","dependencies":{"playwright":"1.66.0"}}
```

### Arquivo `laboratorio/package-lock.json`

```json
{
  "name": "patio-navegador",
  "version": "1.0.0",
  "lockfileVersion": 3,
  "requires": true,
  "packages": {
    "": {
      "name": "patio-navegador",
      "version": "1.0.0",
      "dependencies": {
        "playwright": "1.66.0"
      }
    },
    "node_modules/playwright": {
      "version": "1.66.0",
      "resolved": "https://registry.npmjs.org/playwright/-/playwright-1.66.0.tgz",
      "integrity": "sha512-GG19jftmeefQi14e+ovv4xQP+ZSZubqV7ZMcszvP27vE9Ke2SX/RlwmToHvq+IWCTZnidHuEWgdG3j8tqgwTfg==",
      "license": "Apache-2.0",
      "dependencies": {
        "playwright-core": "1.66.0"
      },
      "bin": {
        "playwright": "cli.js"
      },
      "engines": {
        "node": ">=20"
      }
    },
    "node_modules/playwright-core": {
      "version": "1.66.0",
      "resolved": "https://registry.npmjs.org/playwright-core/-/playwright-core-1.66.0.tgz",
      "integrity": "sha512-VjAtmvoI0E5oNYeas7l4sVNybr2Q0fW67YLQGdXQgYvG4YV2DivtSDRaKnVuJuRYhqE6lBs/Mbq7B0FELupSjA==",
      "license": "Apache-2.0",
      "bin": {
        "playwright-core": "cli.js"
      },
      "engines": {
        "node": ">=20"
      }
    }
  }
}
```

### Arquivo `laboratorio/Dockerfile`

```dockerfile
FROM mcr.microsoft.com/playwright:v1.66.0-noble
WORKDIR /prova
COPY package*.json ./
RUN npm ci --ignore-scripts --no-audit --no-fund
COPY navegador.mjs ./
ENTRYPOINT ["node", "/prova/navegador.mjs"]
```

### Arquivo `laboratorio/navegador.mjs`

```javascript
import { randomUUID } from 'node:crypto'
import { createRequire } from 'node:module'
import { readFileSync } from 'node:fs'
import assert from 'node:assert/strict'
const { chromium } = createRequire(import.meta.url)('playwright')
const browser = await chromium.launch({args:['--no-sandbox']})
try {
  const page = await browser.newPage({viewport:{width:390,height:844},
    httpCredentials:{username:'operador',password:readFileSync('/lab/chave','utf8').trim()}})
  for (const [porta,prefixo] of [[18081,'Lixar base'],[18082,'Caneca âmbar']]) {
    const resp = await page.goto('http://127.0.0.1:'+porta+'/')
    if (process.argv[2]==='falha' && porta===18081) {
      assert.ok(resp.status()>=500 || (await page.innerText('body')).includes('indisponível'))
      console.log('A no navegador',resp.status())
      continue
    }
    assert.equal(resp.status(),200)
    await page.getByRole('button',{name:'Adicionar'}).waitFor()
    await page.waitForLoadState('networkidle')
    const nome = prefixo + " " + randomUUID()
    await page.getByLabel('Nome').fill(nome)
    await page.getByLabel('Categoria').fill('Ateliê')
    const result = page.waitForResponse(r=>r.url().endsWith('/api/itens') && r.request().method()==='POST')
    await page.getByRole('button').click()
    const resposta = await result
    assert.equal(resposta.status(),201)
    const item = page.getByText(nome,{exact:true})
    await item.waitFor()
    assert.equal(await item.count(),1)
    const consulta = await page.request.get('http://127.0.0.1:'+porta+'/api/itens')
    assert.equal(consulta.status(),200)
    assert.equal((await consulta.json()).itens.filter(x=>x.nome===nome).length,1)
    console.log(porta,'registrado via navegador')
  }
} finally { await browser.close() }
```

### Executável `laboratorio/navegador`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
lab=${PATIO_LAB:-estudo}
[[ $lab =~ ^[a-z0-9]{1,14}$ ]] || exit 2
exec docker run --init --rm --network container:patio-$lab-db \
  -v "$PWD/.estado/$lab/chave:/lab/chave:ro" "patio-$lab-navegador:local" "$@"
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20O%20que%20cabe%20na%20primeira%20m%C3%A1quina.md) · [Continuar em D · Como voltar depois de uma perda](Montagem%20D%20-%20Como%20voltar%20depois%20de%20uma%20perda.md)
