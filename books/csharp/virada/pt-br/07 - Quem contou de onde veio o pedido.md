# 7. Quem contou de onde veio o pedido?

O celular de Bia diz que entrou pela conexão segura da oficina. O servidor enxerga uma conexão HTTP vinda de outro contêiner. Se a API construir um link de retorno com o que vê, talvez devolva um endereço inseguro. Se redirecionar toda conexão HTTP, talvez prenda Bia em um ciclo. Qual informação está faltando?

## Duas conexões para uma pergunta

Desenhe três pontos, cliente, porta e azul. **Porta** é um proxy reverso. Ele aceita uma conexão em nome da oficina e abre outra até o Kestrel da versão **azul**. Para o segundo servidor, o vizinho imediato é o proxy. O endereço do cliente só chega se alguém o transportar.

| Trecho | Quem abre a conexão | Quem conhece a origem observada |
| --- | --- | --- |
| Cliente até porta | O celular ou nosso cliente de teste | O NGINX vê o endereço que chegou até ele |
| Porta até azul | O NGINX | O Kestrel vê o endereço do NGINX |
| Cliente direto até azul na bancada | O cliente de teste | O Kestrel vê o próprio cliente |

Para reproduzir o problema, vamos permitir os dois caminhos em uma rede privada de laboratório. Em produção restringiríamos o acesso direto ao servidor. Um endereço de rede tampouco identifica Bia. Pessoas diferentes podem compartilhar um roteador.

## O que o Kestrel aceita

Continue na raiz da etapa 6. No primeiro salto, qualquer cliente pode escrever um cabeçalho chamado `X-Forwarded-For`. No segundo precisamos de duas garantias. Quem encaminha deve substituir o valor recebido pelo que observou. Quem recebe deve verificar quem lhe entregou o valor.

### Quem mais está na lista?

