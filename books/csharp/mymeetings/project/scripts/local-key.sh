# Carregue com source. Não imprima valores de configuração.
random_hex() {
    local bytes=$1 value
    value=$(docker run --rm --network none node:24-bookworm-slim node -p \
        "require('node:crypto').randomBytes(Number(process.argv[1])).toString('hex')" "$bytes") || return 1
    [[ $value =~ ^[0-9a-f]+$ && ${#value} == $((2 * bytes)) ]] || return 1
    printf '%s' "$value"
}

# Gere antes de gravar. Um link só instala o temporário se o destino continuar livre.
install_key() (
    set -eu
    umask 077
    local file=$1 bytes=$2 prefix=${3:-} value temp
    if [[ -e $file || -L $file ]]; then
        if [[ ! -f $file || ! -s $file || -L $file ]]; then
            echo "Confira $file. Recupere o original ou mova o arquivo vazio antes de repetir." >&2
            exit 1
        fi
        exit 0
    fi
    value=$(random_hex "$bytes") || exit 1
    temp=$(mktemp "$file.XXXXXXXX") || exit 1
    trap 'rm -f -- "$temp"' EXIT
    printf '%s%s\n' "$prefix" "$value" > "$temp" || exit 1
    ln -- "$temp" "$file"
)
