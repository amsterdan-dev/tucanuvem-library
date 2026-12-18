# 8. O nome na porta da oficina

No caixa, o endereço da oficina abre normalmente. Um colega troca o nome pelo do servidor e a conexão passa a falhar. Os dois nomes resolvem para o mesmo IP. A equipe cogita desligar a verificação do certificado para não atrasar Bia. O que deixaria de ser verificado?

## Chegar ao endereço e reconhecer o destino

O DNS resolveu uma pergunta sobre localização. Durante o estabelecimento do TLS, o cliente precisa verificar a identidade do servidor para aquele nome. Vamos separar três condições.

1. A cadeia precisa chegar a uma autoridade que o cliente aceita.
2. O nome solicitado precisa constar no certificado apresentado, no campo de nomes alternativos, ou SAN.
3. O certificado deve ser válido no momento da conexão e apropriado para servir HTTPS. O par remoto deve demonstrar posse da chave privada correspondente durante a negociação.

Se o nome estiver errado, adicionar outra autoridade à lista de confiança não corrige a identidade. Se o emissor for desconhecido, mudar o DNS não cria confiança. Vamos provocar os dois erros com um único certificado.

## Uma autoridade que vive só durante a emissão

Parta do palco do capítulo 7. O novo serviço vai rodar sem rede. Dentro dele o OpenSSL gera uma autoridade de laboratório, um par de chaves para a porta e um pedido de assinatura. A autoridade assina o certificado da porta. Ao final, separe os arquivos por quem precisa lê-los.

**Arquivo `infra/emitir.sh`**

```text
#!/usr/bin/env sh
set -eu
umask 077
cd /tmp
openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes \
    -keyout raiz.key -out raiz.crt -days 30 -subj /CN=Oficina-Laboratorio \
    -addext basicConstraints=critical,CA:TRUE -addext keyUsage=critical,keyCertSign
openssl req -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes \
    -keyout porta.key -out porta.csr -subj /CN=oficina.test
printf '%s\n' 'subjectAltName=DNS:oficina.test' 'extendedKeyUsage=serverAuth' \
    'basicConstraints=critical,CA:FALSE' > extensoes
openssl x509 -req -in porta.csr -CA raiz.crt -CAkey raiz.key -CAcreateserial \
    -out porta.crt -days 7 -extfile extensoes
openssl verify -CAfile raiz.crt -verify_hostname oficina.test porta.crt
cp porta.key porta.crt /certificados/
cp raiz.crt /publica/
chmod 644 /publica/raiz.crt
```

