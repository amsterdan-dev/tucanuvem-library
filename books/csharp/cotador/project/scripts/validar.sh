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

counts=(0 7 10 21 27 30 36 38 40 45 52 63 72 72)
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
            sed -i 's/(grams - 1) \/ 1000/grams \/ 1000/' src/Freight/Tariff.cs
            negative TariffTests.CobraQuiloIniciado 'Expected: 1150' ;;
        02)
            sed -i 's/Zone.Hills => 400/Zone.Hills => 0/' src/Freight/Parcel.cs
            negative RuleTests.CobraPorRegiao 'Expected: 1800' ;;
        03)
            cp src/Freight/Rates.cs "$work/contract.cs"
            sed -i '/ThrowIfGreaterThan(hillsFee,/d' src/Freight/Rates.cs
            negative StrategyTests.RecusaCadastroAntesDaPesagem 'Assert.Throws() Failure'
            cp "$work/contract.cs" src/Freight/Rates.cs
            sed -i 's/Grams > limit/Grams >= limit/' src/Freight/Rates.cs
            negative StrategyTests.UsaContratoSelecionado 'Expected: 2250' ;;
        04)
            sed -i 's/1000m/1000/' src/Freight/Adapters.cs
            negative AdapterTests.ComparaNaMesmaUnidade 'Actual:   1300' ;;
        05)
            sed -i 's/AwayFromZero/ToEven/' src/Freight/Extras.cs
            negative DecoratorTests.MeioCentavoSobeSemConsultarDuasVezes 'Actual:   94' ;;
        06)
            sed -i 's/new Wrapped(new Promotion(Rates.For("norte")))/new Promotion(new Wrapped(Rates.For("norte")))/' src/Freight/Route.cs
            negative RouteTests.PriorizaPrimeiraAceitacao '1306' ;;
        07)
            sed -i 's/target) return false/target) return true/' src/Freight/Quote.cs
            negative StateTests.MantemPrimeiraDecisao 'Assert.False() Failure' ;;
        08)
            sed -i '/Assert.Equal(1, write.SaveChanges());/d' tests/Checks/StorageTests.cs
            negative StorageTests.OutraSessaoEncontraOMesmoPreco 'Sequence contains no elements' ;;
        09)
            cp src/Freight/Queries.cs "$work/queries.cs"
            sed -i 's/q.Status == Status.Pending/q.Status != Status.Declined/' src/Freight/Queries.cs
            negative QueryTests.MesmoPedidoTresImplementacoes 'Assert.Equal() Failure'
            cp "$work/queries.cs" src/Freight/Queries.cs
            sed -i 's/ThenBy(q => q.Id)/ThenByDescending(q => q.Id)/' src/Freight/Queries.cs
            negative QueryTests.MesmoPrecoSegueAChave 'Assert.Equal() Failure'
            cp "$work/queries.cs" src/Freight/Queries.cs
            sed -i 's/q.Cents <= MaxCents/q.Cents < MaxCents/' src/Freight/Queries.cs
            negative QueryTests.IncluiALinhaDoLimite 'Assert.Single() Failure' ;;
        10)
            cp src/Freight/Booking.cs "$work/booking.cs"
            sed -i '/using var transaction = db.Database.BeginTransaction();/d; /transaction.Commit();/d' src/Freight/Booking.cs
            negative TransactionTests.FalhaNoEnvioMantemCotacaoPendente 'Expected: Pending'
            cp "$work/booking.cs" src/Freight/Booking.cs

            sed -i '/IsConcurrencyToken/d' src/Freight/Ledger.cs
            negative TransactionTests.DuasLeiturasNaoPermitemSobrescreverADecisao 'Assert.Throws() Failure' ;;
        11)
            cp src/Freight/Rates.cs "$work/north.cs"
            sed -i 's/area == "S" ? 4m/area == "S" ? 0m/' src/Freight/Rates.cs
            negative ExtensionTests.PreservaRotasExistentes '1681'
            cp "$work/north.cs" src/Freight/Rates.cs
            sed -i 's/28.349523125m/28.35m/' src/Freight/Ridge.cs
            dotnet test --project tests/Checks --filter-class ExtensionTests --minimum-expected-tests 11 ;;
        12)
            cp src/Desk/Program.cs "$work/program.cs"
            sed -i '/if (action is not/d' src/Desk/Program.cs
            negative ApiTests.DoPrecoAEntrega 'Expected: NotFound'
            cp "$work/program.cs" src/Desk/Program.cs
            cp src/Freight/Booking.cs "$work/dispatch.cs"
            sed -i '/db.Dispatches.Add(new Dispatch/d' src/Freight/Booking.cs
            negative ApiTests.DoPrecoAEntrega 'Assert.Single() Failure'
            cp "$work/dispatch.cs" src/Freight/Booking.cs
            sed -i 's/28.349523125m/28.35m/' src/Freight/Ridge.cs
            negative ExtensionTests.EnviaOncasIniciadas 'Expected: 21' ;;
        13)
            cp src/Freight/Rates.cs "$work/rates.cs"
            sed -i 's/oz > 700/oz >= 700/' src/Freight/Rates.cs
            negative ApiTests.CaminhoDoPacote 'UnprocessableEntity'
            cp "$work/rates.cs" src/Freight/Rates.cs
            sed -i 's/Route.Extended()/Route.Standard()/' src/Desk/Program.cs
            negative ApiTests.DoPrecoAEntrega 'UnprocessableEntity' ;;
    esac
done
echo "Todos os capítulos e exercícios conferidos."
