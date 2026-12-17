#!/usr/bin/env bash
set -euo pipefail
mkdir -p "$HOME"
cd "$(mktemp -d)"
for chapter in /etapas/*; do
    n=$(basename "$chapter")
    echo "$1 capítulo $n"
    if ! find "$chapter" -type f -print -quit | grep -q .; then
        echo "Sem arquivos novos"
        continue
    fi
    cp -R "$chapter/." .
    if [[ ! -d $chapter/src && ! -d $chapter/tests && ! -f $chapter/Directory.Packages.props && ! -f $chapter/global.json ]]; then
        echo "Etapa aplicada sem alterações no backend"
        continue
    fi
    if [[ $1 == eshop-on-web ]]; then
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
    else
        dotnet build MyMeetings.slnx -c Release -v:q
        if [[ -d tests ]]; then
            dotnet test MyMeetings.slnx -c Release --no-build --filter 'TestCategory!=PostgreSql'
        fi
        if [[ $n == 22 ]]; then
            export MYMEETINGS_TEST_POSTGRES="Host=db;Database=provas;Username=lab;Password=$LAB_DB_KEY"
            ConnectionStrings__MyMeetings="$MYMEETINGS_TEST_POSTGRES" \
                dotnet run --project src/MyMeetings.DatabaseMigrator --no-launch-profile -c Release --no-build
            dotnet test tests/MyMeetings.PostgreSql.Tests -c Release --no-build
        fi
    fi
done