Os [padrões do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0#forwarded-headers-middleware-options) já incluem o endereço local IPv6 e a rede IPv4 de loopback. Um proxy instalado ao lado da aplicação poderia precisar dessa confiança. Na oficina, a porta fica em outro contêiner e conhece o caminho de entrada. Um processo que só consegue conversar com a API pela própria máquina não deveria ganhar a mesma autoridade.

Vamos comparar duas partidas locais do Kestrel. Nas duas, a conexão real sai de `127.0.0.1` e o cliente declara que o pedido chegou por HTTPS de `192.0.2.8`. Só mudamos quem tem autorização para encaminhar. Na primeira, a lista contém exclusivamente `192.0.2.10`, um endereço de exemplo. Na segunda, ela contém exclusivamente `127.0.0.1`. Nenhum pacote precisa sair do contêiner. `UseProxy = false` mantém esse cliente de teste no caminho direto. Que endereço e esquema a aplicação deveria mostrar a cada vez?

**Arquivo `Virada/Origem.cs`**

```csharp
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

static class Origem
{
    public static async Task<bool> Conferir()
    {
        async Task<string> Observar(string proxy)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Logging.SetMinimumLevel(LogLevel.Warning);
            await using var app = builder.Build();
            app.Urls.Add("http://127.0.0.1:0");
            app.Configuration["PROXY"] = proxy;
            Configurar(app);
            await app.StartAsync();
            try
            {
                using var http = new HttpClient(new SocketsHttpHandler { UseProxy = false })
                    { Timeout = TimeSpan.FromSeconds(4) };
                http.DefaultRequestHeaders.Add("X-Forwarded-For", "192.0.2.8");
                http.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
                return (await http.GetStringAsync(app.Urls.Single() + "/origem")).Trim();
            }
            finally { await app.StopAsync(); }
        }

        var direta = await Observar("192.0.2.10");
        var autorizada = await Observar("127.0.0.1");
        Console.WriteLine($"direta={direta} autorizada={autorizada}");
        return direta == "http 127.0.0.1" && autorizada == "https 192.0.2.8";
    }

    public static void Configurar(WebApplication app)
    {
        if (app.Configuration["PROXY"] is not string ip) return;
        var opcoes = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor |
                               ForwardedHeaders.XForwardedProto,
            ForwardLimit = 1,
            RequireHeaderSymmetry = true
        };
        var porta = IPAddress.Parse(ip);
        opcoes.KnownProxies.Clear();
        opcoes.KnownIPNetworks.Clear();
        opcoes.KnownProxies.Add(porta);
        app.UseForwardedHeaders(opcoes);
        app.MapGet("/origem", (HttpContext c) =>
            Results.Text($"{c.Request.Scheme} {c.Connection.RemoteIpAddress}\n"));
    }
}
```

**Em `Virada/Agenda.cs`, substitua**

```csharp
        app.MapGet("/versao", () => Results.Text(Identidade.Versao));
```

**Por**

```csharp
        Origem.Configurar(app);
        app.MapGet("/versao", () => Results.Text(Identidade.Versao));
```

A variável `PROXY` liga esse comportamento apenas no ambiente que vamos criar. Convertemos primeiro o endereço configurado. Uma configuração inválida interrompe a partida. Substituímos os padrões pelo endereço exato do intermediário antes de ativar o processamento. No ASP.NET Core 10 usamos [`KnownIPNetworks`](https://learn.microsoft.com/en-us/dotnet/core/compatibility/aspnet-core/10/ipnetwork-knownnetworks-obsolete) para a lista de redes. Nunca deixe as duas listas vazias ao ativar o middleware, pois isso retiraria a restrição de origem. Aceitamos um salto e exigimos a mesma quantidade de valores nos dois cabeçalhos. Não ativamos encaminhamento de host. Um link absoluto baseado em um nome arbitrário enviado pelo cliente traria outro problema de confiança.

Registre o middleware antes de qualquer decisão que use o esquema ou o endereço. A rota de diagnóstico imprime a visão **depois** do processamento. Retire essa rota de uma implantação pública. Veja as opções de [encaminhamento do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0), em especial a diferença entre um proxy conhecido e uma rede inteira autorizada.

## Teste a decisão antes de preparar a porta

Inclua a verificação só na forma local de `provar`. Em uma consulta a uma instalação já ativa, quem controla a configuração é o servidor remoto.

**Em `Virada/Program.cs`, substitua**

```csharp
if (args is ["provar"])
{
    await using var app = Agenda.Criar("http://127.0.0.1:0");
```

**Por**

```csharp
if (args is ["provar"])
{
    if (!await Origem.Conferir()) return 28;
    await using var app = Agenda.Criar("http://127.0.0.1:0");
```

Na raiz, retome o banco de estudo para que a prova dos agendamentos também possa terminar. `dotnet run` recompila o código desta aula. O `--` entrega `provar` ao programa. O comando completo e o atalho abaixo são alternativas. Escolha uma delas, pois cada execução bem-sucedida cria outra oficina de teste.

```bash
# Máquina A
docker compose up -d --wait db
docker compose run --rm -T dev dotnet run --project Virada -c Release -- provar
echo "$?"
```

```bash
# Máquina A, com db em execução
./m dotnet run --project Virada -c Release -- provar
echo "$?"
```

Procure `direta=http 127.0.0.1 autorizada=https 192.0.2.8` e retorno zero ao fim dos testes. Se os dois caminhos mostrassem HTTP, a aplicação poderia estar ignorando todos os encaminhamentos. Se ambos mostrassem HTTPS, estaria confiando até no vizinho que ficou fora da lista.

Em uma cópia de treino retire apenas `opcoes.KnownIPNetworks.Clear();` e repita. A rede de loopback permanece autorizada pelo padrão e as duas leituras passam a indicar HTTPS. A prova devolve 28 antes de disputar um horário. Restaure a linha e repita. A próxima experiência verifica outra parte da decisão. Ainda precisamos saber o que a porta faz com os campos que recebe.

Depois de recuperar o retorno zero, encerre o banco de estudo com `./m down` na raiz. Esse comando preserva os volumes. A próxima experiência terá um banco próprio no palco.

## Monte a entrada

**Arquivo `infra/nginx.conf`**

```text
worker_processes 1;
events {}
http {
    resolver 127.0.0.11 valid=2s ipv6=off;
    server {
        listen 8080;
        location / {
            set $destino azul;
            proxy_set_header Host oficina.test;
            proxy_set_header X-Forwarded-For $remote_addr;
            proxy_set_header X-Forwarded-Proto $scheme;
            proxy_pass http://$destino:8080;
        }
    }
}
```

O destino inicial é fixo. A variável faz o NGINX resolver o nome do serviço em tempo de execução pelo DNS interno do Docker. Assim a configuração não depende do IP que a API ganhou ao nascer. O cache pode guardar o endereço antigo por um breve intervalo. Mais adiante, evitaremos substituir um servidor ainda em uso.

A diretiva [proxy_set_header](https://nginx.org/en/docs/http/ngx_http_proxy_module.html) constrói os campos da nova solicitação. Escolhemos o endereço observado e o esquema recebido pelo proxy. Em uma cadeia maior, substituir apaga a história anterior. Aqui existe exatamente um intermediário autorizado. Conservar a cadeia inteira sem conhecer seus participantes nos daria uma história fácil de inventar.

**Arquivo `compose.palco.yaml`**

```yaml
services:
  db:
    extends:
      file: compose.yaml
      service: db
  azul:
    image: ${AZUL:-virada-oficina:azul}
    pull_policy: never
    environment:
      PROXY: ${VIRADA_REDE:-10.219.42}.10
    volumes:
      - chaves:/chaves:ro
    depends_on:
      db:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "dotnet", "Virada.dll", "pronta", "http://127.0.0.1:8080"]
      interval: 2s
      timeout: 5s
      retries: 12
  porta:
    image: nginx:1.30.2-alpine
    networks:
      default:
        ipv4_address: ${VIRADA_REDE:-10.219.42}.10
    volumes:
      - ./infra/nginx.conf:/etc/nginx/nginx.conf:ro
  cliente:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    user: "1654:1654"
volumes:
  dados:
  chaves:
networks:
  default:
    ipam:
      config:
        - subnet: ${VIRADA_REDE:-10.219.42}.0/24
```

Reservamos `.10` para a porta e deixamos os outros endereços dinâmicos. A faixa deve estar livre e não se sobrepor à sua rede ou VPN. Se houver conflito, escolha três octetos privados livres em `VIRADA_REDE` e mantenha a variável nos terminais deste laboratório. Nos comandos abaixo, o sufixo `-palco` separa os volumes da bancada de estudo. O serviço cliente usa o curl presente no SDK, sem montar a chave do banco.

```bash
# Máquina A
export AZUL="virada-${COMPOSE_PROJECT_NAME:-virada}:azul"
export VERDE="virada-${COMPOSE_PROJECT_NAME:-virada}:verde"
docker build --build-arg REVISAO=azul -t "$AZUL" .
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --wait --wait-timeout 75 azul porta
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T porta nginx -t
```

Mantenha as duas variáveis ao longo dos capítulos. Reservamos a segunda etiqueta para a candidata futura. Em um terminal novo, repita os dois `export`. A imagem azul desta fase é de laboratório. Vamos praticar a promoção por identidade de conteúdo no capítulo 9.

## Uma origem inventada

Aposte em qual ligação vai informar `https 192.0.2.8`. Estamos enviando os dois valores falsos juntos para que o teste não dependa apenas da simetria.

```bash
# Máquina A
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS -H 'X-Forwarded-For: 192.0.2.8' -H 'X-Forwarded-Proto: https' http://azul:8080/origem
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS -H 'X-Forwarded-For: 192.0.2.8' -H 'X-Forwarded-Proto: https' http://porta:8080/origem
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS http://porta:8080/versao
```

Nenhuma das duas deve aceitar a história. Na nossa execução vimos `http 10.219.42.4` nos dois caminhos e `azul` na última chamada, com retorno zero. O IP do cliente temporário pode variar. O teste direto mostra que uma origem externa à lista de confiança não reescreve o pedido. Pelo proxy, a API deve enxergar o cliente, não o endereço terminado em `.10`. O esquema continua HTTP porque ainda não há TLS.

Se aparecer `.10` passando pela porta, compare o IP reservado com `PROXY` e a posição do middleware. Se aparecer o valor inventado, interrompa o ensaio e revise os dois pontos de confiança. Apagar as listas de confiança para fazer o teste passar ampliaria a autoridade de todos na rede.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | dotnet | shell | down" ;;
  palco) exec docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml "$@" ;;
```

```bash
# Máquina A
./m palco exec -T porta nginx -t
./m palco run --rm --no-deps -T cliente curl -fsS -H 'X-Forwarded-For: 192.0.2.8' -H 'X-Forwarded-Proto: https' http://porta:8080/origem
```

`./m palco` fixa só o nome e o arquivo. O restante da CLI do Compose fica livre. Continue usando `./m dotnet` para a CLI do SDK.

## Sua vez

Um balanceador passa a terminar o TLS antes do NGINX. A oficina recebe relatos de redirecionamento sem fim. Descreva os dois esquemas que cada processo vê e a primeira hipótese que testaria.

### Depois da tentativa

Se o balanceador conversa por HTTP com o NGINX, `$scheme` ali vale `http` mesmo quando o celular usou HTTPS. A API manda voltar à URL segura e o ciclo recomeça. Eu mediria a passagem da informação salto a salto antes de ampliar a confiança. Poderia terminar TLS na própria porta ou estabelecer outra fronteira verificada com o balanceador. Vamos testar a primeira opção.

[Voltar ao sumário](Sum%C3%A1rio.md)
