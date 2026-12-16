#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

seed_count="$(docker compose exec -T mymeetingsdb sh -ec '
  psql -XAt -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c "$1"
' psql "SELECT count(*) FROM users.users WHERE login IN ('testAdmin@mail.com', 'testMember@mail.com');")"

case "$seed_count" in
  2) printf '%s\n' 'As duas contas de demonstração já existem.' ;;
  0)
    docker compose exec -T mymeetingsdb sh -ec '
      psql -X -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -f -
    ' < src/Database/CompanyName.MyMeetings.Database/Scripts/SeedDatabase.sql
    ;;
  *) printf '%s\n' 'Apenas uma conta de demonstração existe. Use uma base de testes vazia.' >&2; exit 1 ;;
esac
