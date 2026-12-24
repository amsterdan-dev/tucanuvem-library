# Como voltar depois de uma perda

Feche o terminal no papel logo após fazer uma cópia. Outro operador saberia em que ordem devolver os dados e as permissões? Vamos obrigar o procedimento a passar por um destino separado.

## Uma instalação nova

Acompanhe a identificação do laboratório desde a escolha dos nomes até a criação dos dois bancos. Marque as verificações que recusam permissões em excesso.

### Executável `laboratorio/lab`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
raiz=$PWD
lab=${PATIO_LAB:-estudo}
[[ $lab =~ ^[a-z0-9]{1,14}$ ]] || exit 2
nome=patio-$lab
l="$PWD/.estado/$lab"
api=${API_LAB:-$nome-api:v1}
web=${WEB_LAB:-$nome-web:v1}
sdk=mcr.microsoft.com/dotnet/sdk:10.0.405
pg=postgres:18.7-alpine
rede() { docker run --rm --network "container:$nome-db" "$@"; }
sondar() {
  if [[ $1 == verificar ]]; then
    local a b
    a=$(ultimo tarefas 'Queimar lote')
    b=$(ultimo catalogo 'Jarra azul')
    [[ $a =~ ^[1-9][0-9]*$ && $b =~ ^[1-9][0-9]*$ ]]
    set -- verificar "$a" "$b"
  fi
  rede -v "$l:/lab:ro" -v "$PWD/laboratorio:/prova:ro" "$sdk" bash /prova/testar.sh "$@"
}
banco() { docker exec -i "$nome-db" psql -X -v ON_ERROR_STOP=1 -U postgres "$@"; }
# Estes dois nomes são constantes da bancada. O registro inicial pode sair da lista.
ultimo() {
  banco -d "$1" -Atc "SELECT max(id) FROM patio.itens HAVING bool_or(id=1 AND nome='$2')"
}
sql() {
  banco -d "$1" -v dono="dono_$1" -v usuario="app_$1" < "db/$2.sql"
}
iniciar_banco() {
  docker run -d --rm --label "tucanuvem.patio=$lab" --name "$nome-db" --network none --memory 1024m \
    -e POSTGRES_PASSWORD_FILE=/run/secrets/postgres -v "$l/segredos:/run/secrets:ro" "$pg" >/dev/null
  for i in {1..60};do
    if docker exec "$nome-db" pg_isready -h 127.0.0.1 -U postgres -q;then break;fi
    sleep 1
  done
  banco < db/papeis.sql
}
parar() {
  if docker container inspect "$1" >/dev/null 2>&1; then
    test "$(docker inspect -f '{{index .Config.Labels "tucanuvem.patio"}}' "$1")" = "$lab"
    docker stop "$1"
  fi
  # O processo já saiu. O Docker ainda pode estar removendo o contêiner de --rm.
  local limite=$((SECONDS + 120)) lista
  while (( SECONDS < limite )); do
    lista=$(docker ps -aq --filter "name=^/$1$") || return 1
    if [[ -z $lista ]]; then return 0;fi
    sleep 1
  done
  echo "O Docker ainda não liberou o nome $1. Confira a bancada antes de repetir." >&2
  return 1
}
subir_api() {
  local i
  docker run --rm -d --label "tucanuvem.patio=$lab" --name "$nome-$1" --network "container:$nome-db" --memory 512m \
   -e APP="$1" -e BANCO=127.0.0.1 -e PORTA="$2" -e PROXY=127.0.0.1 \
   -v "$l/segredos/$1:/run/secrets/senha:ro" "$3" >/dev/null
  for i in {1..30};do
    if docker exec "$nome-$1" dotnet Patio.dll saude >/dev/null 2>&1;then return;fi
    sleep 1
  done
  return 1
}
subir_apps() {
  local x i
  for x in tarefas catalogo; do
    if [[ $x == tarefas ]];then i=1;else i=2;fi
    subir_api "$x" "808$i" "$api"
    docker run --rm -d --label "tucanuvem.patio=$lab" --name "$nome-web-$x" --network "container:$nome-db" --memory 384m \
      -e APP="$x" -e PORT="300$i" -e API_INTERNA="http://127.0.0.1:808$i" "$web" >/dev/null
  done
  docker run -d --rm --label "tucanuvem.patio=$lab" --name "$nome-porta" --network "container:$nome-db" \
    -v "$PWD/infra/Caddyfile:/etc/caddy/Caddyfile:ro" -v "$l/segredos/acesso:/run/secrets/acesso:ro" \
    -e TAREFAS=http://127.0.0.1:18081 -e CATALOGO=http://127.0.0.1:18082 \
    -e API_A=127.0.0.1:8081 -e WEB_A=127.0.0.1:3001 -e API_B=127.0.0.1:8082 \
    -e WEB_B=127.0.0.1:3002 caddy:2.11.9-alpine >/dev/null
  for porta in 18081 18082;do
    rede -v "$l/login:/login:ro" "$sdk" curl -fsS --netrc-file /login --retry 8 --retry-delay 1 --retry-connrefused -o /dev/null "http://127.0.0.1:$porta/"
  done
  rede "$sdk" curl -fsS --retry 8 --retry-connrefused --retry-delay 1 http://127.0.0.1:18081/api/pronta
}
source scripts/permissoes
case "${1:-}" in
  construir)
    if docker image inspect "$nome-api:v1" >/dev/null 2>&1 || docker image inspect "$nome-web:v1" >/dev/null 2>&1 || docker image inspect "$nome-api:v2" >/dev/null 2>&1;then
      echo 'Escolha outro PATIO_LAB ou reutilize as imagens existentes.' >&2;exit 2
    fi
    docker build --build-arg REVISAO=v1 -t "$nome-api:v1" api
    docker build --build-arg REVISAO=v2 -t "$nome-api:v2" api
    docker build --build-arg REVISAO=v1 -t "$nome-web:v1" web ;;
  iniciar)
    umask 077
    mkdir -p .estado
    mkdir "$l" "$l/segredos"
    for s in postgres tarefas catalogo grafana; do
      docker run --rm --network none "$sdk" openssl rand -hex 24 > "$l/segredos/$s"
      chmod 444 "$l/segredos/$s"
    done
    docker run --rm --network none "$sdk" openssl rand -hex 24 > "$l/chave"
    printf 'machine 127.0.0.1 login operador password %s\n' "$(cat "$l/chave")" > "$l/login"
    hash=$(docker run --rm -i --network none caddy:2.11.9-alpine caddy hash-password < "$l/chave")
    printf 'basic_auth {\n  operador %s\n}\n' "$hash" > "$l/segredos/acesso"
    iniciar_banco
    for x in tarefas catalogo;do sql "$x" 01;done
    subir_apps
    sondar inicio
    sondar verificar
    permissoes ;;
  copiar|restaurar) source laboratorio/cofre ;;
  parar-novo) nome="$nome-novo"; for s in porta web-tarefas web-catalogo tarefas catalogo db;do parar "$nome-$s";done ;;
  testar) sondar verificar; permissoes ;;
  publicar)
    [[ ${2:-} =~ ^v[12]$ ]] || exit 2
    antes=$(docker inspect -f '{{.Id}}' "$nome-catalogo")
    sql tarefas 02
    parar "$nome-tarefas"
    subir_api tarefas 8081 "$nome-api:$2"
    test "$antes" = "$(docker inspect -f '{{.Id}}' "$nome-catalogo")"
    sondar verificar
    sondar revisao "$2" ;;
  quebrar)
    docker inspect -f '{{.Image}}' "$nome-tarefas" > "$l/imagem"
    read -r imagem < "$l/imagem"
    [[ $imagem =~ ^sha256:[0-9a-f]{64}$ ]]
    : > "$l/avaria"
    parar "$nome-tarefas"
    subir_api tarefas 8099 "$imagem"
    comprovante=$(sondar avaria)
    printf '%s\n' "$comprovante" > "$l/avaria"
    echo "A 502, B leu e gravou $comprovante" ;;
  recuperar)
    read -r imagem < "$l/imagem"
    [[ $imagem =~ ^sha256:[0-9a-f]{64}$ ]]
    parar "$nome-tarefas"
    subir_api tarefas 8081 "$imagem"
    test "$(docker inspect -f '{{.Image}}' "$nome-tarefas")" = "$imagem"
    sondar verificar
    if [[ -s $l/avaria ]]; then
      read -r id marca < "$l/avaria"
      [[ $id =~ ^[1-9][0-9]*$ && $marca =~ ^Vaso-[a-f0-9-]+$ ]]
      guardado=$(banco -At -d catalogo -c "SELECT nome FROM patio.itens WHERE id=$id")
      test "$guardado" = "$marca"
      echo "Catálogo preservou $id $marca"
    else
      echo 'Tarefas voltou, mas falta o comprovante da escrita durante a pane.' >&2
      exit 1
    fi ;;
  medir)
    sondar amostra
    mapfile -t ids < <(docker ps -q --filter "label=tucanuvem.patio=$lab")
    (( ${#ids[@]} > 0 ))
    docker stats --no-stream --format '{{.Name}} {{.MemUsage}} {{.CPUPerc}}' "${ids[@]}" ;;
  sql) shift; banco "$@" ;;
  parar)
    for s in grafana prom node porta web-tarefas web-catalogo tarefas catalogo db;do
      parar "$nome-$s"
    done ;;
  *) echo "Uso: construir iniciar testar publicar v1|v2 quebrar recuperar medir sql copiar restaurar parar-novo parar"; exit 2 ;;
