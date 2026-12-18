# 4. Do navegador ao Node e à API

A jarra aparece no HTML mesmo com JavaScript desativado. Ao clicar em Adicionar, há uma requisição que você não viu na primeira carga. Abra `web/src/routes/index.tsx` e procure as duas chamadas a `fetch`. Quem faz cada uma? Uma resposta errada pode funcionar em desenvolvimento e falhar assim que o Node ganha seu próprio contêiner.

## Siga a jarra por dois caminhos

```mermaid
sequenceDiagram
  participant N as Navegador
  participant P as Caddy
  participant W as Node
  participant A as API
  participant D as Banco
  N->>P: GET /
  P->>W: GET /
  W->>A: GET /api/itens
  A->>D: SELECT
  D-->>A: Jarra azul
  A-->>W: JSON
  W-->>P: HTML com a jarra
  P-->>N: HTML
  N->>P: POST /api/itens
  P->>A: POST /api/itens
  A->>D: INSERT
  A-->>N: 201 via Caddy
```

O Caddy é um proxy reverso. Recebe a conexão em nome do site e escolhe um servidor de destino, o *upstream*. No primeiro caminho o TanStack Start chama o `loader` da rota. A função criada por `createServerFn` executa no Node. Sua URL é `http://api-catalogo:8080/api/itens` no servidor. O endereço vem de `API_INTERNA` e a resposta inclui `app`. Mesmo uma resposta HTTP 200 é descartada se vier do app errado. O Node produz HTML com os dados. Essa renderização no servidor é SSR, *server-side rendering*.

No segundo caminho o JavaScript já ligou o formulário aos controles da página, processo chamado hidratação. `fetch('/api/itens')` usa a mesma origem da página, isto é, o mesmo protocolo, nome e porta. O navegador nem conhece o DNS interno do Docker. O Caddy encaminha a escrita diretamente para a API. Um 201 confirma a criação e a página recarrega. Se a conexão cair depois do commit, a peça pode existir sem que o navegador tenha recebido o 201. Consulte antes de reenviar. Uma garantia mais forte exigiria projetar uma chave de idempotência e armazenar o resultado da operação.

```bash
# A, bancada ativa do capítulo 3
docker run --rm --network container:patio-estudo-db \
  -v "$PWD/.estado/estudo/login:/login:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -fsS --netrc-file /login http://127.0.0.1:18082/ | grep -o 'Jarra azul'
```

O cliente descartável entra no espaço de rede do laboratório. `--netrc-file` lê as credenciais do arquivo montado somente para leitura. `-f` acusa falha HTTP, `-sS` dispensa a barra de progresso e mantém o erro. O curl não executa JavaScript. Encontrar a peça nesse corpo é uma evidência de SSR. A inspeção do elemento já montado no navegador não distingue as duas formas de carregar.

## A ordem é parte da política de acesso

Localize em `infra/Caddyfile` este trecho do bloco reutilizável. Os argumentos 0 e 1 são a API e a web de cada site. O bloco `route` preserva a sequência escrita.

```caddyfile
@publico path /api/viva /api/pronta
@api path /api /api/*
route {
    handle @publico {
        reverse_proxy {args[0]}
    }
    import /run/secrets/acesso
    handle @api {
        reverse_proxy {args[0]}
    }
    handle {
        reverse_proxy {args[1]}
    }
}
```

As duas sondas exatas são públicas. A primeira confirma que a API responde. A segunda consulta a tabela e informa aplicação, revisão e esquema. Para o restante o arquivo importado define `basic_auth`. A conta web `operador` é uma credencial de estudo compartilhada pelos dois sites. HTTP Basic transmite uma representação reversível da credencial em cada requisição. Use TLS em tráfego de verdade. Para usuários reais, projete contas individuais, autorização por operação, proteção contra requisições forjadas e limites de abuso. A barreira da oficina só atende ao exercício privado com dados sintéticos.

O caminho `/api` ou qualquer descendente entra na API com o prefixo intacto. `handle_path` removeria um prefixo e quebraria os mapeamentos atuais. `/apicultura` vai para Node. `/metricas` também não chega à API por esse caminho. Falhar com 404 em `/api/inexistente` é uma prova importante. Um fallback de frontend que sempre devolve HTML com código 200 esconderia o erro.

```bash
# A, sem autenticação, procure 401 na primeira resposta e 200 na segunda
docker run --rm --network container:patio-estudo-db mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -si http://127.0.0.1:18081/ http://127.0.0.1:18081/api/pronta
# A, use o arquivo de login, espere 404
docker run --rm --network container:patio-estudo-db \
  -v "$PWD/.estado/estudo/login:/login:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -si --netrc-file /login http://127.0.0.1:18081/api/inexistente
```

## Como o HTTPS atravessa um salto HTTP

Em um acesso público o TLS termina no Caddy. Ele apresenta um certificado e prova possuir a chave correspondente. A conexão seguinte até Kestrel, o servidor HTTP do ASP.NET Core, usa HTTP privado. Se a aplicação acreditar que o navegador chegou por HTTP, uma regra que exija HTTPS poderá mandar o navegador de volta à mesma URL indefinidamente.

