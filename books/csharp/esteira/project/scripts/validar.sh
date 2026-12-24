#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
cd /livro
destino=$(mktemp -d)
pacote=/pt-br/arquivos/esteira.tar.gz
bash scripts/arquivos >"$destino/manifesto"
tar tzf "$pacote" | sort >"$destino/recebidos"
diff "$destino/manifesto" "$destino/recebidos"
mkdir "$destino/estudo"
tar xzf "$pacote" -C "$destino/estudo"
while read -r item;do cmp "$item" "$destino/estudo/$item";done <"$destino/manifesto"
test -x "$destino/estudo/m"
test "$(wc -l <criterios)" = 20
for n in {01..20}; do
  arquivo=aulas/$n.cs
  test -f "$arquivo"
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
bash validar
bash /livro/scripts/limites.sh