esac
```

### Arquivo `laboratorio/testar.sh`

```bash
#!/usr/bin/env bash
# Cliente do espaço de rede isolado. Só usa endereços de loopback.
set -euo pipefail
a=http://127.0.0.1:18081
b=http://127.0.0.1:18082
http() { curl --max-time 10 --netrc-file /lab/login -fsS "$@"; }
conferir_item() {
  local pagina
  pagina=$(http "$1/" | sed -E 's/<!--[^>]*-->//g')
  # ID numérico e nome de ensaio sem caracteres especiais.
  grep -Eq "<li [^>]*data-item=\"$2\"[^>]*><strong[^>]*>$3</strong>" <<< "$pagina"
}
gravar() {
  local arquivo status
  arquivo=$(mktemp)
  status=$(http -o "$arquivo" -w '%{http_code}' -H 'Content-Type: application/json' \
    -d "{\"nome\":\"$2\",\"categoria\":\"Barro\"}" "$1/api/itens")
  test "$status" = 201
  cat "$arquivo"
}
case "$1" in
  inicio)
    test "$(curl -so /dev/null -w '%{http_code}' "$a/")" = 401
    test "$(curl -so /dev/null -w '%{http_code}' "$b/")" = 401
    test "$(curl -fsS "$a/api/pronta" | grep -c tarefas)" = 1
    test "$(http -o /dev/null -w '%{http_code}' "$a/api/inexistente" || true)" = 404
    for corpo in '{"nome":"Copo","nome":"Jarra","categoria":"Barro"}' \
                 '{"nome":"Jarra","categoria":"Barro","quantidade":12}'; do
      status=$(curl --netrc-file /lab/login --max-time 10 -sS -o /dev/null -w '%{http_code}' \
        -H 'Content-Type: application/json' -d "$corpo" "$a/api/itens")
      test "$status" = 400
      http "$a/api/itens" | grep -Fq '"itens":[]'
    done
    echo 'JSON ambíguo e campo desconhecido recusados sem gravar'
    gravar "$a" "Queimar lote" | grep -Fx '{"id":1}'
    gravar "$b" "Jarra azul" | grep -Fx '{"id":1}'
    printf 'foto-sintetica-17' | http -X PUT -H 'Content-Type: application/octet-stream' --data-binary @- "$b/api/itens/1/arquivo" ;;
  verificar)
    for alvo in "$a" "$b"; do
      if [[ $alvo == "$a" ]]; then app=tarefas; titulo=Tarefas; id=$2
      else app=catalogo; titulo=Catálogo; id=$3; fi
      lista=$(http "$alvo/api/itens")
      grep -Fq "\"app\":\"$app\"" <<< "$lista"
      grep -Fq "\"itens\":[{\"id\":$id," <<< "$lista" || { echo "Primeiro item inesperado em $app" >&2; exit 1; }
      pagina=$(http "$alvo/" | sed -E 's/<!--[^>]*-->//g')
      grep -Fq ">$titulo</h1>" <<< "$pagina" || { echo "Título incorreto em $app" >&2; exit 1; }
      grep -Fq "data-item=\"$id\"" <<< "$pagina" || { echo "Falta o item $id no HTML de $app" >&2; exit 1; }
    done
    test "$(http "$b/api/itens/1/arquivo")" = foto-sintetica-17
    echo 'SSR, API e anexo conferidos' ;;
  retorno)
    for alvo in "$a" "$b"; do
      if [[ $alvo == "$a" ]]; then marca=Retorno-Tarefas; else marca=Retorno-Catalogo; fi
      arquivo=$(mktemp)
      status=$(http -o "$arquivo" -w '%{http_code}' -H 'Content-Type: application/json' \
        -d "{\"nome\":\"$marca\",\"categoria\":\"Barro\"}" "$alvo/api/itens")
      test "$status" = 201
      id=$(sed -nE 's/^\{"id":([1-9][0-9]*)\}$/\1/p' "$arquivo")
      test -n "$id"
      test "$id" -gt 1
      http "$alvo/api/itens" | grep -F "\"id\":$id,\"nome\":\"$marca\"" >/dev/null
      conferir_item "$alvo" "$id" "$marca"
      echo "$marca: 201 e leitura do item $id"
    done ;;
  revisao)
    [[ $2 =~ ^v[12]$ ]]
    resposta=$(http "$a/api/pronta")
    grep -Fq "\"app\":\"tarefas\",\"revisao\":\"$2\"" <<< "$resposta"
    pagina=$(http "$a/")
    # O HTML do Solid pode trazer comentários de hidratação entre os textos.
    sed -E 's/<!--[^>]*-->//g' <<< "$pagina" | grep -F ">Web v1 · API $2</footer>" >/dev/null
    echo "Tarefas, Web v1 · API $2" ;;
  avaria)
    test "$(curl --netrc-file /lab/login -so /dev/null -w '%{http_code}' "$a/api/pronta")" = 502
    http "$b/" | sed -E 's/<!--[^>]*-->//g' | grep -F '>Catálogo</h1>' >/dev/null
    marca=Vaso-$(cat /proc/sys/kernel/random/uuid)
    arquivo=$(mktemp)
    status=$(http -o "$arquivo" -w '%{http_code}' -H 'Content-Type: application/json' \
      -d "{\"nome\":\"$marca\",\"categoria\":\"Barro\"}" "$b/api/itens")
    test "$status" = 201
    id=$(sed -nE 's/^\{"id":([1-9][0-9]*)\}$/\1/p' "$arquivo")
    test -n "$id"
    http "$b/api/itens" | grep -F "\"id\":$id,\"nome\":\"$marca\"" >/dev/null
    conferir_item "$b" "$id" "$marca"
    echo "$id $marca" ;;
  amostra)
    for i in {1..20}; do http "$a/api/itens" >/dev/null;http "$b/" >/dev/null;done
    http http://127.0.0.1:8081/metricas | grep -E '^patio_(conexoes|http_seconds_count|erros_total)' ;;
  *) exit 2 ;;
