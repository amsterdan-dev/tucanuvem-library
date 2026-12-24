#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
cd /livro
destino=$(mktemp -d)
pacote=/pt-br/arquivos/legado.tar.gz
bash scripts/arquivos >"$destino/manifesto"
tar tzf "$pacote" | sort >"$destino/recebidos"
diff "$destino/manifesto" "$destino/recebidos"
mkdir "$destino/estudo"
tar xzf "$pacote" -C "$destino/estudo"
while read -r item;do cmp "$item" "$destino/estudo/$item";done <"$destino/manifesto"
test -x "$destino/estudo/m"
test "$(wc -l <criterios)" = 16
for n in {01..16}; do
  arquivo="aulas/$n.cs"
  test -s "$arquivo"
  paginas=(/pt-br/"$n "*.md)
  test "${#paginas[@]}" = 1
  pagina=${paginas[0]}
  grep -Fq "./m aula $n" "$pagina"
  grep -Fq "./m erro $n" "$pagina"
  grep -Fq "docker compose run --rm -T dev bash montar $n aula" "$pagina"
  awk '/^```csharp$/{d=1;next} /^```$/{d=0} d' "$pagina" >"$destino/exemplo"
  diff -u "$arquivo" "$destino/exemplo"
done
cd "$destino/estudo"
export MATERIAL="$PWD"
# Um defeito que ainda passa no exemplo principal precisa cair no caso de fronteira.
cp aulas/04.cs "$destino/original"
sed -i 's|resposta.Headers.CacheControl =|if (id == 42) resposta.Headers.CacheControl =|' aulas/04.cs
codigo=0
bash validar 04 >"$destino/contraprova" 2>&1 || codigo=$?
cat "$destino/contraprova"
test "$codigo" = 42
grep -Fxq 'FALHA 04 impedir o armazenamento da decisão de retirada' "$destino/contraprova"
mv "$destino/original" aulas/04.cs
bash validar
