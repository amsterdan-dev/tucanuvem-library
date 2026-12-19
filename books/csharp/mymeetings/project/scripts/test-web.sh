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

if [[ ${1:-} == --api ]]; then
  bash scripts/check-api.sh "$project"
  exit
fi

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
  # A notícia foi recebida, mas o remetente perdeu a confirmação.
  sql() {
    "${compose[@]}" exec -T mymeetingsdb psql -XqAt -U mymeetings -d mymeetings -v ON_ERROR_STOP=1 -c "$1"
  }
  [[ $(sql "UPDATE administration.outboxmessages SET processeddate=NULL
    WHERE type='MeetingGroupProposalAcceptedNotification' AND processeddate IS NOT NULL RETURNING 1") == 1 ]]
  "${compose[@]}" run --rm --no-deps -T playwright npx --no-install playwright test -g 'cadastro por'
  [[ $(sql "SELECT count(*) FROM meetings.meetinggroups") == 2 ]]
  [[ $(sql "SELECT count(*) FROM administration.outboxmessages o
    JOIN meetings.inboxmessages m ON m.id=o.id JOIN payments.inboxmessages p ON p.id=o.id
    WHERE o.type='MeetingGroupProposalAcceptedNotification' AND o.processeddate IS NOT NULL") == 2 ]]
  echo "Reentrega confirmada nos dois destinos. Dois grupos no catálogo."
  exit 0
fi

# Copy the trace out before the test container is removed.
mkdir -p test-results
if docker cp "$runner:/app/test-results" "test-results/$project" 2>/dev/null; then
  printf 'Playwright artifacts: test-results/%s\n' "$project" >&2
fi
exit 1
