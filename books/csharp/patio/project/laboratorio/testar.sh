#!/usr/bin/env bash
# Cliente do espaço de rede isolado. Só usa endereços de loopback.
set -euo pipefail
a=http://127.0.0.1:18081
b=http://127.0.0.1:18082
http() { curl --max-time 10 --netrc-file /lab/login -fsS "$@"; }
gravar() {
  http -H 'Content-Type: application/json' -d "{\"nome\":\"$2\",\"categoria\":\"Barro\"}" "$1/api/itens"
}
case "$1" in
  inicio)
    test "$(curl -so /dev/null -w '%{http_code}' "$a/")" = 401
    test "$(curl -so /dev/null -w '%{http_code}' "$b/")" = 401
    test "$(curl -fsS "$a/api/pronta" | grep -c tarefas)" = 1
    test "$(http -o /dev/null -w '%{http_code}' "$a/api/inexistente" || true)" = 404
    gravar "$a" "Queimar lote" | grep -F '"id":1'
    gravar "$b" "Jarra azul" | grep -F '"id":1'
    printf 'foto-sintetica-17' | http -X PUT -H 'Content-Type: application/octet-stream' --data-binary @- "$b/api/itens/1/arquivo" ;;
  verificar)
    http "$a/api/itens" | grep -q 'Queimar lote'
    http "$b/api/itens" | grep -q 'Jarra azul'
    http "$a/" | grep -q 'Queimar lote'
    http "$b/" | grep -q 'Jarra azul'
    test "$(http "$b/api/itens/1/arquivo")" = foto-sintetica-17
    echo 'SSR, API e anexo conferidos' ;;
  avaria)
    test "$(curl --netrc-file /lab/login -so /dev/null -w '%{http_code}' "$a/api/pronta")" = 502
    http "$b/" | grep -q 'Jarra azul'
    gravar "$b" 'Vaso durante a falha'
    echo 'A 502, B leu e gravou' ;;
  amostra)
    for i in {1..20}; do http "$a/api/itens" >/dev/null;http "$b/" >/dev/null;done
    http http://127.0.0.1:8081/metricas | grep -E '^patio_(conexoes|http_seconds_count|erros_total)' ;;
  *) exit 2 ;;
esac
