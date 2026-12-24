#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
cd /livro
destino=$(mktemp -d)
pacote=/pt-br/arquivos/razao.tar.gz
bash scripts/arquivos >"$destino/manifesto"
tar tzf "$pacote" | sort >"$destino/recebidos"
diff "$destino/manifesto" "$destino/recebidos"
mkdir "$destino/estudo"
tar xzf "$pacote" -C "$destino/estudo"
while read -r item;do cmp "$item" "$destino/estudo/$item";done <"$destino/manifesto"
test -x "$destino/estudo/m"
test "$(wc -l <criterios)" = 15
for n in {01..15}; do
  arquivo="aulas/$n.cs"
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
export MATERIAL="$PWD"
# Um defeito que ainda passa no exemplo principal precisa cair no caso de fronteira.
cp aulas/03.cs "$destino/original"
sed -i 's|i < resto|(total == 10001 ? i >= partes - resto : i < resto)|' aulas/03.cs
codigo=0
bash validar 03 >"$destino/contraprova" 2>&1 || codigo=$?
cat "$destino/contraprova"
test "$codigo" = 42
grep -Fxq 'FALHA 03 conservar a soma, a ordem e a distância máxima de um centavo (total=10001, pessoas=2)' "$destino/contraprova"
mv "$destino/original" aulas/03.cs
cp aulas/11.cs "$destino/estorno"
sed -i '/ThrowIfNullOrWhiteSpace(chave)/d' aulas/11.cs
codigo=0
bash validar 11 >"$destino/vazia" 2>&1 || codigo=$?
test "$codigo" = 42
grep -Fx 'FALHA 11 recusar identificadores em branco antes de estornar' "$destino/vazia"
mv "$destino/estorno" aulas/11.cs
mv aulas/15.cs "$destino/fechamento"
codigo=0
bash validar >"$destino/ausente" 2>&1 || codigo=$?
test "$codigo" = 2
grep -Fx 'Etapa ausente ou inválida: 15' "$destino/ausente"
mv "$destino/fechamento" aulas/15.cs
bash validar
