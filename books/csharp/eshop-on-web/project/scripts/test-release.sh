#!/usr/bin/env bash
set -euo pipefail
mkdir -p "$HOME"
work=$(mktemp -d)
cd /origem
tar --exclude=.git --exclude=.env --exclude=.local --exclude=node_modules --exclude=bin --exclude=obj --exclude=test-results -cf - . | tar -xf - -C "$work"
cd "$work"
dotnet restore Shop.slnx --locked-mode
dotnet test Shop.slnx -c Release --no-restore -m:2
