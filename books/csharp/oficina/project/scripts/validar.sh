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

counts=(0 4 11 16 22 29 34 40 44 52 57 60 63 65)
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
            sed -i 's/clienteAceitou && garantiaAutorizou/clienteAceitou || garantiaAutorizou/' src/Execucao/Politica.cs
            negative LinguagemTests.ExigeAsDuasDecisoes 'Expected: False' ;;
        02)
            cp src/Orcamentos/Escopo.cs "$work/escopo.cs"
            sed -i '/if (servico.Contains/,+1d' src/Orcamentos/Escopo.cs
            negative EscopoTests.ExigeDescricaoUtil 'Assert.Throws() Failure'
            cp "$work/escopo.cs" src/Orcamentos/Escopo.cs
            sed -i 's/Servico = servico.Trim();/Servico = servico;/' src/Orcamentos/Escopo.cs
            negative EscopoTests.ComparaConteudo 'Assert.Equal() Failure' ;;
        03)
            sed -i 's/Aceita = false;/Aceita = true;/' src/Orcamentos/Proposta.cs
            negative PropostaTests.AlteracaoRealInvalidaAceite 'Assert.False() Failure' ;;
        04)
            sed -i 's/!antes && Liberada/antes || Liberada/' src/Execucao/Ordem.cs
            negative OrdemTests.LiberaUmaVezEmQualquerOrdem 'Assert.Null() Failure' ;;
        05)
            sed -i 's/"PEN" or "NEG" => null/"PEN" or "NEG" => new Confirmacao(id, versao, Origem.Garantia)/' src/Aplicacao/Fronteira.cs
            negative TraducaoTests.SemAutorizacaoNaoHaFatoPositivo 'Assert.Null() Failure' ;;
        06)
            sed -i 's/TemCobertura = false/TemCobertura = true/' src/Execucao/Ordem.cs
            negative RevisaoTests.NaoMisturaVersoes 'Assert.False() Failure' ;;
        07)
            ordem=src/Execucao/Ordem.cs
            cp "$ordem" "$work/antes.cs"
            sed -i 's/TemAceite = aceite/TemAceite = false/' "$ordem"
            negative RetomadaTests.ReconstrucaoNaoRepeteLiberacao 'Assert.True() Failure'
            cp "$work/antes.cs" "$ordem"
            sed -i 's/Versao = versao, Aceita = aceita/Versao = versao, Aceita = false/' src/Orcamentos/Proposta.cs
            negative RetomadaTests.ReconstrucaoNaoRepeteLiberacao 'Assert.Equal() Failure' ;;
        08)
            sed -i 's/if (atual != leitura.Foto) //' src/Aplicacao/Recepcao.cs
            negative RecepcaoTests.PendenciaNaoConsomeGravacao 'Esperava uma confirmação da versão lida.' ;;
        09)
            cp src/Dados/Arquivo.cs "$work/arquivo.cs"
            sed -i 's/centavos=\$c, //' src/Dados/Arquivo.cs
            negative ArquivoTests.SoOPrecoMudou 'Expected: 18500'
            cp "$work/arquivo.cs" src/Dados/Arquivo.cs
            sed -i '/inserir.ExecuteNonQuery();/d' src/Dados/Arquivo.cs
            negative ArquivoTests.OutroBalcaoVeUmaLiberacao 'Assert.Single() Failure' ;;
        10)
            sed -i '/if (esperado != fato)/d' src/Aplicacao/Recepcao.cs
            negative ConcorrenciaTests.RecusaFatoAusenteOuTrocado 'Assert.Throws() Failure' ;;
        11)
            cp src/Dados/Painel.cs "$work/painel.cs"
            sed -i 's/FROM liberacoes WHERE true/FROM liberacoes WHERE true LIMIT 1/' src/Dados/Painel.cs
            negative PainelTests.DuasOrdensLiberadasEOutraAguardando 'Expected: 2'
            cp "$work/painel.cs" src/Dados/Painel.cs
            sed -i 's/DO NOTHING/DO UPDATE SET versao=excluded.versao/' src/Dados/Painel.cs
            negative PainelTests.PainelPodeAtrasarSemDesfazerDecisao 'Expected: 0' ;;
        12)
            sed -i 's/Results.Conflict()/Results.BadRequest()/' src/Api/Program.cs
            negative ApiTests.RevisaEConfirmaSemMisturar 'Expected: 409' ;;
        13)
            sed -i '/public bool Aceita {/a\    public bool Aprovado => Aceita;' src/Orcamentos/Proposta.cs
            negative MapaTests.DominioNaoImportaOutroContexto 'Assert.DoesNotContain() Failure' ;;
    esac
done
echo 'Treze capítulos reconstruídos, com um defeito detectado em cada etapa.'