esac
```

### Executável `laboratorio/bloqueio`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
n="patio-${PATIO_LAB:-estudo}-db"
docker exec "$n" psql -X -U postgres -d tarefas -v ON_ERROR_STOP=1 \
  -c 'BEGIN; LOCK TABLE patio.itens IN ACCESS EXCLUSIVE MODE; SELECT pg_sleep(14); ROLLBACK;' &
trava=$!
trap 'wait "$trava" || true' EXIT
observada=0
for i in {1..20};do
  if [[ $(docker exec "$n" psql -X -U postgres -d tarefas -Atc "SELECT count(*) FROM pg_locks WHERE relation='patio.itens'::regclass AND mode='AccessExclusiveLock' AND granted") == 1 ]];then observada=1;break;fi
  sleep 0.2
done
test "$observada" = 1
consulta() {
  docker run --rm --network "container:$n" mcr.microsoft.com/dotnet/sdk:10.0.405 \
    curl --max-time 8 -so /dev/null -w '%{http_code}' http://127.0.0.1:18081/api/pronta
}
verificar() { local codigo; codigo=$(consulta); echo "durante=$codigo"; test "$codigo" = 503; }
verificar &
pedido=$!
docker exec -i "$n" sh -es <<'OBSERVAR'
for i in $(seq 1 100); do
  dados=$(psql -X -U postgres -d tarefas -At -v ON_ERROR_STOP=1 -c "
    SELECT a.pid,a.wait_event_type,b.pid
    FROM pg_stat_activity a JOIN pg_locks b ON b.pid=ANY(pg_blocking_pids(a.pid))
    WHERE b.relation='patio.itens'::regclass AND b.mode='AccessExclusiveLock' AND b.granted
      AND a.datname='tarefas' AND a.usename='app_tarefas' AND a.wait_event_type='Lock'")
  if [ -n "$dados" ]; then printf 'vítima|espera|responsável\n%s\n' "$dados"; exit 0; fi
  sleep 0.1
done
echo 'A sonda não encontrou a espera dentro do prazo.' >&2
exit 1
OBSERVAR
wait "$pedido"
wait "$trava"
trap - EXIT
codigo=$(consulta)
echo "depois=$codigo"
test "$codigo" = 200
```

