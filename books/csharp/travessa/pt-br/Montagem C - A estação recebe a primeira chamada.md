# A estação recebe a primeira chamada

Antes de criar uma segunda cópia da aplicação, dê um nome a cada trecho do percurso. Se o cliente alcançar uma porta aberta e nenhum servidor puder atender, a qual trecho pertence a falha?

## Quem encaminha e quem observa

Encontre a descrição de cada destino no HAProxy. Siga o caminho usado para pedir uma mudança de estado e compare com o caminho do navegador. A saída de administração não deve virar uma página pública.

### Arquivo `lb/haproxy.cfg`

```cfg
global
  log stdout format raw local0
  stats socket 127.0.0.1:9999 level admin
  maxconn 128
defaults
  log global
  mode http
  option httplog
  timeout connect 500ms
  timeout client 8s
  timeout server 5s
  timeout check 900ms
  retries 0
  default-server inter 1s fall 2 rise 2 init-state fully-down
frontend entrada
  bind :8443 ssl crt /tls/site.pem
  http-request set-header X-Forwarded-For %[src]
  http-request set-header X-Forwarded-Proto https
  http-response set-header X-Replica %[srv_name]
  capture response header X-Pedido len 40
  use_backend api if { path /api } or { path_beg /api/ }
  default_backend web
backend api
  balance roundrobin
  option httpchk GET /api/pronta
  http-check expect status 200
  server app01 "${API1}" check
  server app02 "${API2}" check
backend web
  balance roundrobin
  option httpchk GET /
  http-check expect status 200
  server app01 "${WEB1}" check
  server app02 "${WEB2}" check
```

### Arquivo `lb/controle.mjs`

```javascript
import net from 'node:net'
const cmd = process.argv.slice(2).join(' ')
if (!/^(show stat|set server (api|web)\/app0[12] state (drain|ready|maint))$/.test(cmd)) process.exit(2)
let texto=''
const c=net.connect(9999,'127.0.0.1',()=>c.write(cmd+'\n'))
c.setTimeout(3000,()=>c.destroy(new Error('Tempo esgotado')))
c.on('data',b=>texto+=b)
c.on('end',()=>{
  if (cmd==='show stat') {
    const linhas=texto.trim().split('\n')
    const h=linhas.shift().slice(2).split(',')
    for (const l of linhas) {
      const a=l.split(',')
      if (a[1]?.startsWith('app')) console.log(a[0],a[1],...['status','scur','stot'].map(k=>a[h.indexOf(k)]))
    }
  } else if(texto.trim()) {console.error(texto);process.exitCode=1}
})
```

### Arquivo `compose.yaml`

