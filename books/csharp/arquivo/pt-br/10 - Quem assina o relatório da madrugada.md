# 10. Quem assina o relatório da madrugada

Às duas da manhã não há ninguém na secretaria. O processo de relatórios precisa consultar os títulos da escola. Usar o usuário de Ana misturaria o trabalho da pessoa com o da automação. O que deve acontecer se essa rotina tentar editar uma ata?

Vamos usar o fluxo OAuth de credenciais do cliente. O próprio processo se identifica perante o provedor e recebe um token com escopo de leitura. Esta prova usa um [Keycloak em container](https://www.keycloak.org/server/containers) e as chaves que ele cria no laboratório. Não cadastraremos uma senha reutilizável no livro.

## Monte um domínio de identidade descartável

**Arquivo `scripts/realm.py`**

```python
import json
import secrets
from pathlib import Path

secret = secrets.token_urlsafe(40)
Path("/exchange/service").write_text(secret)
audience = {
    "name": "destino", "protocol": "openid-connect",
    "protocolMapper": "oidc-audience-mapper",
    "config": {"included.custom.audience": "arquivo-api",
               "access.token.claim": "true", "id.token.claim": "false"}
}


def scope(name):
    return {"name": name, "protocol": "openid-connect",
            "attributes": {"include.in.token.scope": "true"}}


service = {
    "clientId": "relatorio", "protocol": "openid-connect", "enabled": True,
    "publicClient": False, "secret": secret, "serviceAccountsEnabled": True,
    "standardFlowEnabled": False, "directAccessGrantsEnabled": False,
    "defaultClientScopes": ["arquivo.ler"], "protocolMappers": [audience]
}
realm = {
    "realm": "arquivo", "enabled": True, "sslRequired": "all",
    "clientScopes": [scope("arquivo.ler"), scope("arquivo.editar")],
    "clients": [service]
}
Path("/authority/arquivo-realm.json").write_text(json.dumps(realm))
```

Um *realm* reúne os clientes, usuários e configurações que o provedor administra. O programa de Python prepara a [importação local](https://www.keycloak.org/server/importExport) quando o ambiente nasce. O arquivo gerado contém o segredo da rotina. Por isso é criado no volume de preparação. O segredo entra também na área de troca para o cliente de teste.

O mapeador de audiência inclui `arquivo-api` nos tokens de acesso. Os escopos existem no domínio, mas o cliente de relatório recebe apenas `arquivo.ler`. Habilitamos a conta de serviço e desativamos os fluxos de login humano desse cliente. Esse detalhe sustenta a regra do capítulo anterior que associa `azp=relatorio` a uma identidade de serviço. Consulte a [administração de clientes e escopos no Keycloak](https://www.keycloak.org/docs/latest/server_admin/).

**Arquivo `scripts/provider.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
bash /proof/init.sh
umask 077
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=issuer \
    -addext 'subjectAltName=DNS:issuer' \
    -keyout /authority/issuer.key -out /authority/issuer.crt 2>/dev/null
cp /authority/issuer.crt /private/
cp /authority/issuer.crt /exchange/
python3 /proof/realm.py
chown -R 1000:0 /authority
chmod 700 /authority
chown -R 1654:1654 /private /exchange
```

Geramos um segundo certificado para `issuer`. O provedor conserva a chave privada. A API e o cliente recebem o certificado público para validar a comunicação. A [configuração TLS do Keycloak](https://www.keycloak.org/server/enabletls) aceita o par de arquivos PEM. As chaves que assinam tokens têm outra função e são geridas pelo provedor.

**Arquivo `compose.id.yaml`**

```yaml
services:
  init:
    volumes:
      - authority:/authority
    command: ["bash", "/proof/provider.sh"]
  issuer:
    image: quay.io/keycloak/keycloak:26.8.3
    command: ["start-dev", "--import-realm", "--http-enabled=false"]
    environment:
      KC_HOSTNAME: https://issuer:8443
      KC_HTTPS_CERTIFICATE_FILE: /opt/keycloak/data/import/issuer.crt
      KC_HTTPS_CERTIFICATE_KEY_FILE: /opt/keycloak/data/import/issuer.key
      KC_LOG_LEVEL: warn
    volumes:
      - authority:/opt/keycloak/data/import:ro
  api:
    environment:
      SSL_CERT_FILE: /private/issuer.crt
volumes:
  authority:
```

O segundo arquivo Compose altera o comando de preparação e acrescenta o emissor. `SSL_CERT_FILE` aponta o processo da API para o certificado usado neste laboratório fechado. A chave privada do emissor permanece fora do volume da API. `start-dev` é uma escolha para dados fictícios em uma rede temporária, sem portas publicadas. O desenho não define uma instalação de Keycloak para uso externo.

## Peça o mínimo e veja o que sobra

**Arquivo `scripts/service.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
umask 077
authority=https://issuer:8443/realms/arquivo
echo 'Aguardando a descoberta do provedor local'
curl -fs --cacert /exchange/issuer.crt --max-time 4 \
    --retry 359 --retry-all-errors --retry-delay 1 --retry-max-time 360 \
    -o /tmp/discovery "$authority/.well-known/openid-configuration" ||
    { echo 'Provedor indisponível. Confira a partida e o certificado.' >&2; exit 1; }
jq -e --arg url "$authority" '.issuer==$url' /tmp/discovery >/dev/null
curl -fsS --cacert /exchange/issuer.crt --max-time 10 \
    -d grant_type=client_credentials -d client_id=relatorio \
    --data-urlencode client_secret@/exchange/service \
    "$authority/protocol/openid-connect/token" |
    jq -er '"Authorization: Bearer " + .access_token' > /tmp/bearer

call() {
    local path=$1 expected=$2 code
    shift 2
    code=$(curl -sS --cacert /exchange/api.crt --max-time 15 \
        -H @/tmp/bearer -o /tmp/body -w '%{http_code}' \
        "https://api:8443/api/documentos$path" "$@")
    echo "Relatório $path recebeu $code"
    test "$code" = "$expected"
}
call "" 200
jq -e '.==[{"id":1,"title":"Ata da escola"}]' /tmp/body >/dev/null
call /2 404
call /1/titulo 403 --json '{"title":"Indevido"}'
call /1 200
jq -e '.title=="Ata da escola"' /tmp/body >/dev/null
echo 'OK — leitura limitada ao serviço e à organização'
```

O cliente confere a identidade anunciada pelo documento de descoberta. A primeira partida do provedor pode demorar. O curl repete somente a leitura inicial. Em uma bancada compartilhada, a primeira partida demorou mais de três minutos. Quando repetimos apenas a consulta com o provedor já ativo, ela funcionou. Por isso a sondagem inicial agora admite novas tentativas por até seis minutos. O comando para assim que recebe a resposta. A conferência do emissor permanece obrigatória antes de enviar qualquer credencial.

Se a janela vencer, observe em que estágio o roteiro parou. O erro de descoberta ocorre antes da entrada do cliente. Ele não permite concluir que o cliente foi recusado. Confira os recursos disponíveis para a bancada e repita o ensaio com menos compilações simultâneas. O atalho remove os volumes ao sair, então a próxima execução também medirá uma partida do zero. Uma identidade anunciada diferente da esperada deve interromper o exercício.

O corpo de obtenção do token inclui o segredo lido do arquivo com `--data-urlencode`. O cabeçalho do pedido seguinte fica no container do cliente e desaparece ao sair. Evite `set -x` e `curl -v` neste roteiro.

Faça três previsões antes da partida. O pedido direto do documento 2 chega a qual camada? O pedido de alteração de 1 chega ao manipulador de negócio? Qual observação mostra que o título foi preservado?

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="arquivo-oauth-${id:?}"
  echo "Ensaio $project"
  dc() {
      local args=(-p "$project" -f compose.lab.yaml -f compose.id.yaml)
      if [[ -z ${ARQUIVO_REDE:-} ]]; then
          docker compose "${args[@]}" "$@"
          return
      fi
      [[ $ARQUIVO_REDE =~ ^10\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}/2[4-8]$ ]] || {
          echo 'Confira ARQUIVO_REDE' >&2
          return 2
      }
      printf 'networks:\n  default:\n    ipam:\n      config:\n        - subnet: "%s"\n' "$ARQUIVO_REDE" |
          docker compose "${args[@]}" -f - "$@"
  }
  trap 'dc down --volumes --rmi local' EXIT
  dc build init api client
  dc run --rm -T init
  dc up -d issuer api
  dc run --rm -T client bash /proof/service.sh
)
```

O provedor e a API usam o mesmo nome de autoridade visto pelo cliente dentro da rede. O nome `issuer` faz parte da identidade que verificamos. Copiar o token para outra instalação não resolveria uma divergência de emissor ou de chave.

**Arquivo `scripts/federation.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail
id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
project="arquivo-id-${id:?}"
echo "Ensaio $project"
dc() {
    local args=(-p "$project" -f compose.lab.yaml -f compose.id.yaml)
    if [[ -z ${ARQUIVO_REDE:-} ]]; then
        docker compose "${args[@]}" "$@"
        return
    fi
    [[ $ARQUIVO_REDE =~ ^10\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}/2[4-8]$ ]] || {
        echo 'Confira ARQUIVO_REDE' >&2
        return 2
    }
    printf 'networks:\n  default:\n    ipam:\n      config:\n        - subnet: "%s"\n' "$ARQUIVO_REDE" |
        docker compose "${args[@]}" -f - "$@"
}
trap 'dc down --volumes --rmi local' EXIT
dc build init api client
dc run --rm -T init
dc up -d issuer api
dc run --rm -T client bash /proof/service.sh
```

Acrescente o atalho que executa a sequência no Bash da máquina. Para repetir a prova com outra instalação vazia, rode o atalho uma vez.

**Em `m`, substitua**

```bash
    run) fixed "$@"; dev dotnet run --project src/Arquivo --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    cluster) fixed "$@"; bash scripts/cluster.sh ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
    run) fixed "$@"; dev dotnet run --project src/Arquivo --no-launch-profile -- --urls http://0.0.0.0:5509 ;;
    cluster) fixed "$@"; bash scripts/cluster.sh ;;
    federation) fixed "$@"; bash scripts/federation.sh ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  run                 Iniciar a API na porta interna 5509
  cluster             Testar a sessão em três servidores HTTPS
HELP
        ;;
```

**Por**

```bash
  run                 Iniciar a API na porta interna 5509
  cluster             Testar a sessão em três servidores HTTPS
  federation          Testar o provedor local de identidade
HELP
        ;;
```

```bash
# Máquina
./m federation
```

## Exercício · Três maneiras de recusar

Compare o resultado ao desafio de autenticação do capítulo 9. Faça uma tabela com resposta, camada e efeito no banco.

**Resposta comentada.** O cookie sozinho recebeu 401 porque faltava uma credencial adequada para essa entrada. O serviço autenticado pediu leitura de outro domínio e recebeu 404 por decisão de recurso. Ao tentar editar na própria organização, recebeu 403 porque faltava o escopo de escrita. A leitura posterior encontrou o título inicial. Uma verificação independente da persistência tornaria a última observação ainda mais forte. No próximo capítulo vamos repetir a história com pessoas, sem entregar ao programa do balcão o segredo do cliente de serviço.

**A seguir** · [Quatro pessoas e um cliente público](11%20-%20Quatro%20pessoas%20e%20um%20cliente%20p%C3%BAblico.md)
