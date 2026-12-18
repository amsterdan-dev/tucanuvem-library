#!/bin/sh
set -eu
alvo=${1:-azul}
padrao=azul
piloto=azul
falha=0
case "$alvo" in
  azul) ;;
  verde) padrao=verde; piloto=verde ;;
  canario) piloto=verde ;;
  defeito) piloto=verde; falha=1 ;;
  *) exit 2 ;;
esac
if [ "$#" -gt 0 ]; then
  for cor in "$padrao" "$piloto"; do
    wget -q -T 3 -O /dev/null "http://$cor:8080/pronta" || exit 20
    versao=$(wget -q -T 3 -O - "http://$cor:8080/versao") || exit 20
    [ "$versao" = "$cor" ] || exit 20
  done
fi
cat > /tmp/proxima <<FIM
map \$http_x_grupo \$destino { default $padrao; piloto $piloto; }
map \$destino \$avaria { default 0; verde $falha; }
FIM
mv /tmp/proxima /tmp/alvo.conf
nginx -t
if [ "$#" -eq 0 ]; then exec nginx -g 'daemon off;'; fi
nginx -s reload
