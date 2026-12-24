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
