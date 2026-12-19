#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
./m shell scripts/read-openapi.sh
./m npm ci --no-audit --no-fund
./m npm run generate:client
