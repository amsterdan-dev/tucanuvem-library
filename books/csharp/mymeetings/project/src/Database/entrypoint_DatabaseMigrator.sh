#!/bin/sh
set -eu

export MYMEETINGS_MIGRATIONS_CONNECTION="$ASPNETCORE_MyMeetings_IntegrationTests_ConnectionString"
exec dotnet DatabaseMigrator.dll /migrations
