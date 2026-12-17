#!/usr/bin/env bash
set -euo pipefail
mkdir -p "$HOME"
work=$(mktemp -d)
cd /origem
tar --exclude=.git --exclude=.env --exclude=.local --exclude=node_modules --exclude=bin --exclude=obj --exclude=test-results -cf - . | tar -xf - -C "$work"
cd "$work"
cd src
dotnet build CompanyName.MyMeetings.sln -c Release -m:2 -v:q
dotnet test CompanyName.MyMeetings.sln -c Release --no-build --filter 'FullyQualifiedName~UnitTests|FullyQualifiedName~ArchTests' -m:2
conn="Host=db;Database=provas;Username=lab;Password=$LAB_DB_KEY"
MYMEETINGS_MIGRATIONS_CONNECTION="$conn" dotnet run --project Database/DatabaseMigrator \
    -c Release --no-launch-profile -- Database/CompanyName.MyMeetings.Database/Scripts/Migrations/PostgreSQL
export ASPNETCORE_MyMeetings_IntegrationTests_ConnectionString="$conn"
for path in Modules/{Administration,Meetings,Payments,UserAccess}/Tests Tests Modules/Registrations/Tests; do
    dotnet test "$path/IntegrationTests" -c Release --no-build
done
