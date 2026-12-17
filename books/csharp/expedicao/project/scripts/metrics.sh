#!/usr/bin/env bash
set -euo pipefail
root=$(mktemp -d)
trap 'rm -r -- "$root"' EXIT
cp -R labs/Metrics/. "$root/"
cp src/Shipping/Postage.cs "$root/Rate/"
cp global.json "$root/"
cd "$root"
dotnet test --project Nu --minimum-expected-tests 2
dotnet tool install --tool-path "$root/tools" dotnet-stryker --version 5.2.0
cd Ms
measure() {
    dotnet test --project . --minimum-expected-tests "$1" --coverage \
        --coverage-output-format cobertura --coverage-output "$root/$1.xml"
    grep 'filename=.*Postage.cs' "$root/$1.xml"
    "$root/tools/dotnet-stryker" --test-runner mtp --concurrency 2 \
        --reporter json --skip-version-check --output "$root/run$1"
    jq -r '.files[].mutants[] | [.location.start.line, .replacement, .status] | @tsv' \
        "$root/run$1/reports/mutation-report.json"
}
measure 1
sed -i '/DataRow(500/a\    [DataRow(501, 1440)]' Cost.cs
measure 2
for state in 1:Survived 2:Killed; do
    jq -e --arg status "${state#*:}" '
        any(.files[].mutants[];
            .replacement == "1200 - 240 * blocks" and .status == $status)
    ' "$root/run${state%:*}/reports/mutation-report.json" >/dev/null
done
echo 'OK — 501 g revelou a troca de sinal'
