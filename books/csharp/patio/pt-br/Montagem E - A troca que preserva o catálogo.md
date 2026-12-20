# A troca que preserva o catálogo

Uma mudança em Tarefas deve deixar o Catálogo disponível. Circule toda instrução que recebe o nome da aplicação e procure uma que pudesse afetar ambas.

## Uma revisão por vez

Siga o nome de uma revisão desde a preparação até o recuo. Se houver migração, voltar a imagem pode não desfazer uma mudança de dados. Compare o que cada roteiro realmente altera.

### Executável `scripts/preparar`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
umask 077
mkdir -p .segredos .estado
chmod 700 .segredos .estado
for nome in postgres tarefas catalogo grafana; do
  if [[ ! -s .segredos/$nome ]]; then
    docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 openssl rand -hex 32 > ".segredos/$nome"
  fi
  chmod 444 ".segredos/$nome"
done
if [[ ! -s .segredos/acesso ]]; then
  read -rs -p 'Senha nova do operador web (mínimo de 16 caracteres): ' chave
  echo
  (( ${#chave} >= 16 )) || exit 2
  hash=$(printf '%s\n' "$chave" | docker run -i --rm --network none caddy:2.11.9-alpine caddy hash-password)
  [[ $hash == '$2'* ]] || exit 1
  printf 'basic_auth {\n  operador %s\n}\n' "$hash" > .segredos/acesso
fi
```

### Executável `scripts/permissoes`

```bash
#!/usr/bin/env bash
# Para a bancada e o ensaio de restauração em VM privada.
permissoes() {
  local alvo=${1:-$nome-db} x outro
  for x in tarefas catalogo;do
    outro=tarefas; if [[ $x == tarefas ]];then outro=catalogo;fi
    docker exec "$alvo" sh -ec '
      export PGPASSWORD="$(cat /run/secrets/"$1")"
      consultar() { psql -h 127.0.0.1 -X -U "app_$1" -d "$2" -v ON_ERROR_STOP=1 -c "$3"; }
      consultar "$1" "$1" "SELECT count(*) FROM patio.itens"
      if consultar "$1" "$2" "SELECT 1" >/tmp/negada 2>&1;then exit 1;fi
      grep -q "permission denied for database" /tmp/negada
      if consultar "$1" "$1" "BEGIN; CREATE TABLE patio.intrusa(i int); ROLLBACK" >/tmp/negada 2>&1;then exit 1;fi
      grep -q "permission denied for schema" /tmp/negada
      echo "$1: acesso cruzado e DDL recusados"
    ' sh "$x" "$outro"
  done
}

if [[ ${BASH_SOURCE[0]} == "$0" ]]; then
  set -euo pipefail
  cd "$(dirname "$0")/.."
  nome=$(docker compose ps -q db)
  test -n "$nome"
  permissoes "$nome"
fi
```

### Executável `scripts/migrar`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
[[ $# == 2 && $1 =~ ^(tarefas|catalogo)$ && $2 =~ ^(01|02)$ ]] || exit 2
docker compose exec -T db psql -X -U postgres -d "$1" -v ON_ERROR_STOP=1 \
  -v dono="dono_$1" -v usuario="app_$1" < "db/$2.sql"
```

### Executável `scripts/app`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
[[ ${1:-} =~ ^(tarefas|catalogo)$ ]] || exit 2
app=$1
shift
exec docker compose --env-file ".estado/$app.env" -p "patio-$app" -f apps/compose.yaml "$@"
```

### Executável `scripts/conferir`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
case "$1" in
  tarefas) site=TAREFAS ;;
  catalogo) site=CATALOGO ;;
  *) exit 2 ;;
esac
dominio=$(sed -n "s/^$site=//p" .env)
[[ $dominio =~ ^[A-Za-z0-9.-]+$ ]] || exit 2
resposta=$(curl -fsS --max-time 8 --retry 3 --retry-delay 2 -w '\n%{http_code}' "https://$dominio/api/pronta")
test "${resposta##*$'\n'}" = 200
json=${resposta%$'\n'*}
grep -Fq "\"app\":\"$1\"" <<< "$json"
grep -Fq '"esquema":"https"' <<< "$json"
grep -Fq "\"revisao\":\"$2\"" <<< "$json"
for caminho in / /api/itens;do
  test "$(curl -sS -o /dev/null --max-time 8 -w '%{http_code}' "https://$dominio$caminho")" = 401
done
bash scripts/app "$1" exec -T web node --input-type=module -e '
  const r = await fetch("http://127.0.0.1:3000/",{signal:AbortSignal.timeout(5000)})
  const html = await r.text()
  if (!r.ok || !html.includes("<footer") || process.env.REVISAO!==process.argv[1]) process.exit(1)
' "$2"
echo "$1 $2 pronto, porta protegida e SSR operacional"
```

### Executável `scripts/entregar`

```bash
#!/usr/bin/env bash
# A entrega remota só pode chamar sem argumentos. A volta é local.
set -euo pipefail
umask 077
cd /srv/patio
if (( $# == 0 )); then
  read -r app sha api web sobra
  [[ -z $sobra ]] || exit 2
elif (( $# == 2 )) && [[ $1 == --voltar ]]; then
  app=$2
else
  exit 2
fi
[[ $app =~ ^(tarefas|catalogo)$ ]] || exit 2
exec 9>".estado/$app.lock"
flock -n 9 || exit 3
if (( $# == 2 )); then
  anterior=.estado/$app.anterior
  [[ -s $anterior && ! -L $anterior ]] || exit 2
  [[ $(sed -n 's/^APP=//p' "$anterior") == "$app" ]] || exit 2
  sha=$(sed -n 's/^SHA=//p' "$anterior")
  api=$(sed -n 's/^API=.*@//p' "$anterior")
  web=$(sed -n 's/^WEB=.*@//p' "$anterior")
fi
[[ $sha =~ ^[a-f0-9]{40}$ ]] || exit 2
for d in "$api" "$web"; do [[ $d =~ ^sha256:[0-9a-f]{64}$ ]] || exit 2; done
prefixo=$(sed -n 's/^PREFIXO=//p' .env)
rede=$(sed -n 's/^REDE=//p' .env)
[[ $prefixo =~ ^ghcr\.io/[a-z0-9._-]+/[a-z0-9._-]+$ && $rede =~ ^10\.[0-9]{1,3}$ ]] || exit 2
atual=".estado/$app.env"
novo=$(mktemp .estado/proxima.XXXXXX)
trap 'rm -f -- "$novo"' EXIT
bloco=10
if [[ $app == catalogo ]]; then bloco=20; fi
printf 'APP=%s\nAPI=%s/api@%s\nWEB=%s/web@%s\nPROXY=%s.%s.2\nSHA=%s\n' \
  "$app" "$prefixo" "$api" "$prefixo" "$web" "$rede" "$bloco" "$sha" > "$novo"
docker compose --env-file "$novo" -p "patio-$app" -f apps/compose.yaml pull
bash scripts/migrar "$app" 02
anterior=
if [[ -s $atual ]]; then
  anterior=".estado/$app.anterior"
  cp "$atual" "$anterior"
fi
mv "$novo" "$atual"
if bash scripts/app "$app" up -d --wait --wait-timeout 120 &&
   bash scripts/conferir "$app" "$sha"; then exit 0; fi
echo "Falha ao validar $app" >&2
if [[ -n $anterior ]]; then
  cp "$anterior" "$atual"
  bash scripts/app "$app" up -d --wait --wait-timeout 120
  bash scripts/conferir "$app" "$(sed -n 's/^SHA=//p' "$atual")"
else
  echo 'Primeira instalação sem revisão anterior. Examine o serviço.' >&2
fi
exit 4
```

### Executável `scripts/receber`

```bash
#!/bin/sh
set -eu
exec /usr/bin/sudo -n /usr/local/sbin/patio-entregar
```

### Executável `scripts/voltar`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd /srv/patio
[[ ${1:-} =~ ^(tarefas|catalogo)$ ]] || exit 2
exec /usr/local/sbin/patio-entregar --voltar "$1"
```

### Executável `scripts/etapa`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
[[ ${1:-} =~ ^(0[3-9]|10)$ ]] || exit 2
export PATIO_LAB="e$1p$$"
echo "export PATIO_LAB=$PATIO_LAB"
./m lab construir
./m lab iniciar
(( 10#$1 >= 6 )) || exit 0
./m lab publicar v2
./m lab publicar v1
(( 10#$1 >= 7 )) || exit 0
./m lab copiar
./m lab restaurar
./m lab parar-novo
(( 10#$1 >= 8 )) || exit 0
./m lab medir
./m observar
(( 10#$1 >= 10 )) || exit 0
./m lab quebrar
```

### Executável `scripts/roteiro`

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
# Laboratório descartável do livro, isolado das configurações da VPS.
export PATIO_LAB="p$$"
echo "estudo=$PATIO_LAB"
./m portas
./m fronteira
./m lab construir
trap './m lab parar-novo; ./m lab parar' EXIT
./m lab iniciar
./m lab testar
./m lab publicar v2
./m lab publicar v1
./m lab copiar
./m lab restaurar
./m lab parar-novo
./m bloqueio
./m lab medir
./m observar
./m lab quebrar
./m lab recuperar
./m lab testar
```

## Uma entrega para ler

Mantenha o exemplo em diretório local fora de um repositório automatizado. Os nomes de segredos indicam entradas de outra instalação. Nenhum valor é necessário para a simulação. Não dispare a entrega.

### Arquivo `.github/workflows/entrega.yml`

```yaml
name: Pátio
on:
  workflow_dispatch:
    inputs:
      app:
        description: Aplicação
        required: true
        type: choice
        options: [tarefas, catalogo]
concurrency:
  group: patio-${{ inputs.app }}
  cancel-in-progress: false
permissions:
  contents: read
jobs:
  testar:
    if: github.ref == 'refs/heads/main'
    runs-on: ubuntu-24.04
    timeout-minutes: 20
    permissions:
      contents: read
      packages: write
    outputs:
      api: ${{ steps.enviar.outputs.api }}
      web: ${{ steps.enviar.outputs.web }}
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1
        with:
          persist-credentials: false
      - name: Construir e testar sem publicar
        run: |
          set -euo pipefail
          bash laboratorio/portas
          bash laboratorio/fronteira
          export PATIO_LAB=ci
          trap 'bash laboratorio/lab parar' EXIT
          docker build -t patio-ci-api:v1 --build-arg REVISAO="$GITHUB_SHA" api
          docker build -t patio-ci-web:v1 --build-arg REVISAO="$GITHUB_SHA" web
          bash laboratorio/lab iniciar
          bash laboratorio/lab testar
      - id: enviar
        name: Enviar os mesmos objetos ao GHCR
        env:
          TOKEN: ${{ secrets.GITHUB_TOKEN }}
        run: |
          set -euo pipefail
          echo "$TOKEN" | docker login ghcr.io -u "$GITHUB_ACTOR" --password-stdin
          trap 'docker logout ghcr.io' EXIT
          for alvo in api web; do
            nome="ghcr.io/${GITHUB_REPOSITORY,,}/$alvo"
            docker tag "patio-ci-$alvo:v1" "$nome:$GITHUB_SHA"
            docker push "$nome:$GITHUB_SHA" | tee "$RUNNER_TEMP/push"
            digest=$(sed -nE 's/^.*digest: (sha256:[a-f0-9]{64}) .*$/\1/p' "$RUNNER_TEMP/push")
            [[ $digest =~ ^sha256:[0-9a-f]{64}$ ]]
            echo "$alvo=$digest" >> "$GITHUB_OUTPUT"
          done
  instalar:
    runs-on: ubuntu-24.04
    needs: testar
    timeout-minutes: 10
    environment: producao
    permissions: {}
    steps:
      - name: Entregar pelo canal restrito
        env:
          ALVO: ${{ inputs.app }}
          API: ${{ needs.testar.outputs.api }}
          WEB: ${{ needs.testar.outputs.web }}
          CHAVE: ${{ secrets.CHAVE_DEPLOY }}
          HOST: ${{ vars.HOST }}
          IDENTIDADE: ${{ vars.KNOWN_HOSTS }}
        run: |
          set -euo pipefail
          umask 077
          cd "$RUNNER_TEMP"
          printf '%s\n' "$CHAVE" > identidade
          trap 'rm -f identidade conhecidos' EXIT
          printf '%s\n' "$IDENTIDADE" > conhecidos
          [[ $HOST =~ ^[a-z0-9.-]+$ ]]
          printf '%s %s %s %s\n' "$ALVO" "$GITHUB_SHA" "$API" "$WEB" |
            ssh -T -o BatchMode=yes -o IdentitiesOnly=yes -o StrictHostKeyChecking=yes \
              -o UserKnownHostsFile="$PWD/conhecidos" -i identidade "entrega@$HOST"
```

[Sumário](Sum%C3%A1rio.md) · [Voltar à primeira aula](01%20-%20O%20que%20cabe%20na%20primeira%20m%C3%A1quina.md) · [Continuar em F · O que guardar de cada ensaio](Montagem%20F%20-%20O%20que%20guardar%20de%20cada%20ensaio.md)
