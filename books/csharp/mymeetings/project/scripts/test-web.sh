#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

MYMEETINGS_DB_PASSWORD="$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)"
export MYMEETINGS_DB_PASSWORD
project="mymeetings-web-test-$$-$RANDOM"
runner="$project-playwright"
compose=(docker compose -p "$project" -f docker-compose.yml -f compose.test.yaml --profile test)

cleanup() {
  docker rm -f "$runner" >/dev/null 2>&1 || true
  "${compose[@]}" down --volumes --remove-orphans --rmi local
}
trap cleanup EXIT

# Playwright and the SQL seed run against a fresh, private Compose network.
"${compose[@]}" up -d --build --wait --wait-timeout 120 web mail
"${compose[@]}" exec -T mymeetingsdb sh -ec '
  psql -Xq -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -f -
' < src/Database/CompanyName.MyMeetings.Database/Scripts/SeedDatabase.sql

if "${compose[@]}" run --build -T --name "$runner" playwright sh -ec '
  npm run export:contract -- --check
  cp apps/web/src/api/generated.ts /tmp/generated.committed.ts
  npm run generate:client
  if ! cmp -s /tmp/generated.committed.ts apps/web/src/api/generated.ts; then
    echo "The committed TypeScript client does not match Orval output." >&2
    diff -u /tmp/generated.committed.ts apps/web/src/api/generated.ts || true
    exit 1
  fi
  npm run check
  npm run test:e2e
'; then
  exit 0
fi

# Copy the trace out before the test container is removed.
mkdir -p test-results
if docker cp "$runner:/app/test-results" "test-results/$project" 2>/dev/null; then
  printf 'Playwright artifacts: test-results/%s\n' "$project" >&2
fi
exit 1
