#!/usr/bin/env bash
set -euo pipefail
# Provas do coletor em uma trilha descartável, sem conexão com o cluster.
source trafego
trilha=$(mktemp -d)
curl(){
  printf '%s' "$corpo" >"$trilha/corpo"
  printf '%s' "$status"
  return "$retorno_simulado"
}
corpo='Praia v1 linha-a'; status=200; retorno_simulado=0
[[ $(amostra) == "$corpo" ]]
corpo='Praia ruim linha-a'
[[ $(amostra) == 'EDICAO INDEVIDA' ]]
corpo='Praia v1 linha-a'
status=503
[[ $(amostra) == "HTTP 503" ]]
status=000; retorno_simulado=28
[[ $(amostra) == FALHOU ]]
status=200; retorno_simulado=0; corpo=FALHOU
[[ $(amostra) == "CORPO INESPERADO" ]]
printf '%s\n' linha-a linha-b linha-c >"$trilha/permitidos"
printf '%s\n' linha-b linha-c >"$trilha/finais"
printf '%s\n' linha-a linha-b >"$trilha/iniciais"
printf '%s\n' 'Praia v1 linha-a' 'Praia v1 linha-x' 'Praia v1 linha-b' >"$trilha/leituras"
if partida; then exit 1; fi
sed -i 's/linha-x/linha-b/' "$trilha/leituras"
partida
avaliar(){
  local antes=$1 fim=$2
  {
    printf '%s\n' 'Praia v1 linha-a' 'Praia v1 linha-b' 'Praia v1 linha-a' "$antes"
    for _ in 1 2 3 4; do echo 'Praia v1 linha-b'; done
    printf '%s\n' "$fim"
  } >"$trilha/leituras"
  julgar
}
printf '%s\n' 'Praia v1 linha-b' >"$trilha/durante"
avaliar FALHOU 'Praia v1 linha-c'
: >"$trilha/durante"
if avaliar FALHOU 'Praia v1 linha-c'; then exit 1; fi
printf '%s\n' FALHOU FALHOU >"$trilha/durante"
if avaliar $'FALHOU\nFALHOU' 'Praia v1 linha-c'; then exit 1; fi
printf '%s\n' 'Praia v1 linha-b' >"$trilha/durante"
avaliar FALHOU 'Praia v1 linha-c'
if avaliar 'HTTP 503' 'Praia v1 linha-c'; then exit 1; fi
if avaliar 'Praia v1 linha-intrusa' 'Praia v1 linha-c'; then exit 1; fi
if avaliar 'Praia v1 linha-a' 'Praia v1 linha-a'; then exit 1; fi
if avaliar $'FALHOU\nFALHOU\nFALHOU' 'Praia v1 linha-c'; then exit 1; fi
# Importa somente as funções. A verificação não abre uma conexão.
sed -n '/^destinos(){/,/^source "aulas/{ /^source "aulas/!p; }' ensaio > "$trilha/funcoes"
source "$trilha/funcoes"
k(){ printf '%s\n' "$estado"; }
placa(){ printf '%s' "$corpo"; return "$retorno_simulado"; }
estado=$'linha-a=true\nlinha-b=true'
corpo='Praia v1 linha-b'
responde Praia
retorno_simulado=18
if responde Praia; then exit 1; fi
retorno_simulado=0
corpo=$'Praia v1 linha-b\nPraia ruim linha-x'
if responde Praia; then exit 1; fi
corpo='Praia v1 linha-b'
estado=$'linha-a=true\nlinha-b=false'
if responde Praia; then exit 1; fi
estado=$'linha-a=true\nlinha-a=true'
if contar 2; then exit 1; fi
estado=$'linha-a=true\nlinha-b=true\nlinha-b=true'
if apos_recusa=$(destinos); then exit 1; fi
[[ $apos_recusa == $'linha-a\nlinha-b' ]]
estado=''
if reinicios linha-a; then exit 1; fi
echo 'Coletor distingue transporte, HTTP, corpo e destinos finais.'
