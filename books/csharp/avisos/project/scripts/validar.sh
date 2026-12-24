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

counts=(0 5 8 16 20 22 28 31 34 40 51 61 65 67)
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
            sed -i 's/return Results.Conflict()/return Results.Ok()/' src/Provedor/Program.cs
            negative ProvedorTests.RecusaTrocaDeConteudo 'Expected: Conflict' ;;
        02)
            sed -i 's/if (aviso.ComChave)/if (!aviso.ComChave)/' src/Fluxo/Transporte.cs
            negative TransporteTests.PropagaIdentidade 'Assert.Equal() Failure' ;;
        03)
            sed -i 's/MinimumThroughput = 3/MinimumThroughput = 4/' src/Fluxo/Transporte.cs
            negative ResilienciaTests.AbreCircuitoAposTresFalhas 'Expected: 3' ;;
        04)
            sed -i 's/BoundedChannelFullMode.Wait/BoundedChannelFullMode.DropOldest/' src/Fluxo/Caixa.cs
            negative CaixaTests.RecusaExcessoSemDescartarPrimeiro 'Assert.False() Failure' ;;
        05)
            sed -i 's/Environment.Exit(91)/Environment.Exit(0)/' src/Central/Comandos.cs
            negative PerdaTests.AceiteNaoSobreviveAoProcesso 'Assert.Equal() Failure' ;;
        06)
            cp src/Fluxo/Banco.cs "$work/banco.cs"
            sed -i '/Saída ausente/c\        cmd.ExecuteNonQuery();' src/Fluxo/Banco.cs
            negative SaidaTests.SaidaIgnoradaPermiteRetomarOMesmoPedido 'Assert.Throws() Failure'
            cp "$work/banco.cs" src/Fluxo/Banco.cs
            sed -i '/tx.Commit();/d' src/Fluxo/Banco.cs
            negative SaidaTests.NaoReabrePublicado 'Pedido ausente.' ;;
        07)
            sed -i 's/item.Redelivered/false/' src/Fluxo/Fila.cs
            negative FilaTests.RetornaAoFecharSemAck 'Assert.True() Failure' ;;
        08)
            sed -i 's/if (proximo is null) return false/if (proximo is null) return true/' src/Fluxo/Publicador.cs
            negative PublicadorTests.VazioNaoPublica 'Assert.False() Failure' ;;
        09)
            cp src/Fluxo/Entrada.cs "$work/entrada.cs"
            sed -i 's/anterior.Aviso != aviso/anterior.Aviso.Texto != aviso.Texto/' src/Fluxo/Entrada.cs
            negative EntradaTests.MesmoIdComOutroTextoFalha 'Assert.Throws() Failure'
            cp "$work/entrada.cs" src/Fluxo/Entrada.cs
            sed -i 's/if (anterior.Aviso != aviso)/if (anterior.Aviso.Id != aviso.Id)/' src/Fluxo/Entrada.cs
            negative EntradaTests.MesmoIdComOutroTextoFalha 'Assert.Throws() Failure' ;;
        10)
            cp src/Fluxo/Transporte.cs "$work/transporte.cs"
            sed -i '/^public sealed record Prova/,$s/\[property: System.Text.Json.Serialization.JsonRequired\] bool ComChave/bool ComChave/' src/Fluxo/Transporte.cs
            negative ConciliacaoTests.LeituraExigeRespostaCompleta 'Assert.Equal() Failure'
            cp "$work/transporte.cs" src/Fluxo/Transporte.cs
            sed -i 's/if (prova is null) return "incerto"/if (prova is null) return "concluido"/' src/Fluxo/Conciliar.cs
            negative ConciliacaoTests.ConsultaSemReenviar 'Assert.Equal() Failure' ;;
        11)
            cp src/Fluxo/Contrato.cs "$work/contrato.cs"
            sed -i 's/AllowDuplicateProperties = false/AllowDuplicateProperties = true/' src/Fluxo/Contrato.cs
            negative TriagemTests.SeparaSemPerderCorpo 'Assert.Equal() Failure'
            cp "$work/contrato.cs" src/Fluxo/Contrato.cs
            sed -i 's/aviso.Id != esperado || !aviso.ComChave/aviso.Id != esperado/' src/Fluxo/Contrato.cs
            negative TriagemTests.RecusaMantemOCorpoNaFilaDeErros 'Assert.Throws() Failure'
            cp "$work/contrato.cs" src/Fluxo/Contrato.cs
            sed -i 's/Versao: 1/Versao: 2/' src/Fluxo/Contrato.cs
            negative TriagemTests.CampoNovoNaoMudaOContrato 'Evento incompatível.' ;;
        12)
            sed -i 's/entregas.Add(1,/entregas.Add(2,/' src/Fluxo/Turno.cs
            negative SinaisTests.MedePorResultado 'Assert.Equal() Failure' ;;
        13)
            sed -i 's/return anterior.Estado == "enviando" ? "enviar" : anterior.Estado;/return "enviar";/' src/Fluxo/Entrada.cs
            negative RoteiroTests.DuasPublicacoesUmEnvio 'Assert.Equal() Failure' ;;
    esac
done
echo 'Treze etapas reconstruídas com defeitos detectados em todas elas.'
