#!/usr/bin/env bash
set -euo pipefail
cd /work
tmp=$(mktemp -d)
trap 'rm -r -- "$tmp"' EXIT
python3 scripts/etapas.py "$tmp"
if (( $# )); then
    [[ $# == 1 && $1 =~ ^(0[1-9]|1[0-8])$ ]] || exit 2
    mkdir -p etapas
    mkdir "etapas/$1"
    cp -R "$tmp/$1/." "etapas/$1/"
    echo "Etapa $1 em etapas/$1"
    exit 0
fi

export DOTNET_CLI_UI_LANGUAGE=en
prove_failure() {
    local class=$1 signal=$2 trace="$tmp/failure"
    if dotnet test --project tests/Checks --filter-class "$class" >"$trace" 2>&1; then
        echo "Defeito passou em $class" >&2
        exit 1
    fi
    if ! grep -Fq "failed $class." "$trace" || ! grep -Fq "$signal" "$trace"; then
        cat "$trace"
        exit 1
    fi
    echo "Falha esperada em $class confirmada por $signal"
}

minimum=(0 1 4 17 20 23 28 28 29 29 29 29 36 36 37 37 37 37 37)
for stage in {01..18}; do
    cd "$tmp/$stage"
    echo "Conferindo etapa $stage"
    for file in scripts/*.sh; do
        if [[ -f $file ]]; then bash -n "$file"; fi
    done
    sh -n m
    ./m help >/dev/null
    dotnet build tests/Checks -warnaserror
    dotnet test --project tests/Checks --no-build --minimum-expected-tests "${minimum[10#$stage]}"
    # Os defeitos são introduzidos apenas em cópias temporárias e independentes.
    case "$stage" in
        02)
            cp src/Shipping/Dispatch.cs "$tmp/original.cs"
            sed -i 's/Issue(parcel.Shipment, parcel)/Issue(Guid.NewGuid(), parcel)/' src/Shipping/Dispatch.cs
            prove_failure RetryTests 'Actual:   2'
            cp "$tmp/original.cs" src/Shipping/Dispatch.cs
            sed -i '/catch (TimeoutException)/,$ s/return Attempt();/return Attempt() with { Number = 0 };/' src/Shipping/Dispatch.cs
            prove_failure RetryTests 'UmaRespostaPerdidaNaoDuplicaAEtiqueta'
            grep -Fq 'Assert.Equal() Failure' "$tmp/failure" ;;
        03)
            sed -i 's/(extra + 249) \/ 250/extra \/ 250/' src/Shipping/Postage.cs
            prove_failure PostageTests 'grams: 501, cents: 1440' ;;
        04)
            sed -i 's/() < quote.ExpiresAt/() <= quote.ExpiresAt/' src/Shipping/Quotes.cs
            prove_failure QuoteTests 'Assert.Null() Failure' ;;
        05)
            sed -i '/return 1200 +/i\        if (grams is > 1000 and <= 2000) blocks--;' src/Shipping/Postage.cs
            sed -i 's/MaxTest = 300/MaxTest = 300, Replay = "494268408839221208,14730613950296053439,4"/' tests/Checks/PostageProperties.cs
            prove_failure PostageProperties 'Weight { Grams = 1001 }'
            prove_failure PostageTests 'grams: 1001, cents: 1920' ;;
        06)
            sed -i 's/statusCode: 409/statusCode: 400/' src/Shipping/Program.cs
            prove_failure HttpTests 'Expected: Conflict' ;;
        07)
            bash -n scripts/rede.sh
            dotnet publish src/Shipping -c Release --no-restore -o "$tmp/app"
            # Crie o arquivo antes do fork. O pai pode chegar ao sed antes do filho.
            : > "$tmp/server"
            dotnet "$tmp/app/Shipping.dll" --urls http://127.0.0.1:0 > "$tmp/server" 2>&1 &
            pid=$!
            for i in {1..300}; do
                kill -0 "$pid" 2>/dev/null || { echo "A API parou antes de abrir a porta." >&2; exit 1; }
                url=$(sed -n 's/.*Now listening on: \(http:\/\/127\.0\.0\.1:[0-9]*\).*/\1/p' "$tmp/server")
                if [[ -n $url ]]; then break; fi
                sleep 0.1
            done
            test -n "$url"
            bash scripts/rede.sh "$url"
            kill "$pid"
            wait "$pid" || : ;;
        08)
            sed -i 's/int Cents,/[property: System.Text.Json.Serialization.JsonPropertyName("amount")] int Cents,/' src/Shipping/Quotes.cs
            dotnet test --project tests/Checks --filter-class HttpTests --minimum-expected-tests 5
            prove_failure SnapshotTests '"amount": 1440' ;;
        09)
            bash scripts/contract.sh
            sed -i 's/return Results.Ok(desk.Send(parcel));/var label = desk.Send(parcel); return Results.Ok(label with { Grams = label.Grams \/ 1000 });/' src/Shipping/Program.cs
            if bash scripts/contract.sh > "$tmp/pact" 2>&1; then exit 1; fi
            if ! grep -Fq 'grams' "$tmp/pact" || ! grep -Fq '501' "$tmp/pact" || ! grep -iq 'mismatch\|expected' "$tmp/pact"; then
                cat "$tmp/pact"
                exit 1
            fi
            echo 'Pact detectou a alteração de peso com esquema idêntico' ;;
        12)
            cp src/Shipping/Program.cs "$tmp/program.cs"
            sed -i '/o.Cookie.Name =/a\    o.Events.OnRedirectToLogin = c => { c.Response.Redirect(c.RedirectUri); return Task.CompletedTask; };' src/Shipping/Program.cs
            prove_failure AccessTests 'Expected: 401'
            grep -Fq 'Actual:   302' "$tmp/failure"
            cp "$tmp/program.cs" src/Shipping/Program.cs
            cp src/Shipping/Reviews.cs "$tmp/reviews.cs"
            sed -i '/if (http.Request.Headers\["X-Confirm"\]/d' src/Shipping/Reviews.cs
            prove_failure AccessTests 'Expected: 400'
            grep -Fq 'Actual:   204' "$tmp/failure"
            cp "$tmp/reviews.cs" src/Shipping/Reviews.cs
            sed -i 's/return Results.NotFound();/{ log.Confirmed[id] = "intruso"; return Results.NotFound(); }/' src/Shipping/Reviews.cs
            prove_failure AccessTests 'Assert.Empty() Failure' ;;
        14)
            sed -i '/Label Attempt()/i\        using var http = new System.Net.Http.HttpClient();' src/Shipping/Dispatch.cs
            dotnet test --project tests/Checks --filter-class RetryTests --minimum-expected-tests 1
            prove_failure ArchitectureTests 'HttpClient::.ctor' ;;
    esac
    echo "Etapa $stage OK"
done