## Dois lados da conferência

Compare o que se mede antes e depois de restaurar. Contar arquivos não garante que o conteúdo de cada peça foi preservado.

### Arquivo `laboratorio/cofre`

```bash
#!/usr/bin/env bash
# Carregado pelo lab. A cópia "externa" aqui é só outro diretório local.
set -euo pipefail
destino="$l/cofre"
rest() {
  docker run --rm --user "$(id -u):$(id -g)" --network none \
    -v "$destino:/cofre" -w /cofre/entrada -e RESTIC_PASSWORD_FILE=/cofre/senha \
    -e RESTIC_REPOSITORY=/cofre/externo restic/restic:0.18.0 --no-cache "$@"
}
sinal() { banco -qAt -d "$1" < db/conferir.sql | sha256sum | cut -d' ' -f1; }
if [[ $1 == copiar ]];then
  umask 077
  mkdir "$destino"
  mkdir "$destino/entrada"
  docker run --rm --network none "$sdk" openssl rand -hex 32 > "$destino/senha"
  for app in tarefas catalogo;do
    docker exec "$nome-db" pg_dump -U postgres -Fc -x "$app" > "$destino/entrada/$app.dump"
    sinal "$app" > "$destino/entrada/$app.hash"
  done
  cp -a "$l/segredos" "$l/login" "$l/chave" infra db compose.yaml "$destino/entrada/"
  rest init
  rest backup --host patio --tag patio .
  rest check --read-data
  rest forget --dry-run --tag patio --keep-daily 7
  exit 0
fi
inicio=$SECONDS
test ! -e "$destino/saida"
rest restore latest --target /cofre/saida
origem=$destino/saida
if [[ -d $origem/cofre/entrada ]];then origem=$origem/cofre/entrada;fi
l="$l/novo"
mkdir "$l"
chmod 700 "$l"
cp -a "$origem/segredos" "$origem/login" "$origem/chave" "$l/"
nome="$nome-novo"
iniciar_banco
for app in tarefas catalogo;do
  docker exec -i "$nome-db" pg_restore -U postgres --role="dono_$app" --no-owner --no-acl \
    --exit-on-error --single-transaction -d "$app" < "$origem/$app.dump"
  sql "$app" 01
  test "$(sinal "$app")" = "$(cat "$origem/$app.hash")"
  echo "$app: conteúdo conferido"
done
subir_apps
sondar verificar
permissoes
# Só no destino recém-criado, depois da comparação com a origem.
sondar retorno
sondar verificar
for app in tarefas catalogo; do
  if [[ $(sinal "$app") == "$(cat "$origem/$app.hash")" ]]; then
    echo "A nova escrita não apareceu no banco recuperado de $app" >&2
    exit 1
  fi
done
echo "recuperação=$((SECONDS-inicio))s"
```

