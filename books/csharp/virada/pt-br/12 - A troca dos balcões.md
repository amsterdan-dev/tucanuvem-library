# 12. A troca dos balcões

A equipe já tem as duas versões prontas. O gerente quer desligar a azul, subir a verde e ver o que acontece. Quanto tempo a oficina precisa ficar sem receber pedidos se a candidata demorar a abrir a agenda?

## Blue-green em uma única máquina

Em uma troca blue-green mantemos dois conjuntos capazes de atender e movemos a entrada de um para o outro. Aqui cada conjunto tem uma instância e ambos usam o mesmo banco. Essa opção custa memória extra e conexões simultâneas. Reduz o tempo de troca porque a preparação acontece enquanto o conjunto anterior continua atendendo.

Se a máquina mal comporta uma versão, duplicar o conjunto pode provocar a indisponibilidade que pretendíamos evitar. Uma atualização gradual em lotes menores pode caber melhor, desde que o sistema tolere a mistura de versões por mais tempo. A compatibilidade estudada no capítulo 11 continua sendo necessária nos dois casos.

O que muda neste laboratório é **quem recebe a próxima conexão**. Os dados confirmados não viajam de volta no tempo quando mudamos a rota. Uma reserva aceita pela verde precisa ser reconhecida pela azul.

## Uma decisão por vez

