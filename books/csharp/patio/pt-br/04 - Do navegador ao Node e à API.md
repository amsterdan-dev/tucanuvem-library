# 4. Do navegador ao Node e à API

A jarra aparece no HTML mesmo com JavaScript desativado. Ao clicar em Adicionar, há uma requisição que você não viu na primeira carga. Abra `web/src/routes/index.tsx` e procure as duas chamadas a `fetch`. Quem faz cada uma? Uma resposta errada pode funcionar em desenvolvimento e falhar assim que o Node ganha seu próprio contêiner.

## Por que instalar mais um programa na frente dos dois sites?

O servidor tem um IPv4. Os clientes querem digitar `https://tarefas.example.org` e `https://catalogo.example.org`, sem decorar portas. O DNS aponta os dois nomes para a mesma máquina. Você inicia o primeiro site em TCP 443. O segundo tenta escutar no mesmo endereço e porta e recebe “endereço já em uso”. Como poderia o sistema escolher o segundo site se ainda nem leu o nome?

Uma saída é dar uma porta diferente a cada serviço. Isso pode bastar numa rede de desenvolvimento. Para esta oficina seriam URLs diferentes, mais entradas no firewall e a obrigação de acertar certificados e autenticação em cada processo público. A próxima atualização do Node também interromperia a entrada daquele site. Outra saída é manter um único programa atendendo a porta comum e deixar que ele faça uma **segunda conexão**, privada, com quem resolve cada pedido.

Esse programa age em nome dos servidores. Daí o nome **proxy reverso**. Um proxy de saída de uma empresa, por sua vez, faz requisições em nome dos clientes. O mesmo software pode ter vários papéis. Quando devolve um arquivo que tem em disco, atua como servidor web. Quando encaminha a uma API, atua como proxy. Quando escolhe entre três cópias equivalentes dessa API, atua também como balanceador. Hoje temos uma só cópia de cada serviço.

### A viagem de uma consulta em câmera lenta

Use estes nomes de exemplo só para raciocinar. Imagine um navegador novo, sem conexão em cache, enviando `GET https://catalogo.example.org/api/itens?lote=7` por HTTP/1.1 sobre TLS.

1. **Encontrar um endereço.** O navegador consulta o nome, sem o caminho nem a pergunta sobre o lote. DNS responde com endereço IPv4 ou IPv6. Dois nomes podem receber a mesma resposta. O DNS ainda não escolheu uma aplicação.
2. **Alcançar a porta.** O cliente tenta abrir TCP 443 nesse endereço. Nesse momento filtros de rede podem impedir a conexão. Ainda não existe um código HTTP para procurar nos registros da API.
3. **Conferir a identidade.** Na negociação TLS o cliente normalmente indica o nome desejado pelo campo SNI. A frente pode escolher um certificado que cobre aquele nome e provar que detém a chave. O cliente confere nome, período de validade e cadeia até uma autoridade em que confia. Um certificado válido para Tarefas sozinho não serve para Catálogo.
4. **Ler a intenção.** Dentro do canal protegido chega o pedido com `Host: catalogo.example.org`. É agora que a frente consegue ler método, caminho e consulta. Em HTTP/2 a autoridade costuma vir em `:authority`. Neste projeto, o nome seleciona a família Catálogo e o caminho seleciona a API. O número do lote segue com o pedido.
5. **Fazer a segunda conexão.** O proxy resolve `api-catalogo` na rede Docker e envia `/api/itens?lote=7` para a porta 8080. A resposta volta pelo proxy. O navegador nunca abriu uma conexão com 8080. O parâmetro aqui é um marcador para seguir o caminho, sem presumir que a aplicação filtre por lote.

Tente agora substituir apenas o nome da URL pelo IP e passar `Host` à mão. A verificação do certificado pode falhar **antes** de esse cabeçalho ser enviado. Por isso vamos usar `curl --resolve` para controlar o endereço e manter o nome na URL. É um exemplo de como o momento em que uma informação fica disponível limita o que ela pode resolver.

### Caddy, NGINX ou nenhum dos dois?