```yaml
x-isolado: &isolado
  network_mode: service:ilha
  restart: "no"
x-db: &db
  <<: *isolado
  image: postgres:18.7-alpine
  mem_limit: 512m
  command: ["postgres","-c","listen_addresses=127.0.0.1","-c","hba_file=/etc/hba.conf","-c","wal_keep_size=64MB","-c","max_connections=32"]
x-api: &api
  <<: *isolado
  mem_limit: 384m
  volumes:
    - ${D}/app:/run/lab/app:ro
    - ${D}/anel.pfx:/run/lab/anel.pfx:ro
    - ${D}/anel:/anel
x-api-env: &variaveis
  PROXY: 127.0.0.1
  CHAVES: /anel
  PGPORT: "${DESTINO:-5432}"
  REDIS: ${REDIS-}
  OTEL_EXPORTER_OTLP_ENDPOINT: ${OTEL_EXPORTER_OTLP_ENDPOINT-}
services:
  ilha:
    image: postgres:18.7-alpine
    network_mode: none
    entrypoint: ["sleep","infinity"]
  lb01:
    <<: *isolado
    image: haproxy:3.2-alpine@sha256:80cc099046783f773f9aad9259b516651d9d5ff08c821fd4dfadc3151a2f1546
    environment: {API1: "127.0.0.1:8081", API2: "127.0.0.1:8082", WEB1: "127.0.0.1:3001", WEB2: "127.0.0.1:3002"}
    volumes:
      - ${D}/site.pem:/tls/site.pem:ro
      - ${D}/haproxy.cfg:/usr/local/etc/haproxy/haproxy.cfg:ro
  cache:
    <<: *isolado
    image: redis:8.6.10-alpine
    command: ["redis-server","--bind","127.0.0.1","--save","","--maxmemory","32mb","--maxmemory-policy","allkeys-lru"]
  cliente:
    <<: *isolado
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    entrypoint: ["sleep","infinity"]
    volumes: ["${D}/ca.crt:/ca.crt:ro","./ops:/ops:ro"]
  controle:
    <<: *isolado
    image: node:26.14.0-alpine
    entrypoint: ["sleep","infinity"]
    volumes: ["./lb:/lb:ro","./ops:/ops:ro"]
  carga:
    <<: *isolado
    image: grafana/k6:2.4.0
    environment: {SSL_CERT_FILE: /ca.crt}
    volumes: ["${D}/ca.crt:/ca.crt:ro","./carga:/carga:ro"]
  api01:
    <<: *api
    image: travessa-${LAB}-api:${V1:-v1}
    environment: {<<: *variaveis, PORTA: "8081", NO: app01}
  web01:
    <<: *isolado
    image: travessa-${LAB}-web:v1
    mem_limit: 256m
    environment: {APP: tarefas, NO: app01, PORT: "3001", API_INTERNA: "http://127.0.0.1:8081"}
  api02:
    <<: *api
    image: travessa-${LAB}-api:${V2:-v1}
    environment: {<<: *variaveis, PORTA: "8082", NO: app02}
  web02:
    <<: *isolado
    image: travessa-${LAB}-web:v1
    mem_limit: 256m
    environment: {APP: tarefas, NO: app02, PORT: "3002", API_INTERNA: "http://127.0.0.1:8082"}
  db01:
    <<: *db
    environment: {POSTGRES_PASSWORD_FILE: /run/lab/banco, PGPORT: "5432"}
    volumes:
      - db01:/var/lib/postgresql
      - ./db/hba.conf:/etc/hba.conf:ro
      - ${D}/banco:/run/lab/banco:ro
      - ${D}/app:/run/lab/app:ro
      - ${D}/copia:/run/lab/copia:ro
      - ./db/inicio.sql:/docker-entrypoint-initdb.d/01.sql:ro
  db02:
    <<: *db
    environment: {POSTGRES_PASSWORD_FILE: /run/lab/banco, PGPORT: "5433"}
    volumes:
      - db02:/var/lib/postgresql
      - ./db/hba.conf:/etc/hba.conf:ro
      - ${D}/banco:/run/lab/banco:ro
      - ${D}/app:/run/lab/app:ro
      - ${D}/copia:/run/lab/copia:ro
  retorno:
    <<: *db
    environment: {POSTGRES_PASSWORD_FILE: /run/lab/banco, PGPORT: "5434"}
    volumes:
      - retorno:/var/lib/postgresql
      - ./db/hba.conf:/etc/hba.conf:ro
      - ${D}/banco:/run/lab/banco:ro
      - ${D}/app:/run/lab/app:ro
      - ${D}/copia:/run/lab/copia:ro
  jaeger:
    <<: *isolado
    image: jaegertracing/jaeger:2.23.0
    mem_limit: 384m
  prom:
    <<: *isolado
    image: prom/prometheus:v3.17.0
    mem_limit: 320m
    command: ["--config.file=/etc/prometheus/prometheus.yml","--storage.tsdb.path=/prometheus","--storage.tsdb.retention.time=2h"]
    volumes: ["./obs/prometheus.yml:/etc/prometheus/prometheus.yml:ro"]
  grafana:
    <<: *isolado
    image: grafana/grafana:13.4.0
    mem_limit: 384m
    environment:
      PROM_URL: http://127.0.0.1:9090
      GF_SERVER_HTTP_PORT: "3300"
      GF_SECURITY_ADMIN_PASSWORD__FILE: /run/grafana
      GF_ANALYTICS_REPORTING_ENABLED: "false"
    volumes:
      - ./obs/provisioning:/etc/grafana/provisioning:ro
      - ./obs/paineis:/var/lib/paineis:ro
      - ${D}/painel:/run/grafana:ro
volumes:
  db01:
  db02:
  retorno:
```

## A fronteira do ensaio

A pasta de estado liga as ações ao mesmo laboratório. O arquivo `base` é lido pelos demais roteiros. Em `gerar` localize onde se cria a autoridade de teste. Deixe as chaves geradas no ambiente descartável. Não instale essa autoridade no seu sistema.

### Arquivo `ops/base`

