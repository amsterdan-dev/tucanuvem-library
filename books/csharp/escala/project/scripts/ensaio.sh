#!/usr/bin/env bash
# Executar via Bash na máquina. Não compartilha dados nem o socket Docker com os serviços.
set -euo pipefail
cd "$(dirname "$0")/.."
origem=$PWD
pasta=$(mktemp -d)
export COMPOSE_PROJECT_NAME="escala-ensaio-$$-$RANDOM"
unset ESCALA_CHAVE COMPOSE_FILE COMPOSE_DISABLE_ENV_FILE COMPOSE_ENV_FILES
iniciado=0
limpar() {
    if (( iniciado )); then
        (cd "$pasta/etapas/15" && docker compose down --volumes --rmi local) || {
            echo "Confira o projeto $COMPOSE_PROJECT_NAME em $pasta" >&2
            return 1
        }
    fi
    rm -rf -- "$pasta"
}
trap limpar EXIT

docker run --rm --init --network none --user "$(id -u):$(id -g)" \
  -e HOME=/tmp -e DOTNET_NOLOGO=1 -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  -e DOTNET_PROCESSOR_COUNT=2 -v "$pasta:/work" -v "$origem/scripts:/work/scripts:ro" \
  -v "$origem/../pt-br:/pt-br:ro" -w /work \
  mcr.microsoft.com/dotnet/sdk:10.0.405 bash scripts/validar.sh --todas

cd "$pasta/etapas/15"
if [[ -n ${ESCALA_REDE:-} ]]; then
    # Uma faixa privada livre fornecida pelo operador é opcional. Só vale nesta cópia.
    [[ $ESCALA_REDE =~ ^10\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}/(2[4-8])$ ]] || exit 2
    printf 'networks:\n  default:\n    ipam:\n      config:\n        - subnet: "%s"\n' \
        "$ESCALA_REDE" > compose.override.yaml
fi
chmod +x m
./m init
iniciado=1
./m up
./m inscricao nova
./m turno aberto
./m memoria marcar
codigo=0
./m memoria conferir || codigo=$?
[[ $codigo == 37 ]] || { echo "A conferência precoce devolveu $codigo" >&2; exit 1; }
./m reiniciar
./m memoria conferir
./m balcoes
./m prova rede
echo "Reinício e dois balcões conferidos na etapa recuperada."
