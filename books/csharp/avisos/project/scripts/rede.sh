#!/usr/bin/env bash
set -euo pipefail
base=http://provedor:8080
curl -fsS --retry 20 --retry-connrefused --retry-delay 1 --max-time 5 "$base/pronto" |
    jq -e '.=="avisos"'
central() { dotnet Central.dll "$@"; }
cortar() {
    local rc=0
    central "$@" || rc=$?
    test "$rc" = 92
}
reentrega() {
    local resultado
    for tentativa in {1..12}; do
        resultado=$(central consumir)
        if [[ $resultado != vazio ]]; then
            printf '%s\n' "$resultado"
            return 0
        fi
        sleep 1
    done
    echo "A mensagem não voltou em doze consultas." >&2
    return 1
}
conferir() {
    curl -fsS --max-time 5 "$base/historico/$1" |
        jq -er --arg id "$1" --argjson t "$2" --argjson e "$3" '
          "\($id) tentativas=\(.tentativas) efeitos=\(.efeitos)" as $visto |
          if .tentativas == $t and .efeitos == $e then $visto
          else error("\($visto) esperado tentativas=\($t) efeitos=\($e)") end'
}
novo() {
    id=$(cat /proc/sys/kernel/random/uuid)
    central novo "$id" "$1" "Exame pronto" | grep -Fx registrado
}

novo com
cortar publicar antes
central pendente | grep -Fx "$id"
cortar publicar depois
central pendente | grep -Fx "$id"
central publicar | grep -Fx publicado
central pendente | grep -Fx vazio
central consumir | grep -Fx enviado
central consumir | grep -Fx concluido
conferir "$id" 1 1

novo com
central publicar
cortar consumir aceito
reentrega | grep -Fx enviado
central estado "$id" | grep -Fx concluido
conferir "$id" 2 1

novo sem
central publicar
cortar consumir aceito
reentrega | grep -Fx incerto
central estado "$id" | grep -Fx incerto
central conciliar "$id" | grep -Fx concluido
central estado "$id" | grep -Fx concluido
conferir "$id" 1 1

novo com
central publicar
cortar consumir gravado
reentrega | grep -Fx concluido
central consumir | grep -Fx vazio
conferir "$id" 1 1

id=$(cat /proc/sys/kernel/random/uuid)
for vez in 1 2; do
    curl -fsS --max-time 5 -H 'Content-Type: application/json' -d '{"texto":"Oi"}' \
        "$base/envios/$id" >/dev/null
done
conferir "$id" 2 2

novo com
dotnet Central.dll turno >/tmp/turno.log 2>&1 &
pid=$!
for tentativa in {1..30}; do
    if curl -fs --max-time 2 "$base/historico/$id" >/dev/null &&
        central estado "$id" | grep -Fxq concluido; then break; fi
    sleep 1
done
central estado "$id" | grep -Fx concluido
kill -TERM "$pid"
wait "$pid"
conferir "$id" 1 1
echo "Cinco quedas, seis históricos conferidos."
