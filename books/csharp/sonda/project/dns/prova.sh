#!/usr/bin/env bash
set -euo pipefail
dir=/tmp/autoridade
mkdir "$dir" /tmp/resolvedor
cp dns/feira.zone "$dir/"
ip=$(getent ahostsv4 feira | awk 'NR==1 {print $1}')
[[ $ip && $ip != 127.* ]]

iniciar() {
    named -g -4 -n 1 -c "$PWD/dns/$1.conf" >"/tmp/$1/log" 2>&1 &
    pid=$!
}
perguntar() {
    dig @127.0.0.1 -p "$1" "$2.feira.test." "$3" +nocookie +tries=1 +time=1 "${@:4}"
}
aguardar() {
    for i in {1..50}; do
        if [[ $(perguntar "$1" "$2" A +short) == "$3" ]]; then return 0; fi
        sleep .1
    done
    tail /tmp/{autoridade,resolvedor}/log
    return 1
}
limpar() {
    for p in "${cache:-}" "${origem:-}"; do
        if [[ $p ]]; then kill "$p" 2>/dev/null || true; wait "$p" || true; fi
    done
}
trap limpar EXIT
iniciar autoridade; origem=$pid
aguardar 1053 ns 127.0.0.1
iniciar resolvedor; cache=$pid
aguardar 1054 ns 127.0.0.1

perguntar 1053 livros A +norecurse +noall +comments +answer
perguntar 1053 seis AAAA +short
[[ $(perguntar 1053 seis AAAA +short) == ::1 ]]
[[ $(perguntar 1054 livros A +short) == $'feira.test.\n127.0.0.1' ]]
negativa=$(perguntar 1054 nova A +noall +comments +authority)
echo "$negativa"
[[ $negativa == *NXDOMAIN* && $negativa == *SOA* ]]
vazia=$(perguntar 1054 seis A +noall +comments +authority)
echo "$vazia"
[[ $vazia == *NOERROR* && $vazia == *"ANSWER: 0"* && $vazia == *SOA* ]]

sed -i "s/( 1 /( 2 /; s/^@  IN A .*/@ IN A $ip/" "$dir/feira.zone"
echo "nova IN A $ip" >>"$dir/feira.zone"
named-checkzone feira.test "$dir/feira.zone"
kill -HUP "$origem"
aguardar 1053 nova "$ip"
[[ $(perguntar 1053 livros A +short) == "feira.test."$'\n'"$ip" ]]
antigo=$(perguntar 1054 livros A +short | tail -1)
[[ $antigo == 127.0.0.1 ]]
[[ $(perguntar 1054 nova A +comments) == *NXDOMAIN* ]]
echo "Autoridade $ip | cache $antigo | nova ainda NXDOMAIN"

consultar() {
    curl -fsS --max-time 3 --noproxy '*' --resolve "livros.feira.test:8080:$1" \
        http://livros.feira.test:8080/api/livros/42
}
rc=0
consultar "$antigo" || rc=$?
[[ $rc == 7 ]]
kill "$cache"; wait "$cache"; cache=
iniciar resolvedor; cache=$pid
aguardar 1054 nova "$ip"
atual=$(perguntar 1054 livros A +short | tail -1)
[[ $atual == "$ip" ]]
ficha=$(consultar "$atual")
[[ $ficha == *'"id":42'* && $ficha == *'A terceira margem'* ]]
echo "Cache novo $atual | $ficha"
