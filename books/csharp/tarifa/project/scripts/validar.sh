#!/usr/bin/env bash
set -euo pipefail
cd /work
work=$(mktemp -d)
trap 'rm -r -- "$work"' EXIT
python3 scripts/etapas.py "$work"
if (( $# )); then
    [[ $# == 1 && $1 =~ ^[01][0-9][a-z]$ && -d "$work/$1" ]] || exit 2
    mkdir -p etapas
    mkdir "etapas/$1"
    cp -R "$work/$1/." "etapas/$1/"
    echo "Etapa $1 em etapas/$1"
    exit 0
fi

export DOTNET_CLI_UI_LANGUAGE=en
verify() {
    local key=$1 total=$2 failures=$3 name=${4:-} signal=${5:-}
    local trace="$work/$1.log" rc=0 expected=0
    cd "$work/$key"
    sh -n m
    ./m help >/dev/null
    if [[ -f scripts/rede.sh ]]; then bash -n scripts/rede.sh; fi
    echo "Compilando $key"
    dotnet build tests/Checks -warnaserror -v:q
    dotnet test --project tests/Checks --no-build --minimum-expected-tests "$total" > "$trace" 2>&1 || rc=$?
    if (( failures )); then
        expected=2
        if [[ $(grep -Fc "failed $name" "$trace") != "$failures" ]] || ! grep -Fq "$signal" "$trace"; then
            echo "Vermelho inesperado em $key"
            grep -E '^failed |^  (Actual|Expected):|^  Assert\.' "$trace" || :
            exit 1
        fi
    fi
    if (( rc != expected )) || ! grep -Fxq "  total: $total" "$trace" ||
        ! grep -Fxq "  failed: $failures" "$trace" || ! grep -Fxq '  skipped: 0' "$trace" ||
        ! grep -Fxq "  succeeded: $((total-failures))" "$trace"; then
        tail -20 "$trace"
        exit 1
    fi
    echo "OK $key com $total casos e $failures falhas previstas"
}

verify 01r 1 1 'MeterTests.DezMinutosAindaSaoGratis' 'Actual:   600'
verify 01g 1 0
verify 02r 2 1 'MeterTests.PrimeiroInstantePago' 'Expected: 600'
verify 02g 2 0
verify 02f 2 0
verify 03r 7 1 'MeterTests.CobraAFaixaIniciada' 'Expected: 850'
verify 03g 7 0
verify 03f 7 0
verify 04r 8 1 'MeterTests.SegundaFracaoExtra' 'Expected: 1100'
verify 04g 8 0
verify 04b 11 2 'MeterTests.MaisDeUmaFracao' 'Expected: 1350'
verify 04h 11 0
verify 04f 11 0
verify 05r 12 1 'MeterTests.RecusaDuracaoNegativa' 'Assert.Throws() Failure'
verify 05g 12 0
verify 05b 14 1 'MeterTests.RepresentaCentavosSemArredondar' 'Actual:   8'
verify 05f 14 0
verify 06r 18 2 'MeterTests.LimitaValorDoDia' 'Actual:   1850'
verify 06g 18 0
verify 06f 18 0
verify 07r 24 3 'CalendarTests.CortaNoHorarioDoPatio' 'Expected: 1200'
verify 07g 24 0
verify 07b 27 1 'WindowTests.RecusaJanelaForaDoContrato' 'Assert.Throws() Failure'
verify 07h 27 0
verify 07e 27 0
verify 07f 27 0
verify 08r 28 1 'DeskTests.ReciboMudaDepoisDaVirada' 'Expected: 1200'
verify 08g 28 0
verify 09r 29 1 'ApiTests.SaidaDepoisDeQuarentaEUmMinutos' 'NotFound'
verify 09g 29 0
verify 09b 32 3 'ApiTests.RecusaEntradaInvalida' 'BadRequest'
verify 09h 32 0
verify 09f 32 0
verify 10x 33 1 'ApiTests.AceitaCortesia' 'Expected: 650'
verify 10r 36 3 'VoucherTests.AplicaUmaCortesia' 'Expected: 650'
verify 10g 36 0
verify 10b 37 1 'ApiTests.AceitaCortesia' 'Expected: 650'
verify 10h 37 0
verify 10f 39 0
verify 11c 44 0
verify 11r 44 3 'ApiTests.AceitaCortesia' 'Falta a linha do recibo'
verify 11g 44 0
verify 11f 44 0
verify 12r 45 1 'VoucherTests.AplicaUmaCortesia' 'Expected: 1200'
verify 12g 45 0
verify 12b 47 1 'VoucherTests.AplicaUmaCortesia' 'Expected: 2800'
verify 12h 47 0
verify 12n 47 0
verify 12f 52 0
verify 12t 53 1 'EdgeTests.DuracaoSemDataCabeEmUmDia' 'Assert.Throws() Failure'
verify 12u 53 0
verify 12i 63 1 'EdgeTests.ExigeDeslocamento' 'BadRequest'
verify 12j 63 0
verify 12k 69 3 'EdgeTests.FormatoDoBilhete' 'Actual:   OK'
verify 12l 69 0
verify 12p 69 0
echo "Todas as etapas conferidas."