```text
set -euo pipefail
cd "$(dirname "$0")/.."
export LAB=${LAB:-oficina}
[[ $LAB =~ ^[a-z][a-z0-9]{0,13}$ ]] || exit 2
export D=$PWD/.estado/$LAB
p=travessa-$LAB
sdk=mcr.microsoft.com/dotnet/sdk:10.0.405
dc(){
  local op=()
  if [[ -s $D/versoes ]];then op+=(--env-file "$D/versoes");fi
  env -u REDIS -u DESTINO -u V1 -u V2 -u OTEL_EXPORTER_OTLP_ENDPOINT docker compose "${op[@]}" -p "$p" -f compose.yaml "$@"
}
executar(){ local s=$1;shift; docker exec -i "$p-$s-1" "$@"; }
sql(){ local n=$1;shift;executar "$n" psql -X -qAt -v ON_ERROR_STOP=1 -d tarefas -U postgres "$@"; }
estado(){ executar controle node /lb/controle.mjs "$@"; }
rota(){ estado set server "$1/$2" state "$3"; }
ambas(){ for b in web api;do rota "$b" "$1" "$2" || return 1;done; }
http(){ executar cliente bash /ops/http "$@"; }
pagina_util(){
  local html
  html=$(sed -E 's/<!--[^>]*-->//g') || return 1
  [[ $html == *'<h1>Tarefas</h1>'* && $html == *'<strong>Pintar a travessa</strong>'* ]] || return 1
  if [[ $# == 2 ]];then
    grep -Fo "<footer>Web v1 · API $1 · $2</footer>" <<< "$html"
  else
    grep -Eo '<footer>Web v1 · API v[12] · app0[12]</footer>' <<< "$html"
  fi
}
esperar(){
  local n=$1 x
  for x in {1..40};do
    if estado show stat 2>/dev/null | awk -v n="$n" '
      $2==n && ($1=="api" || $1=="web") {linhas[$1]++; if($3=="UP") prontas++}
      END{exit !(linhas["api"]==1 && linhas["web"]==1 && prontas==2)}
    ';then return 0;fi
    sleep 1
  done
  estado show stat || :
  return 1
}
pronto(){
  for x in {1..35};do
    if executar "$1" pg_isready -q -h 127.0.0.1 -U app_tarefas -d tarefas && sql "$1" -c 'SELECT count(*) FROM patio.itens' >/dev/null 2>&1; then return;fi
    sleep 1
  done
  echo "Falha em $1" >&2; return 1
}
alterar(){
  [[ $1 =~ ^(REDIS|DESTINO|V1|V2|OTEL_EXPORTER_OTLP_ENDPOINT)$ ]]
  sed -i "/^$1=/d" "$D/versoes"
  printf '%s=%s\n' "$1" "$2" >> "$D/versoes"
}
```

### Executável `ops/gerar`

```bash
#!/bin/bash
set -euo pipefail
umask 077
cd /lab
test ! -e ca.crt
for n in app banco copia painel cache;do openssl rand -hex 24 > "$n";done
openssl req -x509 -newkey rsa:2048 -nodes -keyout ca.key -out ca.crt -days 7 -subj /CN=Travessa-Local -addext basicConstraints=critical,CA:TRUE 2>/dev/null
openssl req -newkey rsa:2048 -nodes -keyout site.key -out site.csr -subj /CN=travessa.test 2>/dev/null
printf 'subjectAltName=DNS:travessa.test\nextendedKeyUsage=serverAuth\n' > nomes
openssl x509 -req -in site.csr -CA ca.crt -CAkey ca.key -CAcreateserial -days 6 -extfile nomes -out site.crt
cat site.crt site.key > site.pem
openssl req -new -x509 -newkey rsa:2048 -nodes -keyout anel.key -out anel.crt -days 30 -subj /CN=Travessa-DP 2>/dev/null
openssl pkcs12 -export -out anel.pfx -passout pass: -inkey anel.key -in anel.crt
chmod 444 cache painel ca.crt site.pem banco app copia anel.pfx
mkdir anel
chmod 777 anel
openssl verify -CAfile ca.crt -verify_hostname travessa.test site.crt
if openssl verify -CAfile ca.crt -verify_hostname errado.test site.crt >/dev/null 2>&1; then exit 1;fi
echo 'Nome incorreto recusado'
```

### Executável `ops/http`

