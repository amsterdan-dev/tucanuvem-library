# Inclua este arquivo em Bash com "source". Nunca mostre o valor gerado.
new_key() {
    local value
    value=$(docker run --rm --network none node:24-bookworm-slim \
        node -p "require('node:crypto').randomBytes(24).toString('hex')") || return 1
    [[ $value =~ ^[0-9a-f]{48}$ ]] || return 1
    printf '%s\n' "$value"
}
