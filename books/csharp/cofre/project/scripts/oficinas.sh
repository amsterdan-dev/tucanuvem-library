#!/usr/bin/env bash
# Executar no SDK isolado. Só o C# delimitado da oficina vai para a cópia compilada.
set -euo pipefail
rascunho=$(mktemp -d)
cp -r aulas Cofre.csproj packages.lock.json montar "$rascunho/"
cd "$rascunho"

oficina() {
    local n=$1 ponto=$2 alvo=aulas/$1/Program.cs
    awk '
        /^## Oficina / { oficina=1; next }
        /^## / { oficina=0 }
        oficina && /^```csharp$/ { trecho=1; next }
        trecho && /^```$/ { exit }
        trecho { print "    " $0 }
    ' /pt-br/"$n"\ -*.md > exemplo
    test -s exemplo
    awk -v ponto="$ponto" '
      { print }
      index($0,ponto) {
          n++
          while ((getline linha < "exemplo") > 0) print linha
      }
      END { if (n != 1) exit 1 }
    ' "$alvo" > programa
    mv programa "$alvo"
    echo "OFICINA $n"
    DESTINO=$(mktemp -d) bash montar "$n" aula
}

oficina 02 'var ta = await'
oficina 03 '"confirmacao", token: ta'
oficina 04 '"bytes", Corpo(513)'
oficina 05 '"uma linha"'
oficina 06 'catch (System.Security.Cryptography.CryptographicException)'
oficina 07 '"saida");'
oficina 08 '"depois da cota"'
oficina 09 '"senha renovada"'
oficina 10 '"inventario final"'