```bash
#!/bin/bash
set -eu
caminho=$1; shift
[[ $caminho == /* ]]
exec curl -sS --max-time 7 --cacert /ca.crt --resolve travessa.test:8443:127.0.0.1 "$@" "https://travessa.test:8443$caminho"
```

### Executável `ops/lab`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
acao=${1:-help}
if (( $# ));then shift;fi
case "$acao" in
 preparar)
  umask 077
  mkdir -p .estado
  mkdir "$D"
  printf 'DESTINO=5432\n' > "$D/versoes"
  cp lb/haproxy.cfg "$D/haproxy.cfg"
  chmod 444 "$D/haproxy.cfg"
  docker run --rm --network none --user "$(id -u):$(id -g)" -v "$D:/lab" -v "$PWD/ops:/ops:ro" "$sdk" bash /ops/gerar
  dc config -q ;;
 construir)
  for v in v1 v2 defeito;do docker build --build-arg "REVISAO=$v" -t "$p-api:$v" api;done
  docker build --build-arg REVISAO=v1 -t "$p-web:v1" web
  docker build -t "$p-controle:v1" ansible ;;
 iniciar)
  dc up -d ilha db01 cliente controle
  pronto db01
  dc up -d api01 web01 lb01
  esperar app01
  http /api/pronta -fi
  http / -f | pagina_util
  echo ' HTML conferido' ;;
 duplicar)
  dc up -d api02 web02
  esperar app02
  estado show stat ;;
 pagina) http / -f | pagina_util ;;
 carga)
  case "${1:-api}" in api|web|lenta) ;; *) exit 2;; esac
  dc run --rm -T -e "ROTA=${1:-api}" carga run --quiet /carga/ler.js ;;
 estado) estado show stat ;;
 rota) ambas "$@" ;;
 sql|http|dc) "$acao" "$@" ;;
 algoritmo)
  [[ $1 == roundrobin || $1 == leastconn ]]
  sed "s/balance roundrobin/balance $1/g" lb/haproxy.cfg > "$D/novo"
  chmod 444 "$D/novo"; mv "$D/novo" "$D/haproxy.cfg"
  dc up -d --no-deps --force-recreate lb01
  esperar app01
  esperar app02 ;;
 parar)
  test -f "$D/versoes"
  dc down -v --remove-orphans ;;
 *) echo 'preparar construir iniciar duplicar estado pagina carga [api|web|lenta] http sql dc algoritmo rota parar' ;;
esac
```

### Arquivo `carga/ler.js`

```javascript
import http from 'k6/http'
import { check } from 'k6'
const rotas={api:'/api/itens',web:'/',lenta:'/api/espera'}
const caminho=rotas[__ENV.ROTA || 'api']
if(typeof caminho!=='string') throw new Error('Rota inválida')
const endereco=__ENV.PERFIL==='vm'?'10.77.40.10':'127.0.0.1'
export const options={
  hosts:{'travessa.test':endereco},maxRedirects:0,
  scenarios:{amostra:{executor:'constant-arrival-rate',rate:3,timeUnit:'1s',duration:'10s',
    preAllocatedVUs:3,maxVUs:5,gracefulStop:'6s'}},
  summaryTrendStats:['med','p(95)','p(99)','max'],
  thresholds:{checks:['rate==1'],http_req_failed:['rate==0'],dropped_iterations:['count==0']}
}
function ler(){
  const r=http.get('https://travessa.test:8443'+caminho,{timeout:'5s',redirects:0})
  check(r,{'resposta útil':util})
}
function util(r){
  if(r.status!==200)return false
  const tipo=r.headers['Content-Type']||''
  if(caminho==='/'){
    const html=(r.body||'').replace(/<!--[^>]*-->/g,'')
    return tipo.includes('text/html') && html.includes('<h1>Tarefas</h1>') &&
      html.includes('<strong>Pintar a travessa</strong>') &&
      /<footer>Web v1 · API v[12] · app0[12]<\/footer>/.test(html)
  }
  if(!tipo.includes('application/json'))return false
  try{
    const d=r.json()
    if(!['app01','app02'].includes(d.no))return false
    if(caminho==='/api/espera')return true
    return d.app==='tarefas' && ['v1','v2'].includes(d.revisao) &&
      Array.isArray(d.itens) && d.itens.some(i=>i.id===1 && i.nome==='Pintar a travessa' && i.categoria==='Esmalte')
  }catch{return false}
}
export default function(){ler()}
```

## A segunda cópia

Se o segundo destino receber o pedido e esquecer a sessão, temos um problema diferente de um destino que não recebeu tráfego. Procure a observação capaz de fazer essa distinção.

### Executável `ops/caminhos`

```bash
#!/usr/bin/env bash
# Só na ilha Docker exclusiva do capítulo 4. Os dois destinos começam em v1.
source "$(dirname "$0")/base"
esperar app01
esperar app02
test "$(sql db01 -c 'SELECT pg_is_in_recovery()')" = f
repor(){
  rota api app01 ready
  rota api app02 ready
  esperar app01
  esperar app02
}
provar(){
  local n h dupla
  local -a vistas=()
  for n in {1..6};do
    h=$(http /api/pronta -fi | tr -d '\r')
    dupla=$(awk 'tolower($1)=="x-replica:"{print $2}' <<< "$h")
    [[ $dupla = app01 || $dupla = app02 ]]
    test "$(awk 'tolower($1)=="x-no:"{print $2}' <<< "$h")" = "$dupla"
    grep -Fq "\"no\":\"$dupla\"" <<<"$h"
    vistas+=("$dupla")
  done
  test "$(printf '%s\n' "${vistas[@]}" | sort -u)" = "$1"
}
provar "$(printf 'app01\napp02')"
trap repor EXIT
rota api app02 drain
provar app01
echo 'Seis respostas públicas da API em app01'
viu=0
for n in {1..6};do
  html=$(http / -f)
  if pagina_util v1 app02 <<< "$html";then viu=1;break;fi
