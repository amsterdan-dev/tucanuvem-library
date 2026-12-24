#!/usr/bin/env bash
# Somente em máquina local com Docker e rede privada disponível.
set -euo pipefail
cd "$(dirname "$0")/.."
export COMPOSE_DISABLE_ENV_FILE=1
export VIRADA_REDE=${VIRADA_REDE:-10.219.43}
nome=$(docker run --rm --network none mcr.microsoft.com/dotnet/sdk:10.0.405 cat /proc/sys/kernel/random/uuid)
export COMPOSE_PROJECT_NAME="virada-prova-$nome"
dir=$(mktemp -d)
echo "relatórios=$dir"
imagens=()
limpar() {
  codigo=$?
  trap - EXIT
  ./m palco down --volumes || codigo=1
  for imagem in "${imagens[@]}"; do
    docker image rm "$imagem" >/dev/null 2>&1 || true
  done
  exit "$codigo"
}
trap limpar EXIT
esperar() {
  local esperado=$1 codigo=0
  shift
  "$@" || codigo=$?
  echo "esperado=$esperado observado=$codigo"
  test "$esperado" = "$codigo"
}
./m palco up -d registro
endereco=$(./m palco port registro 5000)
[[ $endereco =~ ^127\.0\.0\.1:[0-9]+$ ]]
imagens+=("$endereco/oficina:atual")
for cor in azul verde; do
  bash ci "$cor" "$cor" > "$dir/$cor" 2>&1 || { tail -25 "$dir/$cor"; exit 1; }
  read -r resultado nomeImagem id < <(tail -1 "$dir/$cor")
  [[ $resultado == APROVADA && $nomeImagem == virada-ci-*:"$cor" ]]
  test "$(docker image inspect --format '{{.Id}}' "$nomeImagem")" = "$id"
  imagens+=("$nomeImagem")
  ref=$(./m registrar "$nomeImagem")
  imagens+=("$ref")
  if [[ $cor == azul ]]; then export AZUL=$ref; else export VERDE=$ref; fi
done
test "$AZUL" != "$VERDE"
docker run --rm --network none "$AZUL" versao azul
docker run --rm --network none "$VERDE" versao verde
./m ambiente plano
./m ambiente aplicar
antes=$(./m palco ps -q azul)
test -n "$antes"
./m ambiente aplicar
depois=$(./m palco ps -q azul)
test "$antes" = "$depois"
esperar 60 ./m https https://porta:8443/origem
./m https https://oficina.test:8443/origem | grep '^https '
./m palco exec -T db psql -X -U postgres -d oficina -v ON_ERROR_STOP=1 < db/expandir.sql
./m palco up -d --wait --wait-timeout 75 verde
./m fiscal ponte http://azul:8080 http://verde:8080
./m fiscal ponte http://verde:8080 http://azul:8080
# Simule um recuo que ainda não chegou aos processos do NGINX.
./m palco exec -T porta sh /rota.sh canario
for i in {1..8}; do
  if piloto=$(./m https --max-time 3 -H "X-Grupo: piloto" https://oficina.test:8443/versao) &&
     [[ $piloto == verde ]]; then break; fi
  sleep 1
done
test "$piloto" = verde
test "$(./m https --max-time 3 https://oficina.test:8443/versao)" = azul
sed '/^\.\/m palco exec -T porta sh /d' trocar > "$dir/sem-recarga"
esperar 21 bash -s -- azul < "$dir/sem-recarga"
./m trocar azul
# Simule a perda da confirmação logo depois de mudar para verde.
sed '/^\.\/m trocar verde$/a exit 21' drenar > "$dir/sem-confirmacao"
esperar 21 bash -c 'source "$1" 25' ./drenar "$dir/sem-confirmacao" </dev/null
for grupo in controle piloto; do
  cor=$(./m https --max-time 3 -H "X-Grupo: $grupo" https://oficina.test:8443/versao)
  test "$cor" = azul
done
esperar 24 ./m drenar 1
./m drenar 25
esperar 20 ./m trocar verde
./m palco up -d --wait --wait-timeout 75 verde
(umask 077; esperar 23 ./m virar defeito) | tee "$dir/recuo"
grep -x 'decisão=azul' "$dir/recuo"

perto=$(sed -n 's/^evidências=//p' "$dir/recuo")
oficinaRecuo=$(sed -n 's/^oficina=//p' "$dir/recuo")
auditar() { ./m palco run --rm --no-deps -T auditor auditar "$oficinaRecuo" azul; }
cat "$perto/carga" "$perto/amostra" > "$dir/completa"
awk '/^PEDIDO .* 503$/ && !tirou {tirou=1; next} {print} END {if (!tirou) exit 1}' \
    "$dir/completa" > "$dir/uma-recusa-a-menos"
esperar 27 auditar < "$dir/uma-recusa-a-menos" | grep 'Total de pedidos divergente'
sed -E 's/^(PEDIDO )[^ ]+ /\1invalido /' "$dir/completa" > "$dir/id-invalido"
esperar 27 auditar < "$dir/id-invalido"
awk '/^PEDIDO .* 503$/ && !mudou {$2="11111111-1111-4111-8111-111111111111"; mudou=1} {print} END {if (!mudou) exit 1}' \
    "$dir/completa" > "$dir/recusa-trocada"
esperar 27 auditar < "$dir/recusa-trocada" | grep 'Resposta sem tentativa correspondente'
cat "$dir/completa" "$perto/amostra" > "$dir/repetida"
esperar 27 auditar < "$dir/repetida"
auditar < "$dir/completa"
(umask 077; ./m virar canario) | tee "$dir/promocao"
grep -x 'decisão=verde' "$dir/promocao"
pasta=$(sed -n 's/^evidências=//p' "$dir/promocao")
oficina=$(sed -n 's/^oficina=//p' "$dir/promocao")
test -s "$pasta/amostra"
esperar 27 ./m palco run --rm --no-deps -T auditor auditar "$oficina" verde < "$pasta/amostra"
./m trocar azul
./m fiscal provar https://oficina.test:8443
