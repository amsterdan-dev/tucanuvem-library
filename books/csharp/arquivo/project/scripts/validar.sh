#!/usr/bin/env bash
set -euo pipefail
cd /work
if (( $# )); then
    [[ $# == 1 && $1 =~ ^(0[1-9]|1[0-2])$ ]] || exit 2
    exec python3 scripts/etapas.py etapas --etapa "$1"
fi
work=$(mktemp -d)
trap 'rm -r -- "$work"' EXIT
python3 scripts/etapas.py "$work"

export DOTNET_CLI_UI_LANGUAGE=en
negative() {
    local name=$1 signal=$2 trace="$work/failure"
    if dotnet test --project tests/Checks --filter-class "$name" > "$trace" 2>&1; then
        echo "O teste deixou o defeito passar em $name" >&2
        exit 1
    fi
    if ! grep -Fq "failed $name." "$trace" || ! grep -Fq "$signal" "$trace"; then
        echo "Confira a falha de $name. Sinal ausente: $signal" >&2
        grep -E 'failed [A-Za-z]+Tests\.|^  Assert\.|^  (Actual|Expected):|error [A-Z]+[0-9]+:' "$trace" | cut -c1-120 || :
        exit 1
    fi
    echo "Defeito confirmado por $name e $signal"
}

minimum=(0 2 4 8 11 12 13 17 17 18 18 18 19)
for n in {01..12}; do
    cd "$work/$n"
    echo "Etapa $n"
    sh -n m
    ./m help >/dev/null
    for file in scripts/*.sh; do
        if [[ -f $file ]]; then bash -n "$file"; fi
    done
    dotnet build tests/Checks -warnaserror
    dotnet test --project tests/Checks --no-build --minimum-expected-tests "${minimum[10#$n]}"
    case "$n" in
        01)
            sed -i 's/\.AllowAnonymous();/;/' src/Arquivo/Program.cs
            negative BoundaryTests 'Actual:   401' ;;
        02)
            sed -i 's/lab.Invite("ana", false)/lab.Invite("ana", true)/' tests/Checks/SessionTests.cs
            negative SessionTests 'Actual:   NoContent' ;;
        03)
            sed -i 's/ || who.Org != paper.Org//' src/Arquivo/Permissions.cs
            negative ReadingTests 'Expected: NotFound' ;;
        04)
            cp src/Arquivo/Cabinet.cs "$work/leitura"
            sed -i '/return Results.Ok(new { paper.Id, paper.Title });/i\            if (paper.Guest == Actor.From(user)?.Id) return Results.NotFound();' src/Arquivo/Cabinet.cs
            negative SharingTests 'Expected: OK'
            cp "$work/leitura" src/Arquivo/Cabinet.cs
            dotnet test --project tests/Checks --filter-class SharingTests --minimum-expected-tests 3
            cp src/Arquivo/Changes.cs "$work/edicao"
            sed -i 's/return Results.Conflict();/return Results.NotFound();/' src/Arquivo/Changes.cs
            negative SharingTests 'Expected: Conflict'
            cp "$work/edicao" src/Arquivo/Changes.cs
            sed -i 's/"export" or "share" => controls,/"export" => controls || who.Id == paper.Guest,\n            "share" => controls,/' src/Arquivo/Permissions.cs
            dotnet test --project tests/Checks --filter-class ReadingTests --minimum-expected-tests 4
            negative SharingTests 'Assert.Equal() Failure' ;;
        05)
            sed -i 's/ValidationInterval = TimeSpan.Zero/ValidationInterval = TimeSpan.FromMinutes(30)/' src/Arquivo/Accounts.cs
            negative RecoveryTests 'Actual:   OK' ;;
        06)
            sed -i '/using var second =/i\        using var other = lab.Browser();\n        using var orphan = await other.Post("/conta/fator", new Factor(app.ComputeTotp()));\n        Assert.Equal(HttpStatusCode.Unauthorized, orphan.StatusCode);' tests/Checks/FactorTests.cs
            dotnet test --project tests/Checks --filter-class FactorTests --minimum-expected-tests 1 ;;
        07)
            sed -i 's|WithOrigins("https://painel.arquivo.test")|WithOrigins("https://painel.arquivo.test", "https://painel.arquivo.test:9443")|' src/Arquivo/Program.cs
            negative OriginTests 'Actual:   True' ;;
        09)
            sed -i 's/\.RequireAuthorization("reader")//' src/Arquivo/Program.cs
            negative SchemeTests 'Expected: Unauthorized' ;;
        12)
            cp src/Arquivo/Trail.cs "$work/rastro"
            sed -i 's/context.TraceIdentifier, route,/"fixo", route,/' src/Arquivo/Trail.cs
            negative TrailTests 'Assert.True() Failure'
            cp "$work/rastro" src/Arquivo/Trail.cs
            sed -i 's/context.TraceIdentifier, route,/context.Request.QueryString.ToString(), route,/' src/Arquivo/Trail.cs
            negative TrailTests 'Marcador no registro (consulta)'
            cp "$work/rastro" src/Arquivo/Trail.cs
            sed -i 's/context.TraceIdentifier, route,/context.Request.Headers.Authorization.ToString(), route,/' src/Arquivo/Trail.cs
            negative TrailTests 'Marcador no registro (cabeçalho)'
            cp "$work/rastro" src/Arquivo/Trail.cs
            dotnet test --project tests/Checks --filter-class TrailTests --minimum-expected-tests 1 ;;
    esac
    echo "Etapa $n OK"
done
