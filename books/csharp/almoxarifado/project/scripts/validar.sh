#!/usr/bin/env bash
set -euo pipefail
cd /work
tmp=$(mktemp -d)
pid=
stop() {
    if [[ -n $pid ]]; then
        kill "$pid" 2>/dev/null || :
        wait "$pid" 2>/dev/null || :
        pid=
    fi
}
trap 'stop; rm -r -- "$tmp"' EXIT
if [[ $# != 0 && ( $# != 1 || ! ${1:-} =~ ^(0[1-9]|1[0-6])$ ) ]]; then exit 2; fi
python3 scripts/etapas.py "$tmp"
previous=
for stage in 01 02 03 04 05 06 07 08 09 10 11 12 13 14 15 16; do
    cd "$tmp/$stage"
    sh -n m
    ./m help >/dev/null
    if [[ -n $previous ]]; then cp -R "$previous" src/Estoque/; fi
    if [[ $stage != 01 ]]; then
        dotnet tool restore
        dotnet restore src/Estoque
        migration=
        case "$stage" in
            02) migration=Inicial ;;
            03) migration=Historico ;;
            04) migration=Versao ;;
            09) migration=PorPeca ;;
            13) migration=Prateleira ;;
            15) migration=LocalObrigatorio ;;
        esac
        if [[ -n $migration ]]; then
            dotnet ef migrations add "$migration" --project src/Estoque
            previous="$PWD/src/Estoque/Migrations"
        fi
    fi
    if [[ $# == 1 ]]; then
        if [[ $stage == 12 ]] && (( 10#$1 >= 13 )); then
            dotnet publish src/Estoque -c Release -o "$tmp/anterior"
        fi
        if [[ $1 == "$stage" ]]; then
            out=/work/etapas/$stage
            mkdir -p /work/etapas
            mkdir "$out"
            tar --exclude=bin --exclude=obj -cf - . | tar -C "$out" -xf -
            if [[ -d $tmp/anterior ]]; then cp -R "$tmp/anterior" "$out/.anterior"; fi
            echo "Recuperada a etapa $stage"
            exit 0
        fi
        continue
    fi
    dotnet build src/Estoque -warnaserror
    if [[ $stage != 01 ]]; then
        dotnet ef migrations has-pending-model-changes --project src/Estoque --no-build
        dotnet ef database update --project src/Estoque --no-build
        if [[ $stage == 15 ]]; then dotnet run --file "$prova" -- depois; fi
    fi
    dll=src/Estoque/bin/Debug/net10.0/Estoque.dll
    touch server.log
    if [[ $stage == 12 ]]; then
        cp /work/scripts/Bancada.cs scripts/
        export ConnectionStrings__Estoque="${ConnectionStrings__Estoque};Application Name=prova12"
    fi
    dotnet "$dll" --urls http://127.0.0.1:0 >server.log 2>&1 &
    pid=$!
    base=
    for i in {1..250}; do
        base=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' server.log)
        if [[ -n $base ]]; then break; fi
        sleep 0.1
    done
    test -n "$base"
    curl -fsS "$base/pronto" | jq -e '.banco=="estoque"'
    post() { curl -sS -w '%{http_code}' -o response "$base/pecas" --json "$1"; }
    if [[ $stage == 02 ]]; then
        input='{"code":"ANEL-42","balance":1}'
        test "$(post "$input")" = 201
        id=$(jq -er .id response)
        test "$(post "$input")" = 409
        test "$(post '{"code":"Z","balance":-1}')" = 400
    fi
    if [[ $stage != 01 ]]; then
        curl -fsS "$base/pecas/$id" | jq -e '.balance==1 and .code=="ANEL-42"'
    fi
    if [[ $stage == 06 ]]; then
        bash "$tmp/07/scripts/http.sh" "$base"
    elif (( 10#$stage >= 7 )); then
        bash scripts/http.sh "$base"
    fi
    if (( 10#$stage >= 13 )); then
        curl -fsS "$base/pecas/$id/local" | jq -e '.label=="PENDENTE"'
    fi
    if [[ $stage == 12 ]]; then
        prova=$PWD/scripts/Bancada.cs
        dotnet run --file "$prova" -- "$base"
    fi
    stop
    if (( 10#$stage >= 3 )); then
        dotnet "$dll" --Experimento=disputa >race.log
        grep -E 'Sessões|Aceitas=' race.log
    fi
    if (( 10#$stage >= 6 )); then
        dotnet "$dll" --Experimento=consultas >count.log
        grep 'Linhas=' count.log
    fi
    if (( 10#$stage >= 10 )); then dotnet "$dll" --Experimento=relacoes; fi
    if (( 10#$stage >= 11 )); then dotnet "$dll" --Experimento=isolamento; fi
    if [[ $stage == 12 ]]; then
        dotnet publish src/Estoque -c Release -o "$tmp/anterior"
    fi
    if (( 10#$stage >= 14 )); then
        if [[ $stage == 14 ]]; then
            dotnet run --file "$prova" -- antes
            dotnet "$dll" --Experimento=preencher | tee conversao.log
            grep -Ex 'Preenchidas=[1-9][0-9]* pendentes de conversão=0' conversao.log
            dotnet run --file "$prova" -- depois
        else
            dotnet "$dll" --Experimento=preencher
        fi
        dotnet "$dll" --Experimento=preencher | grep -x 'Preenchidas=0 pendentes de conversão=0'
        bash scripts/convivencia.sh "$tmp/anterior/Estoque.dll"
    fi
    if [[ $stage == 05 ]]; then
        # A cópia da etapa não alimenta a seguinte. Só as migrations são herdadas.
        sed -i 's/? lia : mauro;/? mauro : lia;/' src/Estoque/Race.cs
        dotnet build src/Estoque --no-restore -warnaserror -v:q
        if (ulimit -c 0; dotnet "$dll" --Experimento=disputa) >inversao.log 2>&1; then
            echo 'O teste aceitou a operação perdedora.' >&2
            exit 1
        fi
        grep -Fq 'O comprovante não pertence à operação aceita.' inversao.log
        echo 'Inversão do vencedor detectada.'
    fi
    echo "Capítulo $stage OK"
done

python3 - <<'PY'
from pathlib import Path
import re
def read(folder):
    def normalize(text):
        return re.sub(r'\d{14}_(Inicial|Historico|Versao|PorPeca|Prateleira|LocalObrigatorio)', r'ID_\1', text)
    return {normalize(p.name): normalize(p.read_text(encoding='utf-8-sig'))
            for p in Path(folder).glob('*.cs')}
ref = read('/work/src/Estoque/Migrations')
if len(ref) != 13 or ref != read('src/Estoque/Migrations'):
    raise SystemExit('As migrations ou o snapshot divergiram da referência.')
print('Seis migrations e o snapshot conferidos sem os horários de geração.')
PY