done
test "$viu" = 1
echo 'A página ainda leu a tarefa pela dupla de app02'
rota api app01 drain
test "$(http /api/pronta -o /dev/null -w '%{http_code}')" = 503
for porta in 8081 8082;do
  executar cliente curl -fsS --max-time 5 "http://127.0.0.1:$porta/api/pronta" | grep -Fq '"app":"tarefas"'
done
http / -f | pagina_util
echo 'Entrada da API em 503, duas prontidões internas e HTML preservados'
repor
trap - EXIT
provar "$(printf 'app01\napp02')"
echo 'As duas APIs voltaram à rotação'
```

### Executável `ops/sessao`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
alternar(){
  local origem destino codigo
  ambas app01 ready
  ambas app02 drain
  http /api/sessao -f -X POST -c /tmp/visita >/dev/null
  origem=$(http /api/sessao -f -b /tmp/visita)
  test "$origem" = Bia
  ambas app02 ready
  ambas app01 drain
  destino=$(http /api/sessao -b /tmp/visita -w ' %{http_code}')
  echo "app01=$origem, app02=$destino"
  test "$destino" = "$1"
  ambas app01 ready
}
trap 'ambas app01 ready;ambas app02 ready' EXIT
# O anel é persistente e as chaves são protegidas por certificado. O registro ainda é local.
alternar 'registro 401'
dc up -d cache
alterar REDIS 127.0.0.1:6379
dc up -d --no-deps api01 api02
for n in app01 app02;do esperar "$n";done
alternar 'Bia 200'
```

### Executável `ops/falha`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
esperar app01
esperar app02
trap 'dc start api01 >/dev/null' EXIT
executar cliente bash /ops/sondar >"$D/tempos" &
leitura=$!
sleep 1
inicio=$(date -u +%s%3N)
dc kill -s SIGKILL api01
detectado=
for i in {1..30};do
  if linha=$(estado show stat | grep '^api app01 DOWN ');then
    detectado=$(date -u +%s%3N)
    echo "$linha"
    break
  fi
  sleep 0.2
done
test -n "$detectado"
echo "UTC em ms, antes do corte=$inicio primeiro DOWN observado=$detectado"
echo "detecção observada até $((detectado-inicio)) ms"
wait "$leitura"
awk '{falhou=(NF!=4 || $2!="200" || $4!="0"); f+=falhou}
     END{print NR,"tentativas",f+0,"falhas"; if(NR!=42 || falhou)exit 1}' "$D/tempos"