O proxy encaminha `X-Forwarded-Proto` e `X-Forwarded-For` com o esquema original e a origem. Em `api/Program.cs`, `UseForwardedHeaders` roda antes de observar a requisição. `ForwardLimit = 1` aceita um salto e `KnownProxies` acrescenta o IP esperado da frente, além do loopback padrão. Confiar em qualquer origem permitiria que um cliente inventasse o próprio endereço. Uma chamada direta do Node permanece interna. O Pátio deixa o redirecionamento público no Caddy. Não acrescente outro proxy, por exemplo uma CDN, sem reavaliar a cadeia de confiança.

## Prepare os nomes agora, ative a entrada no capítulo 6

Na zona autoritativa do domínio crie um registro A por nome apontando para o IPv4 público da máquina. Para IPv6 só acrescente AAAA se a rota e os filtros estiverem testados até o serviço. Um AAAA esquecido explica por que um celular falha enquanto outro computador funciona. O TTL é o tempo pelo qual uma resposta pode permanecer em cache. Reduza-o antes de uma troca planejada e espere o TTL anterior expirar. Se houver NAT entre a internet e o servidor, é preciso um encaminhamento autorizado para 80 e 443 ou uma arquitetura de entrada diferente. Não configure NAT público para a VM de estudo.

Com um domínio real em `.env`, Caddy solicita automaticamente o certificado. ACME é o protocolo pelo qual a autoridade certificadora pede prova de controle do nome. O desafio HTTP-01 exige acesso pela porta 80, o TLS-ALPN-01 pela 443 TCP. DNS-01 usa um registro TXT e exigiria outra configuração e privilégios na zona. Não é necessário aqui. O volume `certificados` guarda estado e chaves privadas em `/data`. Mantenha a persistência, relógio, DNS e entrada funcionando para a renovação automática. Não entre em um ciclo de destruir o volume e pedir certificados novos.

Na VM privada use `TAREFAS=http://tarefas.test` e `CATALOGO=http://catalogo.test` em `.env`, somente em rede de ensaio fechada, com credenciais descartáveis. O prefixo HTTP explícito evita emissão pública. Depois da ativação, consulte em R `curl -i -H 'Host: tarefas.test' http://127.0.0.1/api/pronta`. A resposta deve indicar `http`. Com isso você exercita a seleção por nome sem trocar o DNS do computador.

## Folha de diagnóstico após a ativação

```bash
# C, computador externo autorizado, substitua os valores por nomes e IP seus
read -rp 'Nome completo do site: ' SITE
read -rp 'IPv4 do servidor: ' IPV4
getent ahosts "$SITE"
curl -4 -i "http://$SITE/api/pronta"
curl -4 -i "https://$SITE/api/pronta"
curl -i --resolve "$SITE:443:$IPV4" "https://$SITE/api/pronta"
curl -6 -i "https://$SITE/api/pronta"
openssl s_client -connect "$SITE:443" -servername "$SITE" -verify_return_error </dev/null |
  openssl x509 -noout -dates -issuer -subject
```

Use `-6` apenas com AAAA e cliente IPv6. `--resolve` fixa o IP para essa chamada preservando nome TLS e host HTTP. Se só ela funciona, compare os registros com a resolução local. Se há vários 3xx, examine `Location` sem seguir a cadeia e confira `esquema` na resposta pública da API. Se recebe 502, o proxy respondeu e não obteve uma resposta adequada do destino. Confira o nome e a porta a partir da rede de origem. Reverta o último endereço errado. Mudar o registro DNS não conserta uma API escutando na porta errada.

```bash
# C, somente no próprio servidor, uma porta prevista por vez
for p in 22 80 443 3000 5432 8080 9090 9100; do
  if timeout 3 bash -c 'exec 3<>"/dev/tcp/$1/$2"' _ "$SITE" "$p"; then echo "$p abriu"; else echo "$p sem conexão"; fi
done
```

Repita com `SITE` definido como cada endereço literal. De fora da origem administrativa espere só 80 e 443 TCP. Falta de resposta pode ser filtro ou rota. Compare com `sudo ss -lntup` em B e `docker ps` em R. Essa prova TCP nada conclui sobre UDP 443. Confira separadamente com cliente HTTP/3 compatível se habilitar o protocolo.

## Fontes e versões

Consulta em 18/12/2026. Caddy 2.11.9, ASP.NET Core 10, Node 26.14.0 e Solid Start 1.170.1. [HTTPS automático](https://caddyserver.com/docs/automatic-https), [proxy reverso](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy), [handle](https://caddyserver.com/docs/caddyfile/directives/handle), [Basic](https://caddyserver.com/docs/caddyfile/directives/basic_auth), [cabeçalhos no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0), [funções de servidor](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions), [desafios ACME](https://letsencrypt.org/docs/challenge-types/) e [publicação de portas](https://docs.docker.com/engine/network/port-publishing/). HTTPS público e testes externos dependem do seu domínio.

## Sua vez

Preveja o que aparece se o Node estiver parado enquanto a API responde. Na bancada compare a página, a sonda e a rota inexistente sem desligar serviços. Escreva qual chamada teria de quebrar para impedir apenas a primeira leitura.

### Depois da tentativa

Uma falha entre Node e API pode derrubar o HTML mesmo com a sonda pública saudável. Uma falha entre proxy e Node pode dar 502 só em `/`. A evidência mínima separa status de entrada, corpo da API e HTML com a peça. Use esse trio no plantão.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