### Arquivo `laboratorio/confrontar`

```bash
#!/usr/bin/env bash
set -euo pipefail
alvo=https://catalogo.test:9443
curl_local(){
  curl --noproxy '*' -sS --max-time 5 --resolve catalogo.test:9443:127.0.0.1 \
    --resolve tarefas.test:9443:127.0.0.1 --cacert /ca.crt "$@"
}
# Espere a primeira emissão local sem desativar a verificação de identidade.
for tentativa in {1..25};do
  if curl_local -f "$alvo/api/pronta" >/dev/null 2>&1;then break;fi
  sleep 0.3
done
curl_local -f "$alvo/api/pronta" >/dev/null
erro=0
curl_local -o /dev/null https://127.0.0.1:9443/api/pronta 2>/dev/null || erro=$?
# Sem o nome correto a negociação pode falhar já na escolha do certificado.
[[ $erro == 35 || $erro == 60 ]]
echo "IP sem o nome do certificado recusado pelo curl ($erro)"
test "$(curl_local "$alvo/api/itens?lote=7" -o /dev/null -w '%{http_code}')" = 401
echo 'Catálogo sem credencial 401'
conferir(){
  local esperado=$1 recebido
  shift
  recebido=$(curl_local -w '%{http_code}' "$@")
  recebido=${recebido//$'\n'/ }
  echo "$recebido"
  if [[ $esperado != "$recebido" ]];then echo "Esperava $esperado" >&2;exit 1;fi
}
conferir 'api-catalogo /api/itens?lote=7 https ausente 200' --netrc-file /cliente "$alvo/api/itens?lote=7"
conferir 'web-catalogo /apicultura https ausente 200' --netrc-file /cliente "$alvo/apicultura"
conferir 'api-tarefas /api/pronta https ausente 200' -H 'X-Forwarded-Proto: http' --netrc-file /cliente https://tarefas.test:9443/api/pronta
conferir 'api-catalogo /api/pronta https ausente 200' "$alvo/api/pronta"
conferir 'api-catalogo /api/itens?lote=7 - ausente 200' 'http://127.0.0.1:18090/api/itens?lote=7'
conferir 'api-catalogo /itens?lote=7 - ausente 404' 'http://127.0.0.1:18091/api/itens?lote=7'
echo 'Caminho preservado, prefixo retirado e credencial contida na entrada'
```

