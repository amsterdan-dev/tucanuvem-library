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

counts=(0 4 11 14 18 21 25 28 32 34 37 41 43 46)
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
            negative BuscaTests.RecusaLoja 'Expected: BadRequest' ;;
        02)
            cp src/Api/Janela.cs "$work/janela.cs"
            sed -i 's/alvo\[posicao - 1\]/alvo[Math.Max(posicao, n) - 1]/' src/Api/Janela.cs
            negative JanelaTests.MediaEscondeUmaLoja 'Expected: 20'
            cp "$work/janela.cs" src/Api/Janela.cs
            sed -i 's/Ms < 250/Ms <= 250/' src/Api/Janela.cs
            negative JanelaTests.JulgaResposta 'Assert.Equal() Failure' ;;
        03)
            cp src/Api/Sinais.cs "$work/sinais.cs"
            sed -i 's/ when (ct.IsCancellationRequested)//' src/Api/Sinais.cs
            negative SinaisTests.MedeMesmoNaFalha 'Assert.Equal() Failure'
            cp "$work/sinais.cs" src/Api/Sinais.cs
            sed -i '/SetStatus(ActivityStatusCode.Error)/d' src/Api/Sinais.cs
            negative SinaisTests.MedeMesmoNaFalha 'Expected: Error'
            cp "$work/sinais.cs" src/Api/Sinais.cs
            sed -i 's/var resultado = "erro"/var resultado = "ok"/' src/Api/Sinais.cs
            negative SinaisTests.MedeMesmoNaFalha 'Assert.Equal() Failure' ;;
        04)
            sed -i 's/LIMIT 5/LIMIT 4/' src/Api/Catalogo.cs
            negative BancoTests.Recorte 'Assert.Equal() Failure' ;;
        05)
            sed -i 's/if (loja == 1)/if (loja == 2)/' src/Api/Estoque.cs
            negative OfertaTests.ContaViagens 'Assert.Equal() Failure' ;;
        06)
            cp src/Api/Sinais.cs "$work/etapa.cs"
            sed -i '/etapa?.SetStatus/d' src/Api/Sinais.cs
            negative LoteTests.LocalizaFalha 'Expected: Error'
            cp "$work/etapa.cs" src/Api/Sinais.cs
            cp src/Api/Estoque.cs "$work/estoque.cs"
            sed -i 's/Contains(new(i.Codigo, 1))/Contains(new(i.Codigo, 2))/' src/Api/Estoque.cs
            negative LoteTests.MesmosItens 'Assert.Equal() Failure'
            cp "$work/estoque.cs" src/Api/Estoque.cs
            sed -i 's/if (lote)/if (!lote)/' src/Api/Estoque.cs
            negative LoteTests.MesmosItens 'Assert.Equal() Failure' ;;
        07)
            sed -i 's/await fonte.OpenConnectionAsync(ct)/await fonte.OpenConnectionAsync(CancellationToken.None)/' src/Api/Catalogo.cs
            negative RecursosTests.DesisteNaFila 'Assert.ThrowsAny() Failure' ;;
        08)
            cp src/Api/Guardada.cs "$work/chave.cs"
            sed -i 's/{prefixo}:busca/{prefixo.Length}:busca/' src/Api/Guardada.cs
            negative CacheTests.LojasSeparadas 'Expected: 4002'
            cp "$work/chave.cs" src/Api/Guardada.cs
            sed -i 's/:busca:v1:{loja}/:busca:v1/' src/Api/Guardada.cs
            negative CacheTests.LojasSeparadas 'Expected: 1002' ;;
        09)
            sed -i 's/o.InstanceName = "vitrine:";/o.InstanceName = Guid.NewGuid().ToString();/' src/Api/Compartilhar.cs
            negative RedisTests.DuasMemorias 'Assert.Equal() Failure' ;;
        10)
            sed -i 's/RejectionStatusCode = 429/RejectionStatusCode = 503/' src/Api/Program.cs
            negative OperacaoTests.RecusaExcesso 'Expected: TooManyRequests' ;;
        11)
            cp src/Api/Program.cs "$work/perfil.cs"
            sed -i '/if (modo == "redis") builder.Services.UsarRedis();/d' src/Api/Program.cs
            negative PerfilTests.Configuracao 'Expected: True'
            cp "$work/perfil.cs" src/Api/Program.cs
            sed -i 's/("local" or "redis" or "off")/("local" or "redis" or "off" or "redsi")/' src/Api/Program.cs
            negative PerfilTests.FalhaAoIniciar 'Assert.Throws() Failure' ;;
        12)
            sed -i 's/edicao.Colunas/new Edicao(false).Colunas/' src/Api/Prontidao.cs
            negative EdicaoTests.SemMigracao 'Expected: ServiceUnavailable' ;;
        13)
            cp src/Api/Conferencia.cs "$work/conferencia.cs"
            sed -i 's/itens.SequenceEqual/itens.Select((p, i) => p with { Codigo = i + 1 }).SequenceEqual/' src/Api/Conferencia.cs
            negative ConferenciaTests.DetectaDano 'Assert.False() Failure'
            cp "$work/conferencia.cs" src/Api/Conferencia.cs
            sed -i 's/itens.SequenceEqual/itens.OrderBy(p => p.Codigo).SequenceEqual/' src/Api/Conferencia.cs
            negative ConferenciaTests.DetectaDano 'Assert.False() Failure' ;;
    esac
done
echo 'Treze etapas reconstruídas com defeitos detectados em todas elas.'