| Se a situação fosse esta | O que eu avaliaria | Que trabalho fica comigo |
| --- | --- | --- |
| Um único serviço HTTP em rede controlada | Kestrel direto | Entrada, limites, certificados quando necessários e rotação pelos recursos do host ou da plataforma |
| Dois nomes conhecidos e uma pessoa cuidando da VPS | Caddy, nossa escolha | Nomes, roteamento, proteção das rotas, dados permanentes do emissor e alerta para falha de renovação |
| A equipe já opera NGINX e possui uma rotina testada de certificados | NGINX | Integrar essa rotina à configuração e à recarga, conferir caminhos e cabeçalhos |
| Serviços aparecem e desaparecem frequentemente | Traefik com descoberta | Restringir quem anuncia rotas e o acesso do provedor à API do Docker |
| Várias réplicas precisam entrar e sair de serviço sem interromper a fila de pedidos | HAProxy, como em Travessa | Definir testes de saúde, tempos de espera e como retirar réplicas |
| A equipe prefere delegar a entrada a um serviço gerenciado | Balanceador da plataforma | Custo, restrição de acesso à origem e identidade do salto anterior |

As opções se sobrepõem. Aqui a decisão foi reduzir a quantidade de rotinas independentes que precisam funcionar durante a madrugada. Com nomes estáveis, a configuração explícita cabe em um arquivo. O [HTTPS automático do Caddy](https://caddyserver.com/docs/automatic-https) reúne solicitação, renovação e redirecionamento. Para as duas aplicações isso dispensa entregar a um componente de descoberta a capacidade de consultar o motor. Em uma frota dinâmica o custo de editar o arquivo a cada alteração poderia inverter a decisão. Veja o [provedor Docker do Traefik](https://doc.traefik.io/traefik/reference/install-configuration/providers/docker/).

## Siga a jarra por dois caminhos

![A página pede o catálogo à API via Node. Para cadastrar, o navegador envia o pedido ao Caddy e a API grava no banco.](imagens/desenho-04.png)

O Caddy é um proxy reverso. Recebe a conexão em nome do site e escolhe um servidor de destino, o *upstream*. No primeiro caminho o TanStack Start chama o `loader` da rota. A função criada por `createServerFn` executa no Node. Sua URL é `http://api-catalogo:8080/api/itens` no servidor. O endereço vem de `API_INTERNA` e a resposta inclui `app`. Mesmo uma resposta HTTP 200 é descartada se vier do app errado. O Node produz HTML com os dados. Essa renderização no servidor é SSR, *server-side rendering*.

No segundo caminho o JavaScript já ligou o formulário aos controles da página, processo chamado hidratação. `fetch('/api/itens')` usa a mesma origem da página, isto é, o mesmo protocolo, nome e porta. O navegador nem conhece o DNS interno do Docker. O Caddy encaminha a escrita diretamente para a API. Um 201 confirma a criação e a página recarrega. Se a conexão cair depois do commit, a peça pode existir sem que o navegador tenha recebido o 201. Consulte antes de reenviar. Uma garantia mais forte exigiria projetar uma chave de idempotência e armazenar o resultado da operação.

```bash
# A, bancada ativa do capítulo 3
docker run --rm --network container:"patio-${PATIO_LAB:?}-db" \
  -v "$PWD/.estado/${PATIO_LAB:?}/login:/login:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -fsS --netrc-file /login http://127.0.0.1:18082/ | \
    sed -E 's/<!--[^>]*-->//g' | grep -Eo '<li [^>]*data-item="1"[^>]*><strong[^>]*>Jarra azul</strong>'
```

O cliente descartável entra no espaço de rede do laboratório. `--netrc-file` lê as credenciais do arquivo montado somente para leitura. `-f` acusa falha HTTP, `-sS` dispensa a barra de progresso e mantém o erro. O curl não executa JavaScript. O nome também pode aparecer nos dados de um script com a lista vazia. Na bancada inicial procure o `li` com `data-item="1"` e o nome em `strong`. O filtro remove os comentários da hidratação e procura a marcação que este projeto produz. Esse trecho presente no HTML recebido é evidência de SSR. Se já gravou mais de 100 peças, confira antes se a jarra ainda está entre as exibidas. A inspeção do elemento já montado no navegador não distingue as duas formas de carregar.

Para conferir o formulário, você pode antecipar só o bloco do Chromium no [primeiro plantão](10%20-%20Plant%C3%A3o%20de%20s%C3%A1bado.md). Pare antes do diagnóstico ou da injeção da pane. Procure o 201, uma ocorrência visível após a recarga e uma ocorrência na API de cada módulo. Essa escolha acrescenta um item a cada lista. Anote os totais antes dos próximos exercícios.

## Leia o primeiro Caddyfile de dentro para fora

Comece com uma hipótese incompleta. Um nome e um único destino. Em A peça ao Caddy para **validar** a configuração abaixo. O comando termina sem subir um site nem reservar portas. Não substitua o arquivo do projeto por este exemplo sem autenticação.

```bash
docker run --rm -i --network none caddy:2.11.9-alpine \
  caddy validate --config - --adapter caddyfile <<'CADDY'
http://catalogo.test:9080 {
    reverse_proxy web-catalogo:3000
}
CADDY
```

`-i` mantém a entrada disponível. O traço depois de `--config` pede leitura dali e o adaptador interpreta o formato Caddyfile. A primeira linha diz “quando este servidor receber HTTP para o nome Catálogo na porta 9080”. A linha interna diz “entregue esse pedido ao serviço web na porta 3000”. O nome à esquerda pertence ao cliente. O nome à direita pertence à rede de quem encaminha.

O programa pode anunciar `Valid configuration` mesmo com a rede desligada. Acabamos de provar que uma configuração aceita pode apontar para um destino que não existe nesse ambiente. Além disso, o formulário enviaria `/api/itens` ao Node. Falta separar dois caminhos.

Abra o fim de `infra/Caddyfile`. O Catálogo utiliza a seguinte chamada.

```caddyfile
{$CATALOGO} {
    import patio {$API_B:api-catalogo:8080} {$WEB_B:web-catalogo:3000}
}
```

`{$CATALOGO}` recebe o nome entregue ao processo pelo Compose. `patio` entre parênteses no início do arquivo define um trecho que podemos reutilizar. O `import` insere o trecho ali. Se `API_B` não estiver definida, o primeiro argumento vale `api-catalogo:8080`. Se `WEB_B` não estiver definida, o segundo vale `web-catalogo:3000`. O primeiro vira `{args[0]}` e o segundo `{args[1]}`. Na bancada podemos trocar endereços sem trocar a regra de acesso. A mesma regra serve às Tarefas com outros dois argumentos.

A primeira experiência usava `http://` de propósito. No nome público sem esse prefixo o Caddy pode cuidar do HTTPS. A decisão de como chegar à rede interna continua separada da escolha do certificado. Para revisar o arquivo, substitua mentalmente os argumentos do Catálogo e siga uma requisição à página, uma à lista e uma à sonda pelo bloco abaixo.

## A ordem é parte da política de acesso

Localize em `infra/Caddyfile` este trecho do bloco reutilizável. Os argumentos 0 e 1 são a API e a web de cada site. O bloco `route` preserva a sequência escrita.

```caddyfile
@publico path /api/viva /api/pronta
@api path /api /api/*
route {
    handle @publico {
        reverse_proxy {args[0]} {
            header_up -Authorization
        }
    }
    import /run/secrets/acesso
    handle @api {
        reverse_proxy {args[0]} {
            header_up -Authorization
        }
    }
    handle {
        reverse_proxy {args[1]} {
            header_up -Authorization
        }
    }
}
```

As duas sondas exatas são públicas. A primeira confirma que a API responde. A segunda consulta a tabela e informa aplicação, revisão e esquema. Para o restante o arquivo importado define `basic_auth`. A conta web `operador` é uma credencial de estudo compartilhada pelos dois sites. HTTP Basic transmite uma representação reversível da credencial em cada requisição. Use TLS em tráfego de verdade. Para usuários reais, projete contas individuais, autorização por operação, proteção contra requisições forjadas e limites de abuso. A barreira da oficina só atende ao exercício privado com dados sintéticos.

O caminho `/api` ou qualquer descendente entra na API com o prefixo intacto. `handle_path` removeria um prefixo e quebraria os mapeamentos atuais. `/apicultura` vai para Node. `/metricas` também não chega à API por esse caminho. Falhar com 404 em `/api/inexistente` é uma prova importante. Um fallback de frontend que sempre devolve HTML com código 200 esconderia o erro.

```bash
# A, sem autenticação, procure 401 na primeira resposta e 200 na segunda
docker run --rm --network container:"patio-${PATIO_LAB:?}-db" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -si http://127.0.0.1:18081/ http://127.0.0.1:18081/api/pronta
# A, use o arquivo de login, espere 404
docker run --rm --network container:"patio-${PATIO_LAB:?}-db" \
  -v "$PWD/.estado/${PATIO_LAB:?}/login:/login:ro" mcr.microsoft.com/dotnet/sdk:10.0.405 \
  curl -si --netrc-file /login http://127.0.0.1:18081/api/inexistente
```

### Onde a senha termina

Pense na diferença entre “deixe esta pessoa entrar” e “entregue a senha dela a todos os programas pelos quais passar”. A verificação de Basic acontece na frente. Por padrão, ao encaminhar um pedido, muitos cabeçalhos de entrada seguem junto. No ensaio deste projeto o serviço interno recebia `Authorization` mesmo sem usá-lo. Um registro de diagnóstico mal configurado ali poderia guardar a credencial dos dois sites.

Leia `header_up -Authorization` de dentro para fora. `up` modifica a requisição que vai **para o destino**. O sinal de menos retira o campo dessa cópia. A frente ainda pode verificá-lo. Repetimos a regra nas sondas porque um navegador já autenticado pode mandar a credencial mesmo quando o servidor não a exige. Um cabeçalho na resposta ao navegador não resolveria esse vazamento. Se amanhã a API passar a validar um token Bearer enviado nesse campo, teremos de redesenhar a autenticação dessa rota. Remover o token impediria a própria verificação.

## Duas portas, uma barra, dois resultados

Antes de executar, faça uma aposta. Um cliente pede `/api/itens?lote=7`. O servidor interno reconhece `/api/itens`. Em qual dos dois casos abaixo a consulta chega ao caminho certo? As duas regras vêm de `laboratorio/nginx.conf`, em servidores locais diferentes.

```nginx
# 18090
location /api/ {
    proxy_set_header Authorization "";
    proxy_pass http://127.0.0.1:8082;
}
# 18091
location /api/ {
    proxy_set_header Authorization "";
    proxy_pass http://127.0.0.1:8082/;
}
```

```bash
# A, pasta do projeto, independente da bancada em andamento
bash laboratorio/fronteira
```

Abra `laboratorio/fronteira` ao lado de `laboratorio/confrontar`. O primeiro cria quatro destinos minúsculos em Node, dois sites com Caddy e duas portas locais com NGINX. Todos dividem a mesma rede sem saída, isolada do host. Os destinos de teste identificam o que receberam e jamais devolvem o valor de uma credencial. O Caddy lê **o mesmo arquivo** da implantação, com nomes de teste, endereços internos substituídos e uma autoridade temporária. Só o cliente descartável confia nela. A chave privada da autoridade não sai do contêiner. O NGINX atende em HTTP interno apenas para isolar o efeito de `proxy_pass`. Esses dois trechos não constituem uma configuração pública segura.

O segundo arquivo faz as tentativas. A função `curl_local` usa `--resolve catalogo.test:9443:127.0.0.1` para dirigir a conexão e `--cacert /ca.crt` para confiar na autoridade do ensaio. `--netrc-file /cliente` fornece a credencial descartável quando solicitada. A primeira tentativa negativa usa o IP na URL e pode falhar na negociação ou na validação. A segunda, com nome certo e sem senha, deve chegar a HTTP 401. Descobrimos em duas tentativas a diferença entre servidor não identificado e cliente não autenticado.

Agora leia a saída na ordem **destino, caminho, esquema informado pela frente, presença da credencial, status**.

```text
api-catalogo /api/itens?lote=7 https ausente 200
web-catalogo /apicultura https ausente 200
api-tarefas /api/pronta https ausente 200
api-catalogo /api/pronta https ausente 200
api-catalogo /api/itens?lote=7 - ausente 200
api-catalogo /itens?lote=7 - ausente 404
```

Na penúltima linha o NGINX da porta 18090 recebeu uma instrução sem URI depois do endereço. Neste caso simples passa o caminho completo. Na última, o da porta 18091 recebeu uma URI, `/`. Ele substitui o trecho correspondente a `location /api/` por `/`. A consulta continua lá, mas o destino conhece `/api/itens` e recebeu `/itens`. O 404 foi produzido por um servidor **alcançável**. Abrir o firewall ou reiniciar o banco não devolveria o prefixo.

Se o serviço tivesse sido escrito para atender `/itens`, essa última regra resolveria o problema. No Caddy, a escolha correspondente para retirar o prefixo seria [`handle_path`](https://caddyserver.com/docs/caddyfile/directives/handle_path). Antes de alterar o proxy escreva o caminho prometido ao navegador e aquele que o servidor realmente trata. Consulte [`proxy_pass` do NGINX](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_pass) e [`reverse_proxy` do Caddy](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy).

Para repetir em `caderno/m`, adicione `fronteira) exec bash laboratorio/fronteira "$@" ;;` antes da opção desconhecida e inclua `fronteira` na ajuda. O atalho pronto é `./m fronteira`. Repita depois de editar as regras em uma cópia de estudo. Interprete também o terceiro resultado. O cliente tentou declarar `X-Forwarded-Proto: http` para Tarefas. O que o destino recebeu foi `https`. Vamos entender por que importa durante a próxima conexão.

## Como o HTTPS atravessa um salto HTTP

Em um acesso público o TLS termina no Caddy. Ele apresenta um certificado e prova possuir a chave correspondente. A conexão seguinte até Kestrel, o servidor HTTP do ASP.NET Core, usa HTTP privado. Se a aplicação acreditar que o navegador chegou por HTTP, uma regra que exija HTTPS poderá mandar o navegador de volta à mesma URL indefinidamente.

O proxy encaminha `X-Forwarded-Proto` e `X-Forwarded-For` com o esquema original e a origem. Em `api/Program.cs`, `UseForwardedHeaders` roda antes de observar a requisição. `ForwardLimit = 1` aceita um salto e `KnownProxies` acrescenta o IP esperado da frente, além do loopback padrão. Confiar em qualquer origem permitiria que um cliente inventasse o próprio endereço. Uma chamada direta do Node permanece interna. O Pátio deixa o redirecionamento público no Caddy. Não acrescente outro proxy, por exemplo uma CDN, sem reavaliar a cadeia de confiança.

## Prepare os nomes agora, ative a entrada no capítulo 6

A oficina já recebe e-mail e tem uma página principal. Quer acrescentar dois endereços sem mover o resto. Quem vendeu o domínio pode não operar a zona atual. Confira os servidores de nomes delegados antes de editar. Guarde os valores anteriores das entradas que pretende mudar. Se o nome escolhido já atende outra coisa, prefira um nome novo para estudar.

Imagine que você controla `example.org` e recebeu `192.0.2.40`. Nome e IP são reservados para exemplos. Não os cadastre. Num editor que completa o sufixo da zona, o rascunho fica assim.

| Tipo | Nome no campo relativo | Destino de exemplo | Nome que o cliente usaria |
| --- | --- | --- | --- |
| A | `tarefas` | `192.0.2.40` | `tarefas.example.org` |
| A | `catalogo` | `192.0.2.40` | `catalogo.example.org` |

Se o editor exige nome completo, escreva o da última coluna. Confira o resultado para não acabar com `catalogo.example.org.example.org`. Não use `https://`, porta ou caminho no valor do registro A. O campo espera um IPv4. O nome completo do site, sem protocolo, é que entra em `TAREFAS` e `CATALOGO` no arquivo `.env` deste projeto.

Um CNAME permitiria criar um apelido para outro nome. Isso concentraria a próxima troca de endereço em um único registro. A frente ainda teria de reconhecer os dois nomes e servir um certificado adequado para cada acesso. Com dois registros A o mapeamento fica explícito. Se um dos nomes já é CNAME, não adicione um A por cima dele. Examine primeiro o serviço anterior.

Aqui não precisamos mover o domínio principal, `www` nem o correio. Preserve os registros existentes, inclusive MX e TXT. Trocar os servidores de nomes de toda a zona para instalar dois sites poderia interromper serviços que não aparecem no desenho. Veja a [orientação da Hostinger sobre apontamento](https://www.hostinger.com/br/support/1583227-como-apontar-um-dominio-para-vps-hostinger/) e observe que o exemplo de domínio principal lá tem alcance diferente deste.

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
openssl s_client -connect "$SITE:443" -servername "$SITE" -verify_hostname "$SITE" -verify_return_error </dev/null |
  openssl x509 -noout -dates -issuer -subject
```

Use `-6` apenas com AAAA e cliente IPv6. `--resolve` fixa o IP para essa chamada preservando nome TLS e host HTTP. Se só ela funciona, compare os registros com a resolução local. Se há vários 3xx, examine `Location` sem seguir a cadeia e confira `esquema` na resposta pública da API. Se recebe 502, o proxy respondeu e não obteve uma resposta adequada do destino. Confira o nome e a porta a partir da rede de origem. Reverta o último endereço errado. Mudar o registro DNS não conserta uma API escutando na porta errada.

```bash
# C, somente no próprio servidor, uma porta prevista por vez
for p in 22 80 443 2019 3000 3300 5432 8080 9090 9100; do
  if timeout 3 bash -c 'exec 3<>"/dev/tcp/$1/$2"' _ "$SITE" "$p"; then echo "$p abriu"; else echo "$p sem conexão"; fi
done
```

Repita com `SITE` definido como cada endereço literal. De fora da origem administrativa espere só 80 e 443 TCP. Falta de resposta pode ser filtro ou rota. Compare com `sudo ss -lntup` em B e `docker ps` em R. A porta 2019 de administração do Caddy e a 3300 do painel local também devem permanecer inacessíveis de fora. Essa prova TCP nada conclui sobre UDP 443. Confira separadamente com cliente HTTP/3 compatível se habilitar o protocolo.

### A resposta veio de quem?

Uma pessoa diz que “o certificado está bloqueando a página” e mostra uma tela de senha. Se houve resposta HTTP em HTTPS com certificado verificado, já passamos pela negociação TLS. Comece pelo código e pela rota, não pelo cadeado.

| Resultado observado | O que já sabemos | Próxima prova no Pátio |
| --- | --- | --- |
| Sem código HTTP | A conversa não chegou a uma resposta HTTP legível | Separar resolução, conexão TCP e validação TLS com os testes acima |
| 401 na lista sem credencial | Alguém exigiu autenticação | Compare com a sonda pública e o mesmo pedido autenticado. Aqui a recusa é esperada |
| 403 | Houve recusa de acesso por uma política | Identifique o emissor e a permissão necessária. Refazer login pode não mudar nada |
| 404 no caminho de uma peça | Algum servidor respondeu, possivelmente o errado | Compare nome, caminho após o proxy e identificação no registro |
| 502 só no HTML | A frente teve problema na conversa com um destino | Compare a sonda da API e a conexão da frente até Node |
| 503 | Algum componente declarou indisponibilidade | Localize a resposta nos registros. No livro Travessa você verá um balanceador sem destinos elegíveis |

Uma resposta 200 também merece uma pergunta. É o corpo certo? Um formulário de login devolvido em HTML para uma consulta que prometia JSON impediria o cadastro mesmo com todos os gráficos de status verdes.

### O celular abre, mas a emissão falha

Um colega criou o registro A na segunda e deixou um AAAA antigo apontando para outra máquina. Você testa com `curl -4` e vê a página. A validação da autoridade pode tentar o IPv6 primeiro. Se o servidor errado responder, há conectividade e uma resposta inválida. A autoridade não tem obrigação de repetir por IPv4. Compare `curl -4` e `curl -6` de uma rede com as duas rotas e compare os endereços com a zona. Corrija o AAAA ou retire-o se esse serviço ainda não oferece IPv6. Respeite o cache antes de repetir a emissão. Um cliente sem conectividade IPv6 não prova que o servidor esteja inacessível por IPv6.

A prova com autoridade local cobre negociação, nomes e roteamento. Ela nunca pede um certificado real. Para a renovação, acompanhe a validade observada **de fora** e os registros do emissor. O processo pode continuar servindo o certificado atual por dias depois de a renovação ter começado a falhar. A documentação sobre [IPv6 na Let's Encrypt](https://letsencrypt.org/docs/ipv6-support/) explica os limites da segunda tentativa.

Ensaio revisado em 20/12/2026 com Caddy 2.11.9, NGINX 1.30.2 e Node 26.14.0 em Docker.

## Fontes e versões

Consulta em 18/12/2026. Caddy 2.11.9, ASP.NET Core 10, Node 26.14.0 e Solid Start 1.170.1. [HTTPS automático](https://caddyserver.com/docs/automatic-https), [proxy reverso](https://caddyserver.com/docs/caddyfile/directives/reverse_proxy), [handle](https://caddyserver.com/docs/caddyfile/directives/handle), [Basic](https://caddyserver.com/docs/caddyfile/directives/basic_auth), [cabeçalhos no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0), [funções de servidor](https://tanstack.com/start/latest/docs/framework/solid/guide/server-functions), [desafios ACME](https://letsencrypt.org/docs/challenge-types/) e [publicação de portas](https://docs.docker.com/engine/network/port-publishing/). HTTPS público e testes externos dependem do seu domínio.

## Sua vez

Preveja o que aparece se o Node estiver parado enquanto a API responde. Na bancada compare a página, a sonda e a rota inexistente sem desligar serviços. Escreva qual chamada teria de quebrar para impedir apenas a primeira leitura.

### Depois da tentativa

Uma falha entre Node e API pode derrubar o HTML mesmo com a sonda pública saudável. Uma falha entre proxy e Node pode dar 502 só em `/`. A evidência mínima separa status de entrada, corpo da API e HTML com a peça. Use esse trio no plantão.

[Baixar os exemplos do Pátio](arquivos/patio.tar.gz) · [Voltar ao sumário](Sum%C3%A1rio.md)