### Arquivo `laboratorio/consultar.mjs`

```javascript
import {readFileSync} from 'node:fs'
import assert from 'node:assert/strict'
const chave = readFileSync('/senha','utf8').trim()
const painel = JSON.parse(readFileSync('/paineis/patio.json','utf8'))
const url = 'http://127.0.0.1:3300/api/dashboards/uid/patio-vps'
for(let i=0; i<30; i++){
  try {
    const r = await fetch(url,{headers:{authorization:'Basic '+Buffer.from('admin:'+chave).toString('base64')}})
    if(r.ok && (await r.json()).dashboard.panels.length===8){console.log('Grafana: 8 painéis');break}
  } catch {}
  if(i===29)throw Error('Painel indisponível')
  await new Promise(r=>setTimeout(r,1000))
}
for(const p of painel.panels){
  const q = p.targets[0].expr
  const url = 'http://127.0.0.1:9090/api/v1/query?query='+encodeURIComponent(q)
  const r = await (await fetch(url)).json()
  assert.equal(r.status,'success')
  const series = r.data.result
  console.log(p.title,series.length,series.map(s=>s.value[1]).join(','))
  assert.ok(series.length>0 && series.every(s=>Number.isFinite(+s.value[1])))
  if(q.includes('patio_')) assert.equal(series.filter(s=>Number.isFinite(+s.value[1])).length,2)
  if(q==='up') assert.ok(series.length===3 && series.every(s=>s.value[1]==='1'))
}
```