dc start api01
esperar app01
trap - EXIT
total(){ sql db01 -c "SELECT count(*) FROM patio.itens WHERE nome='Pedido de Bia'"; }
antes=$(total)
executar cliente bash /ops/repetir recusar
test "$(total)" = "$antes"
chave=$(docker exec "$p-cliente-1" cat /proc/sys/kernel/random/uuid)
printf -v chave '%s%044d' "$chave" 0
executar cliente bash /ops/repetir "$chave"
test "$(( $(total)-antes ))" = 3
test "$(sql db01 -c "SELECT count(*) FROM patio.recibos WHERE chave='$chave'")" = 1
echo 'Dois itens sem chave, um com chave e conteúdo divergente recusado.'
# Segure a chave antes das duas gravações. A terceira sessão vê as duas esperas.
disputa=$(docker exec "$p-cliente-1" cat /proc/sys/kernel/random/uuid)
[[ $disputa =~ ^[0-9a-f-]{36}$ ]]
coproc GUARDA { sql db01 -v chave="$disputa"; }
guarda=$GUARDA_PID
printf '%s\n' 'BEGIN;' "SELECT 1 FROM pg_advisory_xact_lock(hashtextextended(:'chave',0));" >&"${GUARDA[1]}"
read -r -t 15 pronto <&"${GUARDA[0]}"
test "$pronto" = 1
executar cliente bash -euc '
  pedir(){
    curl -fsS --max-time 7 -H "Content-Type: application/json" -H "Idempotency-Key: $1" \
      -d "{\"nome\":\"Dupla-$1\",\"categoria\":\"Esmalte\"}" \
      -w " %{http_code}\n" "http://127.0.0.1:808$2/api/itens" > "/tmp/dupla-$2"
  }
  pedir "$1" 1 & a=$!
  pedir "$1" 2 & b=$!
  wait "$a"
  wait "$b"
  cat /tmp/dupla-1 /tmp/dupla-2
' _ "$disputa" > "$D/dupla" &
envio=$!
cat >&"${GUARDA[1]}" <<'SQL'
DO $$
BEGIN
  FOR n IN 1..300 LOOP
    IF (SELECT count(DISTINCT pediu.pid) FROM pg_locks guarda JOIN pg_locks pediu
        USING (locktype, database, classid, objid, objsubid)
        WHERE guarda.pid=pg_backend_pid() AND guarda.locktype='advisory'
          AND guarda.granted AND NOT pediu.granted) = 2 THEN RETURN; END IF;
    PERFORM pg_sleep(0.02);
  END LOOP;
  RAISE EXCEPTION 'Não houve duas esperas pela chave';