`umask 077` restringe os arquivos novos ao proprietário. Os comandos não pedem uma senha interativa. A opção `-nodes` nessa versão do OpenSSL produz uma chave sem criptografia em disco. Só usamos isso em volumes de laboratório privados. Não transporte essas chaves para servidores reais. O comando de verificação exige a cadeia e o nome antes de copiar o resultado. O [manual de requisições do OpenSSL](https://docs.openssl.org/3.5/man1/openssl-req/) explica os argumentos de geração e as extensões.

A chave da autoridade fica em `/tmp` do contêiner temporário. O volume `certificados` recebe a chave privada e o certificado do servidor. No volume `publica` fica somente o certificado público da autoridade. O cliente pode lê-lo com uma conta comum. Ele não ganha o poder de emitir certificados.

**Em `compose.palco.yaml`, substitua**

```yaml
        ipv4_address: ${VIRADA_REDE:-10.219.42}.10
    volumes:
      - ./infra/nginx.conf:/etc/nginx/nginx.conf:ro
  cliente:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    user: "1654:1654"
volumes:
```

**Por**

```yaml
        aliases: [oficina.test]
        ipv4_address: ${VIRADA_REDE:-10.219.42}.10
    volumes:
      - ./infra/nginx.conf:/etc/nginx/nginx.conf:ro
      - certificados:/certificados:ro
  emissor:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    network_mode: none
    volumes:
      - ./infra/emitir.sh:/emitir.sh:ro
      - certificados:/certificados
      - publica:/publica
    entrypoint: ["sh", "/emitir.sh"]
  cliente:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    user: "1654:1654"
    volumes:
      - publica:/publica:ro
volumes:
  certificados:
  publica:
```

O alias `oficina.test` pertence à rede do Compose. Use o cliente do laboratório. Não é preciso editar o arquivo de nomes do computador nem instalar um certificado no sistema. `porta` continua sendo o nome do serviço, o que nos permitirá chegar ao mesmo endereço com duas identidades solicitadas.

**Em `infra/nginx.conf`, substitua**

```text
        listen 8080;
```

**Por**

```text
        listen 8443 ssl;
        ssl_certificate /certificados/porta.crt;
        ssl_certificate_key /certificados/porta.key;
        ssl_protocols TLSv1.2 TLSv1.3;
```

Fechamos a entrada HTTP anterior e passamos a receber HTTPS na porta 8443. O [NGINX termina a conexão TLS](https://nginx.org/en/docs/http/configuring_https_servers.html). Entre ele e a API continua existindo HTTP na rede privada desta máquina. Se esse trecho atravessasse uma rede fora do nosso controle, eu exigiria proteção também no segundo salto e avaliaria autenticação mútua.

## Primeiro emita, depois recrie

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm -T emissor
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --force-recreate porta
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T porta nginx -t
```

Procure `porta.crt: OK` e a aprovação da configuração. Inverter a ordem faria o NGINX procurar arquivos que ainda não existem. A recriação é intencional. O processo em execução pode continuar com material carregado na memória mesmo depois de os arquivos no volume terem mudado.

Antes de rodar, escreva qual das três linhas deve devolver a visão de origem da API. Execute uma de cada vez e veja `echo "$?"` depois de cada chamada.

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS https://oficina.test:8443/origem
echo "$?"
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt https://porta:8443/origem
echo "$?"
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt https://oficina.test:8443/origem
echo "$?"
```

| Nome solicitado | Autoridade entregue ao curl | Resultado observado |
| --- | --- | --- |
| oficina.test | Lista padrão | 60, emissor desconhecido |
| porta | Raiz do laboratório | 60, nome incompatível |
| oficina.test | Raiz do laboratório | 0, esquema https e IP do cliente |

O código de erro sozinho não separa os dois diagnósticos. Leia a mensagem que o acompanha. Se o erro for de resolução ou conexão recusada, a negociação ainda não chegou à etapa que estamos testando. Confira o alias e o estado da porta antes de trocar o certificado. A [verificação do curl](https://curl.se/docs/sslcerts.html) fica ligada em todas as tentativas.

O último resultado também completa o exercício do capítulo anterior. A aplicação responde `https` mesmo recebendo uma conexão HTTP do intermediário. É o esquema informado pelo vizinho autorizado.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | dotnet | shell | down" ;;
  https) exec docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt "$@" ;;
```

```bash
# Máquina A
./m https https://oficina.test:8443/origem
./m https https://oficina.test:8443/versao
```

O atalho fornece a raiz apenas a essa execução do curl. Espere o esquema seguro e a revisão `azul`. Use esse endereço nas próximas provas.

## Sua vez

A porta tem um certificado de sete dias. Uma pessoa quer rodar o emissor de novo na véspera do vencimento e substituir os arquivos sem avisar os clientes. Que intervalo de falha isso pode criar? Planeje uma renovação em que os clientes não precisem suspender a verificação.

### Depois da tentativa

Nossa autoridade descartável muda em cada emissão. Um cliente que já leu a antiga pode recusar o servidor novo. Um cliente que leu a nova cedo demais pode recusar o certificado ainda carregado. Neste laboratório podemos parar a porta, emitir de novo e recriá-la. Em produção, manteria uma autoridade gerenciada e renovaria o certificado do serviço antes do vencimento. Se a raiz também mudar, distribuiria primeiro a confiança nas duas, trocaria o certificado, observaria os clientes e retiraria a raiz anterior por último.

Agora sabemos reconhecer a porta da oficina. A pergunta seguinte é se conseguimos reconhecer a imagem que colocamos atrás dela depois que uma etiqueta foi reutilizada.

[Voltar ao sumário](Sum%C3%A1rio.md)