### Executável `laboratorio/observar`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
lab=${PATIO_LAB:-estudo}
[[ $lab =~ ^[a-z0-9]{1,14}$ ]] || exit 2
nome=patio-$lab
l=$PWD/.estado/$lab
if [[ -e $l/prometheus.yml ]]; then
  echo 'A observação já foi preparada nesta bancada. Para praticar de novo, comece em uma etapa 07 nova.' >&2
  exit 2
fi
# O exportador de teste não recebe a raiz nem o namespace de processos do host.
rede="container:$nome-db"
sed -e 's/15s/3s/g' -e 's/api-tarefas:8080/127.0.0.1:8081/' -e 's/api-catalogo:8080/127.0.0.1:8082/' \
    -e 's/node:9100/127.0.0.1:9100/' obs/prometheus.yml > "$l/prometheus.yml"
chmod 444 "$l/prometheus.yml"
docker run --rm --network none --entrypoint promtool -v "$PWD/obs:/etc/prometheus:ro" prom/prometheus:v3.17.0 check config /etc/prometheus/prometheus.yml
docker run --rm -d --label "tucanuvem.patio=$lab" --name "$nome-node" --network "$rede" --memory=128m prom/node-exporter:v1.9.1 '--collector.filesystem.fs-types-exclude=^(proc|sysfs|tmpfs)$'
docker run --rm -d --label "tucanuvem.patio=$lab" --name "$nome-prom" --network "$rede" --memory=512m \
  -v "$l/prometheus.yml:/etc/prometheus/prometheus.yml:ro" -v "$PWD/obs/alertas.yml:/etc/prometheus/alertas.yml:ro" prom/prometheus:v3.17.0
docker run --rm -d --label "tucanuvem.patio=$lab" --name "$nome-grafana" --network "$rede" --memory=384m \
  -e PROM_URL=http://127.0.0.1:9090 -e GF_SECURITY_ADMIN_PASSWORD__FILE=/run/secrets/grafana \
  -e GF_SERVER_HTTP_PORT=3300 -v "$l/segredos/grafana:/run/secrets/grafana:ro" \
  -v "$PWD/obs/provisioning:/etc/grafana/provisioning:ro" -v "$PWD/obs/paineis:/var/lib/paineis:ro" grafana/grafana:13.4.0
sleep 8
bash laboratorio/lab medir
sleep 5
docker run --rm --network "$rede" -v "$PWD/obs/paineis:/paineis:ro" \
  -v "$l/segredos/grafana:/senha:ro" -v "$PWD/laboratorio/consultar.mjs:/prova.mjs:ro" node:26.14.0-alpine node /prova.mjs