Parta das duas versões da etapa 11. Vamos gerar um pequeno arquivo dentro da porta. O [mapa do NGINX](https://nginx.org/en/docs/http/ngx_http_map_module.html) associa uma entrada a um destino. Nesta primeira versão usamos apenas o valor padrão. Cada processo que atende conexões carrega uma configuração. A nova geração pode receber pedidos enquanto a antiga termina seu trabalho.

**Arquivo `infra/rota.sh`**

```bash
#!/bin/sh
set -eu
alvo=${1:-azul}
case "$alvo" in
  azul|verde) ;;
  *) exit 2 ;;
esac
if [ "$#" -gt 0 ]; then
  wget -q -T 3 -O /dev/null "http://$alvo:8080/pronta" || exit 20
  versao=$(wget -q -T 3 -O - "http://$alvo:8080/versao") || exit 20
  [ "$versao" = "$alvo" ] || exit 20
fi
printf 'map $host $destino { default %s; }\n' "$alvo" > /tmp/proxima
mv /tmp/proxima /tmp/alvo.conf
nginx -t
if [ "$#" -eq 0 ]; then exec nginx -g 'daemon off;'; fi
nginx -s reload
```

Na partida sem argumentos, escolhemos azul. Ao trocar, exigimos uma leitura de prontidão e uma identificação coerente **antes** de alterar o arquivo. A lista fechada impede transformar o argumento em um destino arbitrário. O `wget` da imagem NGINX consulta diretamente o serviço na mesma rede. A consulta HTTPS que faremos de fora responde a outra pergunta.

O arquivo é construído ao lado do destino e renomeado para evitar leitura parcial. `nginx -t` confere o conjunto. A [recarga do NGINX](https://nginx.org/en/docs/control.html) solicita que o processo principal inicie a nova geração. A confirmação de envio do sinal não prova que uma conexão nova chegou ao servidor que escolhemos. Se a configuração falhar, investigue o arquivo e reaplique um destino conhecido. A configuração já carregada pode continuar operando enquanto o arquivo em disco está incorreto.

**Em `infra/nginx.conf`, substitua**

```text
    server {
        listen 8443 ssl;
        ssl_certificate /certificados/porta.crt;
        ssl_certificate_key /certificados/porta.key;
        ssl_protocols TLSv1.2 TLSv1.3;
        location / {
            set $destino azul;
```

**Por**

```text
    include /tmp/alvo.conf;
    server {
        listen 8443 ssl;
        ssl_certificate /certificados/porta.crt;
        ssl_certificate_key /certificados/porta.key;
        ssl_protocols TLSv1.2 TLSv1.3;
        location / {
```

**Em `compose.palco.yaml`, substitua**

```yaml
    networks:
      default:
        aliases: [oficina.test]
        ipv4_address: ${VIRADA_REDE:-10.219.42}.10
    volumes:
```

**Por**

```yaml
    entrypoint: ["sh", "/rota.sh"]
    networks:
      default:
        aliases: [oficina.test]
        ipv4_address: ${VIRADA_REDE:-10.219.42}.10
    volumes:
      - ./infra/rota.sh:/rota.sh:ro
```

O processo final usa `exec` para ocupar a posição principal no contêiner. O arquivo de decisão em `/tmp` é transitório. Uma recriação da porta inicia em azul. Para uma frota real, persista a decisão aprovada fora da instância e serialize os operadores. Nesta oficina apenas uma pessoa ou rotina altera a rota por vez.

## Tente trocar cedo demais

A primeira linha reinstala a configuração da porta. Essa preparação interrompe a própria porta. Não a inclua na operação normal de troca. A partir da segunda linha observe a sequência sem recriar o intermediário.

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --force-recreate porta
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt https://oficina.test:8443/versao
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml stop verde
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T porta sh /rota.sh verde
echo "$?"
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt https://oficina.test:8443/versao
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --wait --wait-timeout 75 verde
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T porta sh /rota.sh verde
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt https://oficina.test:8443/versao
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal provar https://oficina.test:8443
```

A versão inicial é `azul`. Na primeira tentativa de mudar, a verde foi parada de propósito. Observamos uma falha de resolução e retorno 20. Uma conexão recusada também pode ocorrer enquanto o DNS ainda tem o endereço antigo. A chamada seguinte deve continuar chegando à azul.

Depois de recuperar a verde, a verificação interna passa e a porta recebe o sinal. Se a primeira consulta logo após a recarga ainda enxergar azul, abra uma conexão nova e repita. Exija `verde` antes de considerar a mudança concluída. A prova pelo fiscal deve registrar um único vencedor. Isso testa também o caminho de escrita. O verificador interno faz uma leitura.

## Automatize a observação do lado de fora

**Arquivo `trocar`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
[[ $# == 1 && $1 =~ ^(azul|verde)$ ]] || exit 2
./m palco exec -T porta sh /rota.sh "$1"
./m palco run --rm --no-deps -T cliente sh -ec '
  cor() {
    curl -fsS --max-time 3 --cacert /publica/raiz.crt -H "X-Grupo: $1" \
      https://oficina.test:8443/versao
  }
  for i in 1 2 3 4 5 6 7 8; do
    if controle=$(cor controle) && piloto=$(cor piloto) &&
       [ "$controle" = "$1" ] && [ "$piloto" = "$1" ]; then
      echo "ativo=$1"
      exit 0
    fi
    sleep 1
  done
  exit 21
' sh "$1"
```

Cada tentativa usa duas conexões novas no mesmo contêiner cliente. O primeiro `sh` inicia o interpretador. O segundo, depois do texto do programa, ocupa `$0`. Assim a cor pedida fica em `$1`. Dentro de `cor`, `$1` é o grupo da chamada.

Por que testar dois grupos se queremos um destino só? Nesta aula o NGINX atende `controle` e `piloto` na mesma cor. No próximo capítulo vamos poder separar os grupos. Imagine que só o piloto esteja na verde. Uma consulta comum já responderia azul antes do recuo. Para anunciar `ativo=azul`, exija que a consulta do piloto também volte à azul.

As oito tentativas limitam a espera. Cada chamada a `curl` pode levar até três segundos e há uma pausa entre tentativas. O código 20 indica uma recusa ao conferir o destino antes da troca. O retorno 21 indica que não conseguimos confirmar as duas rotas depois da ordem de recarga. Nesse caso trate o estado como desconhecido e confira os dois grupos antes de tomar outra decisão.

```bash
# Máquina A
bash trocar azul
```

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | trocar | dotnet | shell | down" ;;
  trocar) exec bash trocar "$@" ;;
```

```bash
# Máquina A
./m trocar verde
./m trocar azul
./m fiscal ponte http://verde:8080 https://oficina.test:8443
```

Na última linha a primeira gravação entra diretamente pela candidata, como se um pedido já estivesse em curso naquele servidor. A repetição passa pela porta depois do recuo. Na nossa oficina as respostas foram 201 e 200 com o mesmo pedido. O próximo capítulo ainda precisa medir o risco antes de expor todo mundo à verde.

## Sua vez

A verde fica saudável e devolve a versão correta, mas passa a cobrar duas vezes por um reparo. O operador recua em três segundos. Quais evidências você buscaria antes de encerrar o incidente?

### Depois da tentativa

Confirmaria as novas conexões na azul, localizaria o intervalo da exposição e cruzaria os pedidos aceitos com o histórico de cobranças. Uma chamada iniciada antes da troca ainda pode terminar depois dela. Reverter a rota contém novas exposições. Estornar ou reconciliar os efeitos já produzidos exige outra decisão, com chaves de operação e evidência do provedor. A [orientação sobre implantações seguras](https://learn.microsoft.com/en-us/azure/well-architected/operational-excellence/safe-deployments) ajuda a separar preparação, exposição, observação e recuperação.

[Voltar ao sumário](Sum%C3%A1rio.md)
