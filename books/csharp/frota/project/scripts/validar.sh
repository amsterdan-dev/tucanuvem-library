#!/usr/bin/env bash
set -euo pipefail
cd /livro
bash scripts/testar-trafego.sh
export LC_ALL=C
d=$(mktemp -d)
pacote=/pt-br/arquivos/frota.tar.gz
bash scripts/arquivos > "$d/lista"
tar tzf "$pacote" | sort > "$d/pacote"
diff -u "$d/lista" "$d/pacote"
mkdir "$d/estudo"
tar xzf "$pacote" -C "$d/estudo"
while read -r f; do cmp "$f" "$d/estudo/$f"; done < "$d/lista"
test -x "$d/estudo/m"
for f in m ensaio validar entrega trafego empacotar aulas/{01..14}; do bash -n "$f"; done
for n in {01..14}; do
  arquivos=(/pt-br/"$n "*.md)
  [[ ${#arquivos[@]} == 1 ]]
  p=${arquivos[0]}
  grep -Fq "./m aula $n" "$p"
  grep -Fq "./m erro $n" "$p"
  grep -Fq "docker compose run --rm -T dev bash ensaio $n aula" "$p"
  awk '/^```sh$/{on=1;next} /^```$/{on=0} on' "$p" >"$d/bloco"
  diff -u "aulas/$n" "$d/bloco"
done
for par in 01:csharp:Program.cs 02:yaml:compose.yaml 03:yaml:k8s/isolado.yaml 04:yaml:k8s/linha.yaml 05:yaml:k8s/placa.yaml 07:yaml:k8s/config.yaml 12:shell:trafego 13:shell:entrega; do
  IFS=: read -r n lang f <<< "$par"
  awk -v a='```'"$lang" '$0==a{on=1;next} /^```$/{on=0} on' /pt-br/"$n "*.md >"$d/aux"
  diff -u "$f" "$d/aux"
done
# Os dois roteiros aparecem também na montagem. Confira as cópias das aulas.
for par in 01:m 06:ensaio; do
  n=${par%:*}
  awk '/^#!\/usr\/bin\/env bash$/{on=1} /^```$/{on=0} on' /pt-br/"$n "*.md >"$d/repetido"
  diff -u "${par#*:}" "$d/repetido"
done
if [[ ${1:-} == --sem-cluster ]]; then
  echo "Pacote, trechos e coletor conferidos sem cluster."
  exit 0
fi
cd "$d/estudo"
ret=0
bash ensaio 01 erro || ret=$?
[[ $ret == 42 ]]
bash validar
