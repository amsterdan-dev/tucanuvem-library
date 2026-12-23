#!/usr/bin/env bash
# Verifica o script de referência com um substituto do Docker. Sem socket.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -r -- "$work"' EXIT
export PATH="$work:$PATH" TRACE="$work/chamadas"
cat > "$work/docker" <<'DOCKER'
#!/bin/sh
printf '%s\0' "$PWD" "$@" >> "$TRACE"
case " $* " in
    *' up --build '*) exit "${UP_STATUS:-0}" ;;
    *' down --rmi local '*) exit "${DOWN_STATUS:-0}" ;;
esac
DOCKER
chmod +x "$work/docker"

check() {
    local expected="$1" rc=0
    shift
    : > "$TRACE"
    ./m "$@" < /dev/null > "$work/saida" 2> "$work/erro" || rc=$?
    if [[ "$rc" != "$expected" ]]; then
        echo "Resultado inesperado de ./m $* — $rc" >&2
        exit 1
    fi
}
called() {
    printf '%s\0' "$PWD" "$@" | cmp - "$TRACE"
}

check 0
grep -q 'test integration' "$work/saida"
test ! -s "$TRACE"
for action in up down shell run watch; do
    check 2 "$action" --volumes
    test ! -s "$TRACE"
done
check 2 desconhecido
test -s "$work/erro" && test ! -s "$TRACE" || exit 1
check 0 dotnet run --file "um arquivo.cs" -- '' '*' '$HOME'
called compose exec -T dev dotnet run --file "um arquivo.cs" -- '' '*' '$HOME'
check 0 cli "um arquivo.txt"
called compose exec -T dev dotnet run --project src/Circula.Cli -- "um arquivo.txt"
check 0 test --filter 'Nome=A|Nome=B'
called compose exec -T dev dotnet test Circula.slnx --filter 'Nome=A|Nome=B'
check 0 ef migrations list
called compose exec -T dev dotnet ef migrations list --project src/Circula.Infrastructure --startup-project src/Circula.Api
check 2 test integration --volumes
test ! -s "$TRACE"

DOWN_STATUS=11 check 11 test integration
UP_STATUS=37 DOWN_STATUS=11 check 37 test integration
UP_STATUS=37 check 37 test integration
mapfile -d '' -t args < "$TRACE"
name=${args[3]}
[[ "$name" =~ ^circula-ensaio-[0-9]+$ ]]
called compose -p "$name" -f compose.test.yaml up --build --abort-on-container-exit --exit-code-from testes \
    "$PWD" compose -p "$name" -f compose.test.yaml down --rmi local
echo "Atalhos OK — argumentos, filtros, recusa de opções e limpeza em caso de falha."