END $$;
COMMIT;
\q
SQL
wait "$guarda"
wait "$envio"
id=$(sql db01 -c "SELECT i.id FROM patio.itens i JOIN patio.recibos r ON r.id=i.id
  WHERE r.chave='$disputa' AND i.nome='Dupla-$disputa' AND r.nome=i.nome")
[[ $id =~ ^[1-9][0-9]*$ ]]
test "$(sql db01 -c "SELECT count(*) FROM patio.itens WHERE nome='Dupla-$disputa'")" = 1
test "$(sort "$D/dupla")" = "$(printf '{"id":%s} 200\n{"id":%s} 201' "$id" "$id")"
echo 'Duas esperas, um 201 e um 200 com o mesmo número.'
```

### Executável `ops/rodada`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
# Todas as alterações deste exercício precedem a promoção e usam db01.
if [[ $(sql db01 -c "SELECT nome FROM patio.itens WHERE id=1 AND arquivo IS NULL") != 'Pintar a travessa' ]];then
  echo 'Use uma bancada descartável com a tarefa 1 original sem anexo. A migração não foi iniciada.' >&2
  exit 1
fi
sql db01 < db/expandir.sql
# O estado projetado pelo controle tem cinco campos. Uma linha ausente
# ou duplicada, um estado divergente ou uma contagem ilegível bloqueia a troca.
livre_agora(){
  awk -v n="$1" -v esperado="${2:-DRAIN}" '$2==n {
    if (NF!=5 || $3!=esperado || $4!~/^[0-9]+$/ || $4!=0) erro=1
    vistos[$1]++
  } END{exit !(!erro && vistos["web"]==1 && vistos["api"]==1)}'
}
for invalida in 'api app01 DRAIN 0 7' 'web app01 DRAIN - 2' 'web app01 UP 0 2' 'web app01 DRAIN 1 2';do
  if printf '%s\n' 'api app01 DRAIN 0 7' "$invalida" | livre_agora app01;then exit 1;fi
done
printf '%s\n' 'api app01 DRAIN 0 7' 'web app01 DRAIN 0 2' | livre_agora app01

if printf '%s\n' 'api app01 DOWN 0 7' 'web app01 MAINT 0 2' | livre_agora app01 MAINT;then exit 1;fi
printf '%s\n' 'api app01 MAINT 0 7' 'web app01 MAINT 0 2' | livre_agora app01 MAINT

anexo=/api/itens/1/arquivo
conferir_anexo(){
  for porta in 8081 8082;do
    executar cliente bash -ec '
      curl -fsS --max-time 5 "http://127.0.0.1:$1$2" -o /tmp/recebido
      cmp /tmp/desenho /tmp/recebido
    ' bash "$porta" "$anexo" || return 1
  done
  echo 'Anexo idêntico nas duas APIs'
}

trocar(){
  local i=$1 v=$2 n=app0$1
  local acao=drain grupo
  # Após o 503 a candidata permanece fora. Não dependemos da saúde
  # dela para repor a versão anterior. Ainda exigimos zero sessões.
  if [[ $v == v1 ]];then acao=maint;fi
  ambas "$n" "$acao" || exit 1
  local livre=0
  for z in {1..15};do
    if estado show stat | livre_agora "$n" "${acao^^}"; then livre=1;break;fi
    sleep 1
  done
  if [[ $livre != 1 ]];then estado show stat >&2;return 2;fi
  echo "$n ${acao^^} sem sessões"
  if [[ $v == defeito ]];then
    wait "$envio" || exit 1
    grep -Fx '204' "$D/envio" || exit 1
    conferir_anexo || exit 1
  fi
  alterar "V$i" "$v" || exit 1
  dc up -d --no-deps "api0$i" || exit 1
  local ok=0
  for z in {1..16};do
    local pagina
    if executar cliente curl -fs --max-time 2 "http://127.0.0.1:808$i/api/pronta" | grep -Fq "\"revisao\":\"$v\"" &&
       pagina=$(executar cliente curl -fs --max-time 3 "http://127.0.0.1:300$i/") &&
       pagina_util "$v" "$n" <<< "$pagina";then
       ok=1;break
    fi
    sleep 0.5
  done
  if [[ $ok == 0 ]];then
    executar cliente curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:808$i/api/pronta"|grep -q 503 || return 2
    return 3
  fi
  # Se a injeção de falha não funcionou, não libere a candidata.
  if [[ $v == defeito ]];then return 2;fi
  if ambas "$n" ready && esperar "$n" && http /api/pronta -f;then return 0;fi
  # A liberação pode ter sido parcial. Tente retirar as duas rotas.
  for grupo in web api;do
    rota "$grupo" "$n" drain || echo "Confira o controle de $grupo/$n" >&2
  done
  estado show stat >&2 || :
  return 2
}
# Na interrupção, confira a retirada e as sessões antes de qualquer intervenção.
antes=$(docker inspect -f '{{.Id}}' "$p-api02-1")
esperar app01
esperar app02
rota api app02 drain
executar cliente bash -ec '
  head -c 65536 /dev/zero > /tmp/desenho
  bash /ops/http "$1" -f -X PUT -H "Content-Type: application/octet-stream" \
    --data-binary @/tmp/desenho --limit-rate 8192 --max-time 25 -o /dev/null -w "%{http_code}\n"
' bash "$anexo" >"$D/envio" &
envio=$!
ocupada=0
for z in {1..20};do
  if estado show stat | awk '$1=="api" && $2=="app01" && $4~/^[1-9][0-9]*$/ {ok=1} END{exit !ok}';then
    ocupada=1;break
  fi
  sleep 0.1
done
rota api app02 ready
esperar app02
if [[ $ocupada == 0 ]];then
  wait "$envio" || :
  echo 'Não foi possível observar o envio. Pare e verifique a bancada.' >&2
  exit 1
fi
echo 'Envio observado em app01'

if trocar 1 defeito;then exit 1;else test "$?" = 3;fi
test "$antes" = "$(docker inspect -f '{{.Id}}' "$p-api02-1")"
echo 'Candidata rejeitada. app02 preservada.'
trocar 1 v1
trocar 1 v2
conferir_anexo
http /api/itens -f |grep -q 'Pintar a travessa'
trocar 2 v2
conferir_anexo
estado show stat
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md) · [Continuar em D · Quem ficou autorizado a gravar](Montagem%20D%20-%20Quem%20ficou%20autorizado%20a%20gravar.md)
