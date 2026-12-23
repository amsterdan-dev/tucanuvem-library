# O agendamento e o cache são locais. No Actions vale a receita original.
iniciar_laboratorio() {
    local manager="$HOME/.local/lib/tucanuvem/laboratorio.py"
    if [[ -f $manager && -z ${TUCANUVEM_LAB_ID:-} && ${GITHUB_ACTIONS:-} != true ]]; then
        exec /usr/bin/python3 -I "$manager" executar bash "$0" "$@"
    fi
    marcadores=()
    if [[ -n ${TUCANUVEM_LAB_ID:-} ]]; then
        [[ $TUCANUVEM_LAB_ID =~ ^tclab-[0-9a-f]{32}$ &&
           ${COMPOSE_PROJECT_NAME:-} == "$TUCANUVEM_LAB_ID" &&
           -f $HOME/.local/state/tucanuvem/$TUCANUVEM_LAB_ID ]] || {
            echo 'Identificador de laboratório inválido.' >&2
            exit 2
        }
        marcadores=(--label "io.tucanuvem.lab=$TUCANUVEM_LAB_ID")
    fi
}

# A sub-rede é opcional para máquinas sem blocos livres no pool padrão.
compor_laboratorio() (
    local -a arquivos=()
    local rede
    while [[ $1 == -f ]]; do arquivos+=(-f "$2"); shift 2; done
    if [[ -n ${TUCANUVEM_REDE_ENSAIO:-} ]]; then
        [[ $TUCANUVEM_REDE_ENSAIO =~ ^[0-9.]+/[0-9]+$ ]] || exit 2
        rede=$(mktemp)
        trap 'rm -f -- "$rede"' EXIT
        printf 'networks:\n  default:\n    ipam:\n      config:\n        - subnet: %s\n' "$TUCANUVEM_REDE_ENSAIO" > "$rede"
        arquivos+=(-f "$rede")
    fi
    docker compose -p "$COMPOSE_PROJECT_NAME" "${arquivos[@]}" "$@"
)
