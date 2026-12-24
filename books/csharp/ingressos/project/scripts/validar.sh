#!/usr/bin/env bash
set -euo pipefail
cd /work
work=$(mktemp -d)
trap 'rm -r -- "$work"' EXIT
python3 scripts/etapas.py "$work"
if (( $# )); then
    [[ $# == 1 && $1 =~ ^(0[1-9]|1[0-3])$ ]] || exit 2
    mkdir -p etapas
    mkdir "etapas/$1"
    cp -R "$work/$1/." "etapas/$1/"
    echo "Etapa $1 em etapas/$1"
    exit 0
fi

export DOTNET_CLI_UI_LANGUAGE=en
negative() {
    local name=$1 signal=$2 rc=0 trace="$work/negative"
    dotnet test --project tests/Checks --filter-class "${name%%.*}" > "$trace" 2>&1 || rc=$?
    if [[ $rc != 2 ]] || ! grep -Fq "failed $name" "$trace" || ! grep -Fq "$signal" "$trace"; then
        echo "A alteração deveria ser detectada por $name"
        grep -E '^failed |^  Assert\.|^  (Actual|Expected):|error [A-Z]+[0-9]+:' "$trace" || :
        exit 1
    fi
    echo "Defeito confirmado por $name"
}

counts=(0 4 7 12 18 22 26 30 32 35 38 42 47 52)
python3 - "${counts[@]:1}" <<'PYTHON'
from pathlib import Path
import re
import sys

texto = Path("/pt-br/Sumário.md").read_text(encoding="utf-8")
totais = re.findall(r"\*\*(\d+) testes\.\*\*", texto)
if totais != sys.argv[1:]:
    raise SystemExit(f"Confira os totais do sumário. Encontrados {totais}, esperados {sys.argv[1:]}")
PYTHON
for key in {01..13}; do
    cd "$work/$key"
    echo "Capítulo $key"
    sh -n m
    ./m help >/dev/null
    if [[ -f scripts/rede.sh ]]; then bash -n scripts/rede.sh; fi
    total=${counts[10#$key]}
    dotnet build tests/Checks -warnaserror -v:q
    dotnet test --project tests/Checks --no-build --minimum-expected-tests "$total" |
        tee "$work/result"
    grep -Fxq "  total: $total" "$work/result"
    grep -Fxq "  succeeded: $total" "$work/result"
    echo "OK $key com $total casos"
    case "$key" in
        01)
            sed -i 's/return Results.BadRequest()/return Results.Ok()/' src/Api/Program.cs
            negative BilheteriaTests.ForaDaSala 'Expected: BadRequest' ;;
        02)
            sed -i 's/p.Esperada != sala.Count/p.Esperada > sala.Count/' src/Api/Escrita.cs
            negative ModelosTests.OutraPoltrona 'Assert.Null() Failure' ;;
        03)
            sed -i 's/!ocupada || dona != alvo/!ocupada/' src/Api/Escrita.cs
            negative HistoriaTests.TrocaDeDona 'Assert.Null() Failure' ;;
        04)
            sed -i 's/RespectRequiredConstructorParameters = true/RespectRequiredConstructorParameters = false/' src/Api/Linha.cs
            negative FormatoTests.CampoFaltando 'Assert.Throws() Failure' ;;
        05)
            sed -i 's/ORDER BY versao/ORDER BY versao DESC/' src/Api/Banco.cs
            negative BancoTests.Reabrir 'Assert.Equal() Failure' ;;
        06)
            sed -i 's/ExecuteNonQueryAsync(ct) == 1/ExecuteNonQueryAsync(ct) >= 0/' src/Api/Banco.cs
            negative DisputaTests.OperacaoEmDuasPosicoes 'Assert.False() Failure' ;;
        07)
            cp src/Api/Bilheteria.cs "$work/confirmar.cs"
            sed -i 's/return original == p/return (original with { Cancelar = p.Cancelar }) == p/' src/Api/Bilheteria.cs
            negative RepeticaoTests.DepoisDeLiberar 'Assert.Null() Failure'
            cp "$work/confirmar.cs" src/Api/Bilheteria.cs
            sed -i 's/return original == p/return original.Operacao == p.Operacao/' src/Api/Bilheteria.cs
            negative RepeticaoTests.CorpoAlterado 'Assert.Null() Failure' ;;
        08)
            sed -i 's/if (!await r.ReadAsync(ct)) return Consulta.Montar(\[\]);/if (!await r.ReadAsync(ct)) return Consulta.Montar(await banco.Listar(id, ct));/' src/Api/Projetor.cs
            negative PainelTests.LeituraAtrasada 'Expected: 0' ;;
        09)
            cp src/Api/Projetor.cs "$work/projetor.cs"
            sed -i 's/ FOR UPDATE$//' src/Api/Projetor.cs
            negative MarcadorTests.Concorrentes 'Assert.Throws() Failure'
            cp "$work/projetor.cs" src/Api/Projetor.cs
            sed -i 's/versao > \$2/versao >= $2/' src/Api/Banco.cs
            negative MarcadorTests.SoDepois 'Assert.Single() Failure' ;;
        10)
            sed -i 's/mapa.Versao < v/mapa.Versao <= v/' src/Api/Program.cs
            negative ReciboTests.Aguarda 'Expected: OK' ;;
        11)
            cp src/Api/Balanco.cs "$work/balanco.cs"
            sed -i 's/Math.Max(pico, reservas - cancelamentos)/reservas - cancelamentos/' src/Api/Balanco.cs
            negative TempoTests.MesmoMapaOutraSessaoDeVendas 'Assert.Equal() Failure'
            cp "$work/balanco.cs" src/Api/Balanco.cs
            sed -i 's/Math.Max(pico, reservas - cancelamentos)/reservas/' src/Api/Balanco.cs
            negative TempoTests.MesmoMapaOutraSessaoDeVendas 'Assert.Equal() Failure' ;;
        12)
            cp src/Api/Bilheteria.cs "$work/direta.cs"
            sed -i '/^        Escrita.Repor(fatos);$/d' src/Api/Bilheteria.cs
            negative ReparoTests.DesfazPrimeiraLinha 'Assert.Throws() Failure'
            cp "$work/direta.cs" src/Api/Bilheteria.cs
            cp src/Api/Projetor.cs "$work/reparo.cs"
            sed -i 's/if (refazer) Escrita.Repor(fila);/if (refazer) { }/' src/Api/Projetor.cs
            negative ReparoTests.DesfazPrimeiraLinha 'Assert.Throws() Failure'
            cp "$work/reparo.cs" src/Api/Projetor.cs
            sed -i '/if (Operacao == Guid.Empty) throw/d' src/Api/Linha.cs
            negative ReparoTests.ReservaSemOperacao 'Assert.Throws() Failure' ;;
        13)
            cp src/Api/Program.cs "$work/api.cs"
            sed -i 's/AllowDuplicateProperties = false/AllowDuplicateProperties = true/' src/Api/Program.cs
            negative ContratoTests.LugarDuplicadoNaoReserva 'Expected: BadRequest'
            cp "$work/api.cs" src/Api/Program.cs
            sed -i 's/RespectRequiredConstructorParameters = true/RespectRequiredConstructorParameters = false/' src/Api/Program.cs
            negative ContratoTests.CamposObrigatorios 'Expected: BadRequest'
            cp "$work/api.cs" src/Api/Program.cs
            sed -i '/o.SerializerOptions.UnmappedMemberHandling =/d' src/Api/Program.cs
            negative ContratoTests.CancelamentoComCampoDoEvento 'Expected: BadRequest' ;;
    esac
done
echo 'Treze etapas reconstruídas com defeitos detectados em todas elas.'