```

## As tarefas de manutenção

Separe as ações que dependem de quem administra a máquina das que podem usar a conta de serviço. Apenas salve os modelos. Ativar temporizadores e abrir acesso remoto ficam fora do ensaio.

### Arquivo `infra/backup.env.example`

```example
RESTIC_REPOSITORY=sftp:cofre:/dados/patio
RESTIC_PASSWORD_FILE=/etc/patio/cofre.chave
```

### Arquivo `infra/patio-copia.service`

```service
[Unit]
Description=Cópia externa do Pátio
After=docker.service network-online.target
Wants=network-online.target
OnFailure=patio-alerta.service
[Service]
Type=oneshot
EnvironmentFile=/etc/patio/backup.env
ExecStart=/bin/bash /srv/patio/scripts/copia
UMask=0077
TimeoutStartSec=1h
```

### Arquivo `infra/patio-copia.timer`

```timer
[Unit]
Description=Cópia diária do Pátio
[Timer]
OnCalendar=*-*-* 02:15:00 UTC
Persistent=true
[Install]
WantedBy=timers.target
```

### Arquivo `infra/sshd.conf.example`

```example
# Somente depois de testar a sessão com chave e o acesso de resgate.
PubkeyAuthentication yes
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin no
```

### Executável `scripts/copia`

```bash
#!/usr/bin/env bash
set -euo pipefail
umask 077
cd /srv/patio
: "${RESTIC_REPOSITORY:?}" "${RESTIC_PASSWORD_FILE:?}"
[[ $RESTIC_REPOSITORY == sftp:* ]] || exit 2
exec 9>/run/patio-copia.lock
flock -n 9 || exit 3
exec 7>.estado/tarefas.lock
exec 8>.estado/catalogo.lock
flock -w 60 7
flock -w 60 8
for app in tarefas catalogo; do
  estado=".estado/$app.env"
  [[ -s $estado && ! -L $estado ]] || exit 2
  [[ $(sed -n 's/^APP=//p' "$estado") == "$app" ]] || exit 2
  for campo in APP API WEB SHA PROXY; do
    [[ $(grep -c "^$campo=" "$estado") == 1 ]] && grep -q "^$campo=[^[:space:]]" "$estado" || exit 2
  done
  bash scripts/app "$app" config --quiet
done
d=$(mktemp -d /var/backups/patio.XXXXXXXX)
trap 'rm -rf -- "$d"' EXIT
for app in tarefas catalogo; do
  docker compose exec -T db pg_dump -U postgres -Fc -x "$app" > "$d/$app.dump"
  docker compose exec -T db pg_restore --list < "$d/$app.dump" > /dev/null
done
cp -a .env .segredos .estado/tarefas.env .estado/catalogo.env infra compose.yaml apps db scripts "$d/"
(cd "$d"; sha256sum tarefas.dump catalogo.dump tarefas.env catalogo.env > SHA256SUMS
 restic backup --host patio --tag patio .)
restic check
restic forget --host patio --tag patio --group-by host,tags --keep-daily 7 --keep-weekly 4 --keep-monthly 6
date -u +%FT%TZ > .estado/ultima-copia
```

### Executável `scripts/restaurar`

```bash
#!/usr/bin/env bash
# Usar apenas em servidor limpo com PostgreSQL de destino ainda sem os dois bancos.
set -euo pipefail
umask 077
cd /srv/patio
[[ $# == 2 && $1 == --destino-novo && $2 == /* ]] || exit 2
d=$2
(cd "$d"; sha256sum -c SHA256SUMS)
psql_admin() { docker compose exec -T db psql -X -U postgres -v ON_ERROR_STOP=1 "$@"; }
test "$(psql_admin -Atc "SELECT count(*) FROM pg_database WHERE datname IN ('tarefas','catalogo')")" = 0
psql_admin < db/papeis.sql
for app in tarefas catalogo;do
  docker compose exec -T db pg_restore -U postgres --role="dono_$app" --no-owner --no-acl \
    --exit-on-error --single-transaction -d "$app" < "$d/$app.dump"
  bash scripts/migrar "$app" 01
  psql_admin -d "$app" -c 'ANALYZE patio.categorias, patio.itens; SELECT count(*) FROM patio.itens;'
done
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20O%20que%20cabe%20na%20primeira%20m%C3%A1quina.md) · [Continuar em E · A troca que preserva o catálogo](Montagem%20E%20-%20A%20troca%20que%20preserva%20o%20cat%C3%A1logo.md)
