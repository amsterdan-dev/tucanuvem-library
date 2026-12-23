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

counts=(0 4 11 15 20 31 37 40 43 48 51 57 67 70)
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
    if [[ $key == 06 || $key == 13 ]]; then
        conferir_saida() {
            local esperado=$1 caminho=$2 rc=0
            dotnet run --no-build --project src/Lote -- lia "$caminho" >"$work/lote" || rc=$?
            test "$rc" = "$esperado"
        }
        conferir_saida 2 ""
        conferir_saida 4 "$work/ausente"
        touch "$work/vazio"
        ArquivoReembolsos="$work/teste.db" conferir_saida 0 "$work/vazio"
        if [[ $key == 06 ]]; then
            conferir_saida 3 "amostras/turno A.jsonl"
            grep -Fxq '5 43 Registrado' "$work/lote"
        fi
    fi
    case "$key" in
        01)
            sed -i 's/return Results.Conflict()/return Results.Ok()/' src/Api/Program.cs
            negative BalcaoTests.SegundoCliqueEncontraConflito 'Expected: Conflict' ;;
        02)
            sed -i 's/Reembolsada = true;/Reembolsada = false;/' src/Dominio/Despesa.cs
            negative DespesaTests.SoUmaVezPeloValorOriginal 'Assert.True() Failure' ;;
        03)
            sed -i 's/!registro.TentarGravar(item)/registro.TentarGravar(item)/' src/Aplicacao/Solicitacoes/Solicitar.cs
            negative SolicitarTests.PerdeuNaGravacao 'Expected: Repetido' ;;
        04)
            sed -i '/if (despesa.Titular != operador)/d' src/Aplicacao/Solicitacoes/Solicitar.cs
            negative AcessoTests.ProtegeMesmoSemHttp 'Expected: Proibido' ;;
        05)
            sed -i 's/AllowDuplicateProperties = false/AllowDuplicateProperties = true/' src/Importacao/Importar.cs
            negative ImportarTests.LinhaRuimNaoConsomeDespesa 'Assert.Equal() Failure' ;;
        06)
            sed -i 's/return falhou ? 3 : 0/return falhou ? 0 : 3/' src/Lote/Entrada.cs
            negative EntradaTests.InformaResultadoPorLinha 'Expected: 3' ;;
        07)
            sed -i 's/cmd.ExecuteNonQuery() == 1/cmd.ExecuteNonQuery() >= 0/' src/Infra/Registro.cs
            negative CanaisTests.LeituraAntigaNaoDuplica 'Assert.False() Failure' ;;
        08)
            cp src/Infra/Banco.cs "$work/banco.cs"
            sed -i "s/DEFAULT CURRENT_TIMESTAMP/DEFAULT '2000-01-01 00:00:00'/" src/Infra/Banco.cs
            negative AuditoriaTests.TitularDiferente 'Assert.InRange() Failure'
            cp "$work/banco.cs" src/Infra/Banco.cs
            sed -i 's/if (trilha.ExecuteNonQuery() != 1) throw new CarimboAusenteException();/trilha.ExecuteNonQuery();/' src/Infra/Registro.cs
            negative AuditoriaTests.FalhaNoCarimboDesfazPagamento 'Assert.Throws() Failure' ;;
        09)
            cp src/Infra/Registro.cs "$work/registro.cs"
            sed -i '/if (existente.ExecuteScalar() is null)/d' src/Infra/Registro.cs
            negative FalhaTests.SemPagamentoNaoHaRepeticao 'Actual:   Conflict'
            cp "$work/registro.cs" src/Infra/Registro.cs
            sed -i 's/return 5;/return 3;/' src/Lote/Entrada.cs
            negative FalhaTests.MantemLinhaConcluidaAntesDaFalha 'Expected: 5' ;;
        10)
            cp src/Infra/Extrato.cs "$work/extrato.cs"
            sed -i 's/p.centavos/d.centavos/' src/Infra/Extrato.cs
            negative ExtratoTests.PagamentoAnteriorAAuditoriaContinuaVisivel '4200'
            cp "$work/extrato.cs" src/Infra/Extrato.cs
            sed -i 's/LEFT JOIN auditoria/JOIN auditoria/' src/Infra/Extrato.cs
            negative ExtratoTests.PagamentoAnteriorAAuditoriaContinuaVisivel 'Assert.Single() Failure' ;;
        11)
            cp src/Infra/Pagamentos.cs "$work/pagamentos.cs"
            sed -i 's/p.centavos/d.centavos/' src/Infra/Pagamentos.cs
            negative EmitirTests.DoisValores '15000 centavos'
            cp "$work/pagamentos.cs" src/Infra/Pagamentos.cs
            sed -i 's/AND d.titular=\$pessoa/AND \$pessoa IS NOT NULL/' src/Infra/Pagamentos.cs
            negative EmitirTests.SemPagamentoProprioNaoEmite 'Assert.Null() Failure' ;;
        12)
            cp tests/Checks/EmitirTests.cs "$work/atual.cs"
            cp "$work/11/tests/Checks/EmitirTests.cs" tests/Checks/EmitirTests.cs
            negative EmitirTests.BaixaSemPagarDeNovo '15500 centavos'
            cp "$work/atual.cs" tests/Checks/EmitirTests.cs
            sed -i '/<ItemGroup>/a\    <ProjectReference Include="../Infra/Infra.csproj" />' src/Importacao/Importacao.csproj
            negative MapaTests.DeclaracoesDoProjeto 'Assert.Equal() Failure' ;;
        13)
            cp src/Api/Program.cs "$work/api.cs"
            sed -i 's/"no-store"/"private"/' src/Api/Program.cs
            negative ContratoTests.LeiturasPessoaisRecusamArmazenamento 'Assert.True() Failure'
            cp "$work/api.cs" src/Api/Program.cs
            sed -i 's/IEmissor, DecimalBrasileiro/IEmissor, Simples/' src/Api/Program.cs
            negative FormatoTests.HostEscolheuNovoFormato 'Assert.Equal() Failure' ;;
    esac
done
echo 'Treze etapas reconstruídas com defeitos detectados em todas elas.'
