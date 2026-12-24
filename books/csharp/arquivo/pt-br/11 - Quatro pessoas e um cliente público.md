# 11. Quatro pessoas e um cliente público

O aplicativo do balcão será distribuído para várias escolas. Qualquer segredo embutido no programa iria junto com cada cópia. O cliente do relatório da madrugada podia manter credenciais no servidor. Para este cliente público vamos usar uma jornada de autorização com código e PKCE.

A pessoa se identifica na tela do provedor. Nosso cliente precisa descobrir quem entrou. A API precisa saber se pode atender ao pedido. [OpenID Connect](https://openid.net/specs/openid-connect-core-1_0.html) cobre a identificação sobre OAuth. Separe desde já os dois documentos recebidos ao concluir a jornada.

| Documento | Destinatário | Pergunta |
| --- | --- | --- |
| ID token | Cliente `balcao` | A qual sessão e pessoa a autenticação corresponde? |
| Access token | Recurso `arquivo-api` | Que operações este cliente pode solicitar? |

## Prepare pessoas com vínculos conhecidos

**Em `scripts/realm.py`, substitua**

```python
    "defaultClientScopes": ["arquivo.ler"], "protocolMappers": [audience]
}
realm = {
    "realm": "arquivo", "enabled": True, "sslRequired": "all",
    "clientScopes": [scope("arquivo.ler"), scope("arquivo.editar")],
    "clients": [service]
}
Path("/authority/arquivo-realm.json").write_text(json.dumps(realm))
```

**Por**

```python
    "defaultClientScopes": ["arquivo.ler"], "protocolMappers": [audience]
}
public = {
    "clientId": "balcao", "protocol": "openid-connect", "enabled": True,
    "publicClient": True, "standardFlowEnabled": True,
    "directAccessGrantsEnabled": False,
    "redirectUris": ["http://127.0.0.1:7541/volta"],
    "attributes": {"pkce.code.challenge.method": "S256"},
    "defaultClientScopes": ["arquivo.ler"],
    "optionalClientScopes": ["arquivo.editar"],
    "protocolMappers": [audience, {
        "name": "sujeito", "protocol": "openid-connect",
        "protocolMapper": "oidc-sub-mapper", "config": {"access.token.claim": "true"}
    }]
}
people = []
for i, name in enumerate(["ana", "leo", "rui", "bia"], 1):
    password = secrets.token_urlsafe(32)
    Path("/desk/" + name).write_text(password)
    people.append({
        "id": f"aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa{i}",
        "username": name, "enabled": True, "emailVerified": True,
        "email": name + "@example.invalid", "firstName": name, "lastName": "Teste",
        "credentials": [{"type": "password", "value": password, "temporary": False}]
    })
realm = {
    "realm": "arquivo", "enabled": True, "sslRequired": "all",
    "clientScopes": [scope("arquivo.ler"), scope("arquivo.editar")],
    "clients": [service, public], "users": people
}
Path("/authority/arquivo-realm.json").write_text(json.dumps(realm))
```

O cliente declara um endereço de retorno exato, fluxo padrão e PKCE com `S256`. As senhas são aleatórias e exclusivas deste ensaio. Os identificadores das pessoas precisam coincidir com os vínculos cadastrados no Arquivo. A primeira execução encontrou uma diferença reveladora. A entrada de Ana funcionou, mas a leitura da pasta devolveu 404. Faltava `sub` no token de acesso do cliente. O mapeador de sujeito passou a incluí-lo explicitamente. A aplicação continuou recusando identidades sem vínculo. Se o provedor criasse outros identificadores, a aplicação deveria recusar vínculos desconhecidos em vez de adivinhar pelo nome.

**Em `scripts/provider.sh`, substitua**

```bash
cp /authority/issuer.crt /private/
cp /authority/issuer.crt /exchange/
python3 /proof/realm.py
chown -R 1000:0 /authority
chmod 700 /authority
chown -R 1654:1654 /private /exchange
```

**Por**

```bash
cp /authority/issuer.crt /private/
cp /authority/issuer.crt /exchange/
cp /authority/issuer.crt /desk/
cat /exchange/api.crt /exchange/issuer.crt > /desk/trust.pem
chmod 700 /desk
python3 /proof/realm.py
chown -R 1000:0 /authority
chmod 700 /authority
chown -R 1654:1654 /private /exchange /desk
```

O volume `desk` entrega ao navegador os materiais de teste das quatro pessoas e os certificados públicos. O segredo do relatório fica no volume anterior. O mesmo nome de diretório dentro de containers diferentes pode apontar para volumes diferentes.

## Acompanhe uma única entrada

```text
Cliente                 Navegador                 Provedor
gera verificador
guarda estado e nonce
desafio S256 ----------> abre autorização ------> login
                        recebe código <--------- retorno
troca código e verificador --------------------> confere desafio
recebe tokens <--------------------------------- emite
```

O verificador é aleatório e fica com o cliente. O desafio deriva dele e acompanha a autorização. Na troca, o provedor confere se o verificador corresponde ao desafio. `state` vincula a resposta à solicitação iniciada. `nonce` liga a identificação devolvida àquela jornada. A biblioteca mantém separadas essas verificações. Consulte as [práticas atuais de segurança do OAuth](https://www.rfc-editor.org/rfc/rfc9700.html).

**Arquivo `browser/login.mjs`**

```js
import * as oidc from 'openid-client'
import { chromium } from 'playwright-core'
import { createHash, X509Certificate } from 'node:crypto'
import { readFileSync } from 'node:fs'

const redirect = 'http://127.0.0.1:7541/volta'
const issuer = new URL('https://issuer:8443/realms/arquivo')
const cert = new X509Certificate(readFileSync('/exchange/issuer.crt'))
const key = cert.publicKey.export({ type: 'spki', format: 'der' })
const pin = createHash('sha256').update(key).digest('base64')

export function launch() {
  return chromium.launch({ executablePath: '/usr/bin/chromium',
    args: ['--ignore-certificate-errors-spki-list=' + pin] })
}

export async function login(browser, name) {
  const config = await oidc.discovery(issuer, 'balcao', {
    token_endpoint_auth_method: 'none'
  }, oidc.None())
  const verifier = oidc.randomPKCECodeVerifier()
  const state = oidc.randomState()
  const nonce = oidc.randomNonce()
  const url = oidc.buildAuthorizationUrl(config, {
    response_type: 'code', redirect_uri: redirect,
    scope: 'openid arquivo.ler arquivo.editar', state, nonce,
    code_challenge_method: 'S256',
    code_challenge: await oidc.calculatePKCECodeChallenge(verifier)
  })
  const page = await browser.newPage()
  page.setDefaultTimeout(12000)
  try {
    await page.route(redirect + '?*', route => route.fulfill({ body: 'Recebido' }))
    await page.goto(url.href)
    await page.locator('#username').fill(name)
    await page.locator('#password').fill(readFileSync('/exchange/' + name, 'utf8'))
    await page.locator('#kc-login').click()
    await page.waitForURL(redirect + '?*')
    const tokens = await oidc.authorizationCodeGrant(config, new URL(page.url()), {
      pkceCodeVerifier: verifier, expectedState: state, expectedNonce: nonce,
      idTokenExpected: true
    })
    if (!tokens.claims()?.sub || !tokens.access_token) throw new Error()
    return { access: tokens.access_token, identity: tokens.id_token }
  } finally {
    await page.close()
  }
}
```

O programa usa [openid-client](https://github.com/panva/openid-client) para descoberta, troca e validação da resposta. O Chromium recebe uma exceção local limitada à impressão da chave pública do certificado temporário do emissor. O cliente Node usa a lista de confiança montada para o teste. Não desabilite globalmente a verificação TLS.

O Playwright representa uma pessoa digitando no site do Keycloak. Um programa distribuído abre o navegador e deixa a pessoa interagir diretamente com o provedor. Aqui a automação captura o retorno em loopback com uma rota do navegador. Não iniciamos um servidor de callback em uma porta do computador. Para uma aplicação nativa, consulte as regras de [redirecionamento local da RFC 8252](https://www.rfc-editor.org/rfc/rfc8252.html).

## Faça o teste que uma demonstração feliz costuma omitir

**Arquivo `browser/matrix.mjs`**

```js
import assert from 'node:assert/strict'
import { launch, login } from './login.mjs'

let step = 'abrir navegador'
async function request(token, path, expected, data) {
  const r = await fetch('https://api:8443/api/documentos' + path, {
    method: data ? 'POST' : 'GET',
    headers: { Authorization: 'Bearer ' + token, 'Content-Type': 'application/json' },
    body: data ? JSON.stringify(data) : undefined,
    redirect: 'error', signal: AbortSignal.timeout(8000)
  })
  if (r.status !== expected) {
    console.error('Status esperado', expected, 'recebido', r.status)
    throw new Error()
  }
  if (expected === 200) return await r.json()
  assert.equal(await r.text(), '')
}

let browser
try {
  browser = await launch()
  const access = {}
  const school = { id: 1, title: 'Ata da escola' }
  const shop = { id: 2, title: 'Folha da oficina' }
  for (const [name, rows] of Object.entries({
    ana: [school], leo: [], rui: [school], bia: [shop]
  })) {
    step = 'entrada de ' + name
    const { access: token, identity } = await login(browser, name)
    access[name] = token
    step = 'destinatário de ' + name
    await request(identity, '', 401)
    step = 'visibilidade de ' + name
    for (const path of ['', '/exportar'])
      assert.deepEqual(await request(token, path, 200), rows)
    for (const doc of [school, shop]) {
      if (rows.includes(doc)) assert.deepEqual(await request(token, '/' + doc.id, 200), doc)
      else await request(token, '/' + doc.id, 404)
    }
    console.log('OK — lista, leitura e exportação de', name)
  }
  const edit = '/1/titulo'
  const share = '/1/convite'
  step = 'fronteira entre organizações'
  await request(access.bia, edit, 404, { title: 'Indevido' })
  assert.deepEqual(await request(access.ana, '/1', 200), school)
  step = 'convite'
  await request(access.ana, share, 204, { guest: 'leo' })
  step = 'formulário incompleto'
  await request(access.ana, share, 400, {})
  step = 'leitura com convite'
  assert.deepEqual(await request(access.leo, '', 200), [school])
  assert.deepEqual(await request(access.leo, '/1', 200), school)
  assert.deepEqual(await request(access.leo, '/exportar', 200), [])
  step = 'edição com convite'
  await request(access.leo, edit, 204, { title: 'Revisada' })
  assert.deepEqual(await request(access.ana, '/1', 200), { id: 1, title: 'Revisada' })
  assert.deepEqual(await request(access.leo, '/1', 200), { id: 1, title: 'Revisada' })
  step = 'revogação'
  await request(access.rui, share, 204, { guest: null })
  assert.deepEqual(await request(access.ana, '/1', 200), { id: 1, title: 'Revisada' })
  step = 'tentativa tardia'
  await request(access.leo, edit, 404, { title: 'Tardia' })
  await request(access.leo, '/1', 404)
  assert.deepEqual(await request(access.leo, '', 200), [])
  assert.deepEqual(await request(access.ana, '/1', 200), { id: 1, title: 'Revisada' })
  console.log('OK — concessão e revogação com o mesmo token')
} catch (error) {
  console.error('Falha na etapa', step, error.name, error.code ?? '')
  process.exitCode = 1
} finally {
  await browser?.close()
}
```

A primeira experiência com cada pessoa apresenta de propósito o ID token à API do laboratório. A resposta esperada é 401. Em seguida enviamos apenas o access token. O leitor já conhece os documentos esperados e pode julgar a coleção inteira. As quatro entradas usam contextos de navegador separados para impedir que a sessão do provedor identifique a pessoa anterior.

Depois que Ana concede o convite, envie `{}`. O pedido incompleto deve receber `400` e Leo ainda consegue ler. Mais tarde, Rui manda `{"guest":null}`. Agora há uma decisão explícita de retirar o acesso. Nas três leituras feitas por Ana, confira o título após a edição, após a revogação e após a tentativa tardia. O título deve continuar como `Revisada` nas três leituras. Se a edição recusada de Leo alterasse a ata mesmo devolvendo 404, qual dessas leituras revelaria o erro? Anote o valor de `step` que apareceria no diagnóstico e explique por que conferir só o status da gravação deixaria esse erro passar.

Na última parte, o cliente de Leo não pede outro token. O convite chega, a edição funciona e a retirada passa a valer para o próximo pedido. A identidade permaneceu a mesma. A decisão que mudou dependia do registro consultado no banco.

## Dê uma máquina ao navegador

**Arquivo `browser/Dockerfile`**

```dockerfile
FROM node:26-alpine
WORKDIR /lab
RUN apk add --no-cache chromium && npm install --no-audit --no-fund \
    openid-client@6.9.1 playwright-core@1.66.0
COPY *.mjs .
USER node
CMD ["node", "matrix.mjs"]
```

**Em `compose.id.yaml`, substitua**

```yaml
    volumes:
      - authority:/authority
    command: ["bash", "/proof/provider.sh"]
  issuer:
```

**Por**

```yaml
    volumes:
      - authority:/authority
      - desk:/desk
    command: ["bash", "/proof/provider.sh"]
  issuer:
```

**Em `compose.id.yaml`, substitua**

```yaml
    environment:
      SSL_CERT_FILE: /private/issuer.crt
volumes:
  authority:
```

**Por**

```yaml
    environment:
      SSL_CERT_FILE: /private/issuer.crt
  browser:
    build: ./browser
    user: "1654:1654"
    environment:
      HOME: /tmp
      NODE_EXTRA_CA_CERTS: /exchange/trust.pem
    volumes:
      - desk:/exchange:ro
volumes:
  authority:
  desk:
```

A imagem inclui o Chromium e as bibliotecas de cliente. A primeira construção é maior que a da API. Aplique o arquivo adicional com `-f` na mesma ordem da prova anterior. A última linha executa as quatro jornadas depois do relatório de serviço.

```bash
# Máquina
(
  set -eu
  id=$(docker run --rm --network none --entrypoint cat mcr.microsoft.com/dotnet/sdk:10.0.405 /proc/sys/kernel/random/uuid)
  project="arquivo-pessoas-${id:?}"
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
  dc build init api client browser
  dc run --rm -T init
  dc up -d issuer api
  dc run --rm -T client bash /proof/service.sh
  dc run --rm -T browser
)
```

**Em `scripts/federation.sh`, substitua**

```bash
dc build init api client
dc run --rm -T init
dc up -d issuer api
dc run --rm -T client bash /proof/service.sh
```

**Por**

```bash
dc build init api client browser
dc run --rm -T init
dc up -d issuer api
dc run --rm -T client bash /proof/service.sh
dc run --rm -T browser
```

**Em `m`, substitua**

```bash
  run                 Iniciar a API na porta interna 5509
  cluster             Testar a sessão em três servidores HTTPS
  federation          Testar o provedor local de identidade
HELP
        ;;
```

**Por**

```bash
  run                 Iniciar a API na porta interna 5509
  cluster             Testar a sessão em três servidores HTTPS
  federation          Testar serviço e pessoas com Keycloak
HELP
        ;;
```

```bash
# Máquina, alternativa para repetir a matriz
./m federation
```

## Exercício · O token continua válido

Depois da revogação, qual resposta você espera para a leitura da ata com a credencial de Leo? E para a consulta da sua lista?

**Resposta comentada.** O documento individual fica oculto com 404. A lista retorna 200 e nenhuma linha. Um 401 indicaria um problema anterior à decisão sobre o documento. A prova cobre a retirada do convite no Arquivo. Desabilitar uma conta no emissor e exigir invalidação imediata de todos os tokens já emitidos seria outro requisito.

**A seguir** · [Uma resposta que podemos investigar](12%20-%20Uma%20resposta%20que%20podemos%20investigar.md)
