#!/usr/bin/env bash
set -euo pipefail
# Capture apenas o que o aluno consegue produzir até esta aula.
vitrine() {
    local pasta="/provas/$n"
    mkdir -p "$pasta/contracts"
    ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://127.0.0.1:5214 \
        ConnectionStrings__Shop="Host=db;Database=provas;Username=lab;Password=$LAB_DB_KEY" \
        dotnet src/Shop.Api/bin/Release/net10.0/Shop.Api.dll > /tmp/api.log 2>&1 &
    local pid=$!
    if ! curl -fsS --retry 15 --retry-all-errors --retry-delay 1 \
        http://127.0.0.1:5214/openapi/v1.json -o "$pasta/contracts/openapi.json" 2>/dev/null; then
        echo "A API do capítulo $n não entregou o contrato" >&2
        exit 1
    fi
    kill "$pid"
    wait "$pid" || true
    tar --exclude=bin --exclude=obj -cf - . | tar -xf - -C "$pasta"
}
mkdir -p "$HOME"
cd "$(mktemp -d)"
for chapter in /etapas/[0-9][0-9]; do
    n=$(basename "$chapter")
    echo "$1 capítulo $n"
    if [[ $1 == eshop-on-web ]]; then
        if [[ $n == 07 ]]; then rm .prova/catalog-probe.ts; fi
        if [[ $n == 18 ]]; then rm tests/Shop.Tests/HoldBoundaryTests.cs; fi
    fi
    if ! find "$chapter" -type f -print -quit | grep -q .; then
        echo "Sem arquivos novos"
        continue
    fi
    cp -R "$chapter/." .
    if [[ ! -d $chapter/src && ! -d $chapter/tests && ! -f $chapter/Directory.Packages.props && ! -f $chapter/global.json ]]; then
        if [[ $1 == eshop-on-web && $n > 05 ]]; then vitrine; fi
        echo "Etapa aplicada sem alterações no backend"
        continue
    fi
    if [[ $1 == eshop-on-web ]]; then
        if [[ $n == 17 ]]; then mv .prova/HoldBoundaryTests.cs tests/Shop.Tests/; fi
        dotnet restore Shop.slnx --force-evaluate -v:q
        migration=
        case "$n" in
            04) dotnet tool restore; migration=Catalog ;;
            09) migration=Carts ;;
            10) migration=Accounts ;;
            13) migration=Orders ;;
            18) migration=OrderConfirmationOutbox ;;
        esac
        if [[ -n $migration ]]; then
            dotnet ef migrations add "$migration" --project src/Shop.Api --output-dir Persistence/Migrations
        fi
        dotnet restore Shop.slnx --locked-mode -v:q
        dotnet build Shop.slnx -c Release --no-restore -v:q
        if [[ -d tests/Shop.Tests ]]; then dotnet test Shop.slnx -c Release --no-build; fi
        if [[ $n > 05 ]]; then vitrine; fi
    else
        dotnet build MyMeetings.slnx -c Release -v:q
        if [[ -d tests ]]; then
            dotnet test MyMeetings.slnx -c Release --no-build --filter 'TestCategory!=PostgreSql'
        fi
        if [[ $n == 22 || $n == 26 ]]; then
            export MYMEETINGS_TEST_POSTGRES="Host=db;Database=provas;Username=lab;Password=$LAB_DB_KEY"
            ConnectionStrings__MyMeetings="$MYMEETINGS_TEST_POSTGRES" \
                dotnet run --project src/MyMeetings.DatabaseMigrator --no-launch-profile -c Release --no-build
            dotnet test tests/MyMeetings.PostgreSql.Tests -c Release --no-build
        fi
    fi
done
