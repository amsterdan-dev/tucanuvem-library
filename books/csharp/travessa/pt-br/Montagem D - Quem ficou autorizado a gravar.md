# Quem ficou autorizado a gravar

Uma réplica responde à leitura. Isso permite encerrar o banco antigo? Compare a última escrita reconhecida com os dados presentes na cópia antes de escolher um novo responsável.

## Uma mudança com e sem aviso

Em `promover` compare as decisões de uma troca planejada com as de uma surpresa. Rastreie a ação que impede o antigo responsável de aceitar novas escritas durante a troca.

### Executável `ops/replica`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
source ops/fluxo
duplicar db02 5432
atingir "$(lsn db01)" db02
sql db02 -c 'SELECT pg_wal_replay_pause()'
trap "sql db02 -c 'SELECT pg_wal_replay_resume()'" EXIT
for z in {1..25};do
  [[ $(sql db02 -c 'SELECT pg_get_wal_replay_pause_state()') == paused ]] && break
  sleep 0.2
done
test "$(sql db02 -c 'SELECT pg_get_wal_replay_pause_state()')" = paused
lote verniz
alvo=$(lsn db01)
test "$(existe db01 verniz)" = 1
recebido=f
for z in {1..100};do
  recebido=$(sql db02 -c "SELECT pg_last_wal_receive_lsn()>='$alvo'::pg_lsn
                             AND pg_last_wal_replay_lsn()<'$alvo'::pg_lsn")
  if [[ $recebido == t ]];then break;fi
  sleep 0.25
done
test "$recebido" = t
echo 'WAL recebido, replay ainda atrás do alvo'
test "$(existe db02 verniz)" = 0
sql db01 < db/estado.sql
sql db02 -c "SELECT pg_wal_lsn_diff('$alvo',pg_last_wal_replay_lsn())"
sql db02 -c 'SELECT pg_wal_replay_resume()'
trap - EXIT
atingir "$alvo" db02
test "$(existe db02 verniz)" = 1
# Uma linha administrativa descartável, sem recibo de cliente.
sql db01 -c "INSERT INTO patio.itens(nome,categoria) VALUES ('Amostra de descarte',1)"
executar db01 pg_dump -U postgres -Fc -d tarefas > "$D/antes.dump"
atingir "$(lsn db01)" db02
q="SELECT count(*) FROM patio.itens WHERE nome='Amostra de descarte'"
test "$(sql db02 -c "$q")" = 1
sql db01 -c "DELETE FROM patio.itens WHERE nome='Amostra de descarte'"
atingir "$(lsn db01)" db02
test "$(sql db02 -c "$q")" = 0
executar db01 createdb -U postgres conferencia
executar db01 pg_restore -U postgres -d conferencia -1 < "$D/antes.dump"
test "$(sql db01 -d conferencia -c "$q")" = 1
echo 'Atraso, convergência, remoção replicada e restauração em outra base confirmados.'
```

### Arquivo `ops/fluxo`

```text
# Funções usadas apenas dentro da bancada
duplicar(){
  local n=$1 porta=$2
  dc run --rm -T --no-deps --entrypoint sh -e ORIGEM=127.0.0.1 -e PORTA="$porta" -e NO="$n" \
     -v "$PWD/db/copiar:/copiar:ro" "$n" /copiar
  dc up -d --no-deps "$n"
  pronto "$n"
  test "$(sql "$n" -c 'SELECT pg_is_in_recovery()')" = t
}
atingir(){
  local lsn=$1 n=$2 i
  for i in {1..100};do
    if [[ $(sql "$n" -c "SELECT pg_last_wal_replay_lsn()>='$lsn'::pg_lsn") == t ]];then return 0;fi
    sleep 0.25
  done
  echo "Destino não alcançou $lsn" >&2
  return 1
}
lote(){
  local recibo arquivo=${2:-confirmados}
  [[ $arquivo == confirmados || $arquivo == reconciliados ]] || return 2
  recibo=$(http /api/itens -f -H 'Content-Type: application/json' -H "Idempotency-Key: $1" \
    -d "{\"nome\":\"$1\",\"categoria\":\"Esmalte\"}")
  [[ $recibo =~ ^\{\"id\":[1-9][0-9]*\}$ ]] || return 1
  printf '%s %s\n' "$recibo" "$1" >> "$D/$arquivo"
}
item(){
  [[ $2 =~ ^(verniz|seco|forno|isolado)$ ]] || return 2
  sql "$1" -c "SELECT r.id FROM patio.recibos r
      JOIN patio.itens i ON i.id=r.id AND i.nome=r.nome
      JOIN patio.categorias c ON c.id=i.categoria AND c.nome=r.categoria
      WHERE r.chave='$2' AND r.nome='$2' AND r.categoria='Esmalte'"
}
existe(){ local id; id=$(item "$1" "$2") || return 1; if [[ -n $id ]];then echo 1;else echo 0;fi; }
conferir_lista(){
  local arquivo=$1 modo=$2
  awk -v modo="$modo" '
    BEGIN {esperado["verniz"]=1; esperado["seco"]=1
           if(modo=="surpresa") esperado["isolado"]=1
           if(modo!="antes") esperado["forno"]=1}
    NF!=2 || $1 !~ /^\{"id":[1-9][0-9]*\}$/ || !($2 in esperado) || ++viu[$2]!=1 {exit 1}
    END {for(nome in esperado) if(viu[nome]!=1) exit 1}
  ' "$arquivo"
}
lsn(){ sql "$1" -c "SELECT pg_create_restore_point('travessa-' || clock_timestamp()::text)"; }
```

### Executável `ops/promover`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
source ops/fluxo
modo=${1:-planejada}
[[ $modo == planejada || $modo == surpresa ]] || exit 2
test "$(sql db01 -c 'SELECT pg_is_in_recovery()')" = f
test "$(sql db02 -c 'SELECT pg_is_in_recovery()')" = t
test "$(existe db02 verniz)" = 1
comprovar_origem(){
  local nome=$1 id
  id=$(item db01 "$nome")
  test -n "$id"
  grep -Fxq "{\"id\":$id} $nome" "$D/confirmados"
}
comprovar_origem verniz
lote seco
conferir_lista "$D/confirmados" antes
comprovar_origem seco
atingir "$(lsn db01)" db02
if [[ $modo == planejada ]];then
  inicio=$(date -u +%s%3N)
  dc stop -t 8 web01 web02 api01 api02
  alvo=$(lsn db01)
  atingir "$alvo" db02
  dc stop -t 15 db01
else
  # Desconecte só o receptor descartável. Uma pausa do replay ainda receberia o WAL.
  sql db02 -c "ALTER SYSTEM SET primary_conninfo='host=127.0.0.1 port=1 user=fluxo connect_timeout=2'"
  sql db02 -c 'SELECT pg_reload_conf()'
  for i in {1..40};do
    if [[ $(sql db01 -c 'SELECT count(*) FROM pg_stat_replication') == 0 ]];then break;fi
    sleep 0.25
  done
  test "$(sql db01 -c 'SELECT count(*) FROM pg_stat_replication')" = 0
  lote isolado
  comprovar_origem isolado
  test "$(existe db02 isolado)" = 0
  inicio=$(date -u +%s%3N)
  dc kill -s SIGKILL db01
fi
# Remova o processo e sua definição em execução. O volume antigo permanece separado.
test "$(docker inspect -f '{{.State.Running}} {{.HostConfig.RestartPolicy.Name}}' "$p-db01-1")" = 'false no'
dc rm -f db01
if docker inspect "$p-db01-1" >/dev/null 2>&1;then exit 1;fi
test "$(sql db02 -c 'SELECT pg_promote(true,30)')" = t
test "$(sql db02 -c 'SELECT pg_is_in_recovery()')" = f
alterar DESTINO 5433
dc up -d --no-deps api01 api02 web01 web02
esperar app01
esperar app02
lote forno
test "$(existe db02 forno)" = 1
echo "$modo, até gravar novamente: $(( $(date -u +%s%3N)-inicio )) ms"
conferir_lista "$D/confirmados" "$modo"
perdidos=0
lidos=0
while read -r recibo nome <&3; do
  lidos=$((lidos+1))
  id=$(item db02 "$nome")
  if [[ $recibo != "{\"id\":$id}" ]];then
    echo "Divergência confirmada: $nome"
    [[ $modo == surpresa && $nome == isolado && -z $id ]] || exit 1
    test "$(sql db02 -c "SELECT count(*) FROM patio.recibos WHERE chave='isolado'")" = 0
    perdidos=$((perdidos+1))
  fi
done 3< "$D/confirmados"
esperados=3
if [[ $modo == surpresa ]];then esperados=4;fi
test "$lidos" = "$esperados"
echo "Recibos comparados=$lidos"
echo "Recibos divergentes=$perdidos"
if [[ $modo == surpresa ]];then
  test "$perdidos" = 1
  test "$(existe db02 isolado)" = 0
  # Decisão explícita de reconciliação da única tarefa fictícia.
  lote isolado reconciliados
  test "$(existe db02 isolado)" = 1
  conferir_lista "$D/confirmados" "$modo"
  test "$(wc -l < "$D/reconciliados")" = 1
  test "$(cat "$D/reconciliados")" = "{\"id\":$(item db02 isolado)} isolado"
else test "$perdidos" = 0;fi
duplicar retorno 5433
atingir "$(lsn db02)" retorno
for chave in verniz seco forno isolado; do
  if [[ $modo == planejada && $chave == isolado ]];then continue;fi
  test "$(existe retorno "$chave")" = 1
  test "$(item db02 "$chave")" = "$(item retorno "$chave")"
done
test "$(sql db02 -c "SELECT count(*) FROM pg_stat_replication WHERE application_name='retorno' AND state='streaming'")" = 1
sql db02 < db/estado.sql
echo 'retorno em streaming, cópia nova no lugar de db01'
```

### Executável `ops/entrada`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
trap 'dc start lb01 >/dev/null' EXIT
dc stop -t 2 lb01
if http /api/pronta -f;then exit 1;else test "$?" = 7;fi
for porta in 8081 8082; do executar cliente curl -fsS "http://127.0.0.1:$porta/api/pronta";done
dc start lb01
esperar app01
esperar app02
http /api/pronta -f
trap - EXIT
```

## Uma intervenção que se pode repetir

Procure a diferença entre aplicar uma configuração e observar uma segunda aplicação sem mudanças. Salve o inventário de estudo sem acrescentar máquinas pessoais.

### Arquivo `ansible/Dockerfile`

```dockerfile
FROM python:3.13-slim
RUN pip install --no-cache-dir ansible-core==2.20.2
ENV HOME=/tmp ANSIBLE_LOCAL_TEMP=/tmp/ansible
WORKDIR /obra
ENTRYPOINT ["ansible-playbook"]
```

### Arquivo `ansible/inventario.ini`

```ini
[portas]
lb01 ansible_host=10.77.40.10
lb02 ansible_host=10.77.40.11
[aplicacoes]
app01 ansible_host=10.77.40.21
app02 ansible_host=10.77.40.22
[bancos]
db01 ansible_host=10.77.40.31
db02 ansible_host=10.77.40.32
[all:vars]
ansible_user=oficina
ansible_connection=local
ansible_python_interpreter=/usr/local/bin/python
ansible_remote_tmp=/tmp/remoto
```

### Arquivo `ansible/aplicar.yml`

```yaml
- name: Aplicar o pacote do convidado selecionado
  hosts: all
  gather_facts: false
  serial: 1
  tasks:
    - name: Validar identidade e origem antes de escrever
      ansible.builtin.assert:
        that:
          - inventory_hostname in ['lb01','lb02','app01','app02','db01','db02']
          - lookup('ansible.builtin.file', '/origem/' + inventory_hostname + '/no') == inventory_hostname
    - name: Sincronizar apenas arquivos do pacote
      ansible.builtin.copy:
        src: "/origem/{{ inventory_hostname }}/"
        dest: "/destino/{{ inventory_hostname }}/"
        mode: preserve
        directory_mode: "0700"
      no_log: true
    - name: Conferir a identidade aplicada
      ansible.builtin.command:
        argv: [cat, "/destino/{{ inventory_hostname }}/no"]
      register: verificado
      changed_when: false
      failed_when: verificado.stdout != inventory_hostname
```

### Executável `ops/configurar`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
test -d "$D/pacotes" || bash vm/pacotes padrao
for n in lb01 lb02 db01 db02 app01 app02;do
  if [[ ! -s "$D/pacotes/$n/no" ]];then
    echo 'Configuração exige os seis destinos do perfil padrao. Use uma nova bancada.' >&2
    exit 2
  fi
done
mkdir -p "$D/instalado"
aplicar(){
  docker run --rm --network none -e ANSIBLE_REMOTE_TEMP=/tmp/remoto --user "$(id -u):$(id -g)" -v "$PWD/ansible:/obra:ro" \
    -v "$D/pacotes:/origem:ro" -v "$D/instalado:/destino" "$p-controle:v1" \
    -i inventario.ini --forks 1 aplicar.yml
}
aplicar > "$D/primeiro"
aplicar > "$D/segundo"
tail -7 "$D/primeiro"
tail -7 "$D/segundo"
test "$(grep -c 'changed=0 .*unreachable=0 .*failed=0' "$D/segundo")" = 6
for n in lb01 lb02 db01 db02 app01 app02;do diff -qr "$D/pacotes/$n" "$D/instalado/$n";done
echo 'Seis destinos iguais, segundo passe sem mudanças'
```

### Executável `ops/repetir`

```bash
#!/bin/bash
set -eu
enviar(){ bash /ops/http /api/itens -H 'Content-Type: application/json' -d '{"nome":"Pedido de Bia","categoria":"Esmalte"}' "$@"; }
if [[ $1 == recusar ]]; then
for forma in repetida combinada vazia longa; do
  case "$forma" in
    repetida) opcoes=(-H 'Idempotency-Key: a' -H 'Idempotency-Key: b') ;;
    combinada) opcoes=(-H 'Idempotency-Key: a,b') ;;
    vazia) opcoes=(-H 'Idempotency-Key;') ;;
    longa) opcoes=(-H "Idempotency-Key: $(printf '%081d' 1)") ;;
  esac
  test "$(enviar "${opcoes[@]}" -o /dev/null -w '%{http_code}')" = 400
done
echo 'Quatro formas de chave inválida recusadas.'
exit 0
fi
[[ ${#1} == 80 ]]
# O cliente sai depois da confirmação SQL e antes da resposta.
if enviar -H 'X-Atrasar-Recibo: sim' --max-time 0.65; then exit 1;else test "$?" = 28;fi
enviar -f;echo
if enviar -H "Idempotency-Key: $1" -H 'X-Atrasar-Recibo: sim' --max-time 0.65; then exit 1;else test "$?" = 28;fi
test "$(enviar -H "Idempotency-Key: $1" -o /tmp/recibo -w '%{http_code}')" = 200
test "$(bash /ops/http /api/itens -H 'Content-Type: application/json' -d '{"nome":"Outro","categoria":"Esmalte"}' -H "Idempotency-Key: $1" -o /dev/null -w '%{http_code}')" = 409
cat /tmp/recibo;echo
```

## Um diagnóstico que cabe no plantão

Antes de olhar o roteiro completo, escreva qual observação você faria se uma de cada dez visitas falhasse. O roteiro costura os ensaios com um limite de capítulo. A opção de surpresa altera o que você deve esperar da promoção.

Para investigar o plantão do capítulo 12 sem antecipar a solução, transcreva o próximo arquivo agora e deixe a leitura comentada para depois do seu diagnóstico.

### Executável `ops/incidente`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
inventario(){
  sql db02 -c "SELECT json_build_array(i.id,i.nome,c.nome,encode(sha256(i.arquivo),'hex'),r.chave,r.nome,r.categoria)
    FROM patio.itens i JOIN patio.categorias c ON c.id=i.categoria
    LEFT JOIN patio.recibos r ON r.id=i.id ORDER BY i.id,r.chave"
}
case "$1" in
 iniciar)
  esperar app01;esperar app02
  inventario > "$D/antes.incidente"
  test -s "$D/antes.incidente"
  rota web app01 drain
  rota api app02 drain
  # Falha reproduzível de configuração na web 02. O restante dos componentes fica intacto.
  printf '%s\n' 'services:' '  web02:' '    environment:' '      APP: catalogo' > "$D/desvio.yaml"
  dc -f "$D/desvio.yaml" up -d --no-deps --force-recreate web02
  # A primeira recusa pode durar apenas o tempo de subir o Node.
  # A falha deve persistir com web02 respondendo e fora da rotação.
  confirmado=0
  for z in {1..25};do
    if executar cliente curl -s --max-time 3 http://127.0.0.1:3002/ | grep -q 'Lista indisponível' &&
       estado show stat | awk '$1=="web" && $2=="app02" && $3=="DOWN" {ok=1} END{exit !ok}' &&
       [[ $(http / -w '%{http_code}' -o /dev/null) == 503 ]];then
      confirmado=1;break
    fi
    sleep 1
  done
  if [[ $confirmado != 1 ]];then
    estado show stat >&2
    executar cliente curl -s --max-time 3 http://127.0.0.1:3002/ -o /dev/null -w 'web02 HTTP %{http_code}\n' >&2
    echo 'Não foi possível confirmar o incidente.' >&2
    exit 1
  fi
  http /api/itens -f | grep -q 'Pintar a travessa'
  echo 'Incidente pronto para investigar' ;;
 recuperar)
  ambas app01 ready
  dc up -d --no-deps --force-recreate web02
  ambas app02 ready
  esperar app01;esperar app02
  http / -f | pagina_util
  for i in 1 2;do
    v=$(awk -F= -v nome="V$i" 'BEGIN{v="v1"} $1==nome{v=$2} END{print v}' "$D/versoes")
    [[ $v == v1 || $v == v2 ]]
    executar cliente curl -fsS --max-time 5 "http://127.0.0.1:300$i/" | pagina_util "$v" "app0$i"
  done
  inventario > "$D/depois.incidente"
  cmp "$D/antes.incidente" "$D/depois.incidente"
  test "$(sql db02 -c 'SELECT count(*) FROM patio.recibos r LEFT JOIN patio.itens i ON i.id=r.id LEFT JOIN patio.categorias c ON c.id=i.categoria WHERE i.id IS NULL OR i.nome IS DISTINCT FROM r.nome OR c.nome IS DISTINCT FROM r.categoria')" = 0
  echo 'HTML, quantidade e recibos conferidos' ;;
 *) exit 2 ;;
esac
```

### Executável `ops/limite`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
test "$(sql db02 -c 'SELECT pg_is_in_recovery()')" = f
repor(){
  sql db02 -c "ALTER ROLE app_tarefas CONNECTION LIMIT 12"
  dc start api02 web02
  esperar app02
  esperar app01
}
trap repor EXIT
esperar app01
dc stop -t 5 web02 api02
# O processo pode ter parado antes de o balanceador notar sua ausência.
for i in {1..30};do
  if estado show stat | grep -q '^api app02 DOWN ';then break;fi
  sleep 0.3
done
estado show stat | grep '^api app02 DOWN '
primeira(){
  http /api/pronta -f | grep -F '"no":"app01"'
}
primeira
sql db02 -c "ALTER ROLE app_tarefas CONNECTION LIMIT 1"
primeira
dc start api02
teste(){ executar cliente curl -sS --max-time 7 -o /dev/null -w '%{http_code}' "http://127.0.0.1:8082/api/$1"; }
for i in {1..30};do
  if [[ $(teste viva 2>/dev/null) == 200 ]];then break;fi
  sleep 0.4
done
test "$(teste viva)" = 200
test "$(teste pronta)" = 503
primeira
sql db02 -c "SELECT application_name,count(*) FROM pg_stat_activity WHERE usename='app_tarefas' GROUP BY 1"
echo 'app02 viva=200 pronta=503'
trap - EXIT
repor
```

### Arquivo `ops/medir.mjs`

```javascript
import assert from 'node:assert/strict'
const ler=async url=>(await fetch('http://127.0.0.1:'+url)).json()
let spans=[]
for(let i=0;i<15;i++){
  await new Promise(r=>setTimeout(r,1000))
  try{
    const t=await ler('16686/api/traces/'+process.argv[2])
    spans=t.data[0].spans
    if(spans.length>=2)break
  }catch{}
}
assert.ok(spans.length>=2)
for(const s of spans)console.log(s.operationName,s.duration/1000,'ms',s.traceID)
assert.ok(spans.some(s=>s.tags.some(t=>t.key.startsWith('db.'))))
for(const expr of ['up','patio_conexoes','patio_http_seconds_count','patio_erros_total']){
  const r=await ler('9090/api/v1/query?query='+encodeURIComponent(expr))
  assert.equal(r.data.result.length,2)
  console.log(expr,r.data.result.map(x=>x.metric.app+'='+x.value[1]))
  if(expr==='up')assert.ok(r.data.result.every(x=>x.value[1]==='1'))
}
```

### Executável `ops/observar`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
dc up -d jaeger prom grafana
alterar OTEL_EXPORTER_OTLP_ENDPOINT http://127.0.0.1:4317
dc up -d --no-deps api01 api02
sleep 4
esperar app01;esperar app02
resposta=$(http /api/espera -fi | tr -d '\r')
no=$(awk 'tolower($1)=="x-no:"{print $2}' <<< "$resposta")
[[ $no == app01 || $no == app02 ]]
test "$(awk 'tolower($1)=="x-replica:"{print $2}' <<< "$resposta")" = "$no"
id=$(awk 'tolower($1)=="x-pedido:"{print $2}' <<< "$resposta")
[[ $id =~ ^[0-9a-f]{32}$ ]]
sleep 4
executar controle node /ops/medir.mjs "$id"
docker logs "$p-lb01-1" 2>&1|grep -F "$id" |tail -1
docker logs "$p-api${no#app}-1" 2>&1 |grep -F "$id $no GET 200 " |tail -1
executar grafana sh -c 'curl -fsS --retry 6 --retry-delay 2 --retry-connrefused -u "admin:$(cat /run/grafana)" http://127.0.0.1:3300/api/dashboards/uid/travessa'|grep -o '"uid":"travessa"'
echo 'Painel encontrado'
```

### Executável `ops/roteiro`

```bash
#!/bin/bash
source "$(dirname "$0")/base"
fim=${1:-12}
[[ $fim =~ ^(0[1-9]|1[0-2])$ ]] || exit 2
etapa=$((10#$fim))
modo=${2:-planejada}
[[ $modo == planejada || $modo == surpresa ]] || exit 2
test ! -e "$D"
./m lab preparar
if ((etapa<3));then exit 0;fi
./m lab construir
./m lab iniciar
./m lab carga api
./m lab carga web
if ((etapa<4));then exit 0;fi
./m lab duplicar
./m caminhos
./m lab carga api
./m lab carga web
if ((etapa<5));then exit 0;fi
./m sessao
if ((etapa<6));then exit 0;fi
./m falha
if ((etapa<7));then exit 0;fi
./m rodada
if ((etapa<8));then exit 0;fi
./m replica
if ((etapa<9));then exit 0;fi
./m promover "$modo"
if ((etapa<10));then exit 0;fi
./m entrada
if ((etapa<11));then exit 0;fi
if [[ ${OBS:-1} == 1 ]];then
  ./m observar
  ./m lab carga api
  ./m lab carga web
fi
./m limite
if ((etapa<12));then exit 0;fi
./m configurar
./m incidente iniciar
./m incidente recuperar
```

### Executável `ops/sondar`

```bash
#!/bin/bash
set -u
for i in {1..42};do
  inicio=$(date -u +%s%3N)
  resultado=$(curl --noproxy '*' -s --max-time 1 --cacert /ca.crt --resolve travessa.test:8443:127.0.0.1 -o /dev/null -w '%{http_code} %{time_total}' https://travessa.test:8443/api/itens)
  codigo=$?
  printf '%s %s %s\n' "$inicio" "${resultado:-000 0}" "$codigo"
  sleep 0.19
done
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20Uma%20oficina%20que%20cabe%20no%20descarte.md) · [Continuar em E · A fronteira da máquina virtual](Montagem%20E%20-%20A%20fronteira%20da%20m%C3%A1quina%20virtual.md)
