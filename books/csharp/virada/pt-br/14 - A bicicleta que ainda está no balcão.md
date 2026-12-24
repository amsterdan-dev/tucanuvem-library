# 14. A bicicleta que ainda está no balcão

Bia espera o recibo. A consulta no banco já mostra a reserva. Nesse instante a equipe tira a versão verde da rotação. O que acontece com o pedido que chegou um segundo antes da troca?

Uma conexão nova pode ir para o destino certo enquanto uma conexão antiga perde a resposta. Precisamos separar três momentos. O banco confirma a mudança, o servidor começa a devolver o recibo e o cliente termina de ler. Esses instantes podem estar separados por trabalho da aplicação, filas e atrasos da rede.

## Abra uma janela observável

Vamos inserir uma pausa artificial **depois** da gravação e antes do 201. Mantenha a porta na azul. A simulação continua limitada à verde da oficina. Não leve para uma API pública um cabeçalho que permita a qualquer cliente ocupar recursos do servidor.

**Arquivo `Virada/Pausa.cs`**

```csharp
static class Pausa
{
    public static int Ocupados;

    public static async Task Aguardar(CancellationToken parada, CancellationToken ct)
    {
        Interlocked.Increment(ref Ocupados);
        try
        {
            var sinal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registro = parada.Register(() => sinal.TrySetResult());
            await sinal.Task.WaitAsync(TimeSpan.FromSeconds(40), ct);
            await Task.Delay(TimeSpan.FromSeconds(12), ct);
        }
        finally { Interlocked.Decrement(ref Ocupados); }
    }

    public static async Task<int> Testar()
    {
        var p = new Pedido(Guid.NewGuid(), Guid.NewGuid(), "Bia",
            new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero));
        Console.WriteLine($"oficina={p.Oficina}");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(58) };
        http.DefaultRequestHeaders.Add("X-Pausa", "1");
        using var r = await http.PostAsJsonAsync(Amostra.Entrada + "/agendamentos", p);
        Console.WriteLine($"primeira={(int)r.StatusCode}");
        using var novo = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        var outra = await Amostra.Enviar(novo, p, "controle");
        if (outra != ("azul", 200)) return 25;
        if ((int)r.StatusCode == 502) return 24;
        return (int)r.StatusCode == 201 && await r.Content.ReadFromJsonAsync<Pedido>() == p ? 0 : 25;
    }
}
```

Quando começam os doze segundos? Na primeira versão do ensaio, começavam logo depois da gravação. Em uma máquina ocupada, a troca de rota demorou tanto que o cliente recebeu 201 antes de pedirmos a parada de um segundo. Assim nem chegamos a testar a interrupção.

Agora a bancada aguarda `ApplicationStopping`. Esse sinal informa que o host começou a encerrar. O registro só libera a tarefa. A espera do trabalho simulado acontece fora da função que recebe o sinal. Já `ct` vem da requisição e pode cancelar o ensaio se o cliente for embora. Se ninguém pedir a parada em 40 segundos, a montagem falha. O cliente reserva 58 para acomodar a preparação e a pausa. Essa combinação serve para o laboratório com `SIMULAR` ativo. Um pedido normal não deve depender da parada do servidor para terminar.

O contador usa operações atômicas porque diferentes requisições podem alterar o mesmo valor. `finally` devolve o contador mesmo quando a espera é cancelada. `Volatile.Read` permite ao diagnóstico consultar o valor observado naquele processo. Ele conta somente pedidos nessa pausa artificial. Não representa todas as conexões, filas ou tarefas de uma aplicação.

O cliente repete exatamente o mesmo pedido com uma nova conexão. Mesmo quando o primeiro resultado for 502, a repetição deve recuperar o recibo aceito e atravessar a azul. O teste diferencia o caso observado de interrupção, com retorno 24, de uma quebra nas condições da prova, com retorno 25 ou erro de transporte.

**Em `Virada/Agenda.cs`, substitua**

```csharp
        var app = builder.Build();
        app.Urls.Add(endereco);
        Origem.Configurar(app);
        app.MapGet("/versao", () => Results.Text(Identidade.Versao));
        app.MapGet("/viva", () => Results.Ok());
        app.MapGet("/pronta", Pronta);
        if (builder.Configuration["SIMULAR"] == "1")
            app.Use(async (ctx, next) =>
            {
                if (HttpMethods.IsPost(ctx.Request.Method) && ctx.Request.Headers["X-Avaria"] == "1")
                {
                    ctx.Response.StatusCode = 503;
                    return;
                }
                await next(ctx);
            });
        app.MapPost("/agendamentos", Reservar);
        return app;
    }

    static async Task<IResult> Pronta(NpgsqlDataSource db, IConfiguration cfg, CancellationToken ct)
    {
        try
        {
            await using var cmd = db.CreateCommand(cfg["CANAL"] == "web"
                ? "SELECT canal FROM agenda LIMIT 1" : "SELECT 1 FROM agenda LIMIT 1");
            await cmd.ExecuteScalarAsync(ct);
            return Results.Ok();
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return Results.StatusCode(503);
        }
    }

    static async Task<IResult> Reservar(Pedido p, NpgsqlDataSource db, IConfiguration cfg, CancellationToken ct)
    {
        if (p.Oficina == Guid.Empty || p.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(p.Cliente) || p.Cliente.Length > 60 ||
            p.Horario == default || p.Horario.Ticks % TimeSpan.TicksPerMinute != 0)
            return Results.BadRequest();

        await using var gravar = db.CreateCommand(cfg["CANAL"] == "web" ? """
            INSERT INTO agenda (oficina, pedido, cliente, horario, canal)
            VALUES ($1, $2, $3, $4, 'web') ON CONFLICT DO NOTHING
            """ : """
            INSERT INTO agenda (oficina, pedido, cliente, horario)
            VALUES ($1, $2, $3, $4) ON CONFLICT DO NOTHING
            """);
        gravar.Parameters.AddWithValue(p.Oficina);
        gravar.Parameters.AddWithValue(p.Id);
        gravar.Parameters.AddWithValue(p.Cliente);
        gravar.Parameters.AddWithValue(p.Horario.UtcDateTime);
        if (await gravar.ExecuteNonQueryAsync(ct) == 1)
            return Results.Json(p, statusCode: 201);
```

**Por**

```csharp
        builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(20));
        var app = builder.Build();
        app.Urls.Add(endereco);
        Origem.Configurar(app);
        app.MapGet("/versao", () => Results.Text(Identidade.Versao));
        app.MapGet("/viva", () => Results.Ok());
        app.MapGet("/pronta", Pronta);
        if (builder.Configuration["SIMULAR"] == "1")
            app.Use(async (ctx, next) =>
            {
                if (HttpMethods.IsPost(ctx.Request.Method) && ctx.Request.Headers["X-Avaria"] == "1")
                {
                    ctx.Response.StatusCode = 503;
                    return;
                }
                await next(ctx);
            });
        if (builder.Configuration["SIMULAR"] == "1")
            app.MapGet("/ocupados", () => Results.Text(Volatile.Read(ref Pausa.Ocupados).ToString()));
        app.MapPost("/agendamentos", Reservar);
        return app;
    }

    static async Task<IResult> Pronta(NpgsqlDataSource db, IConfiguration cfg, CancellationToken ct)
    {
        try
        {
            await using var cmd = db.CreateCommand(cfg["CANAL"] == "web"
                ? "SELECT canal FROM agenda LIMIT 1" : "SELECT 1 FROM agenda LIMIT 1");
            await cmd.ExecuteScalarAsync(ct);
            return Results.Ok();
        }
        catch (Exception e) when (e is NpgsqlException or TimeoutException)
        {
            return Results.StatusCode(503);
        }
    }

    static async Task<IResult> Reservar(Pedido p, NpgsqlDataSource db, IConfiguration cfg, HttpRequest req, CancellationToken ct)
    {
        if (p.Oficina == Guid.Empty || p.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(p.Cliente) || p.Cliente.Length > 60 ||
            p.Horario == default || p.Horario.Ticks % TimeSpan.TicksPerMinute != 0)
            return Results.BadRequest();

        await using var gravar = db.CreateCommand(cfg["CANAL"] == "web" ? """
            INSERT INTO agenda (oficina, pedido, cliente, horario, canal)
            VALUES ($1, $2, $3, $4, 'web') ON CONFLICT DO NOTHING
            """ : """
            INSERT INTO agenda (oficina, pedido, cliente, horario)
            VALUES ($1, $2, $3, $4) ON CONFLICT DO NOTHING
            """);
        gravar.Parameters.AddWithValue(p.Oficina);
        gravar.Parameters.AddWithValue(p.Id);
        gravar.Parameters.AddWithValue(p.Cliente);
        gravar.Parameters.AddWithValue(p.Horario.UtcDateTime);
        if (await gravar.ExecuteNonQueryAsync(ct) == 1)
        {
            if (cfg["SIMULAR"] == "1" && req.Headers["X-Pausa"] == "1")
            {
                var vida = req.HttpContext.RequestServices.GetRequiredService<IHostApplicationLifetime>();
                await Pausa.Aguardar(vida.ApplicationStopping, ct);
            }
            return Results.Json(p, statusCode: 201);
        }
```

Passe o dedo pela ordem das instruções. A inserção em transação implícita terminou antes de `Aguardar`. Cancelar a espera não volta atrás nessa transação. Adiar a confirmação mantendo uma transação aberta por doze segundos seria um experimento diferente, com impacto sobre as travas e os concorrentes.

**Em `Virada/Program.cs`, substitua**

```csharp
if (args is ["amostra", var tamanho] && int.TryParse(tamanho, out int n))
```

**Por**

```csharp
if (args is ["demorar"]) return await Pausa.Testar();
if (args is ["amostra", var tamanho] && int.TryParse(tamanho, out int n))
```

## Três relógios

**Em `compose.palco.yaml`, substitua**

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
  verde:
    extends:
      service: azul
    image: ${VERDE:-virada-oficina:verde}
    environment:
      CANAL: web
      SIMULAR: "1"
  fiscal:
    image: ${VERDE:-virada-oficina:verde}
    pull_policy: never
    environment:
      SSL_CERT_FILE: /publica/raiz.crt
    volumes:
      - publica:/publica:ro
  porta:
    image: nginx:1.30.2-alpine
    entrypoint: ["sh", "/rota.sh"]
    networks:
      default:
        aliases: [oficina.test]
        ipv4_address: ${VIRADA_REDE:-10.219.42}.10
    volumes:
      - ./infra/rota.sh:/rota.sh:ro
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
  registro:
    image: registry:3.0.0
    ports:
      - "127.0.0.1::5000"
    volumes:
      - camadas:/var/lib/registry
  cliente:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    user: "1654:1654"
    volumes:
      - publica:/publica:ro
volumes:
  camadas:
  certificados:
  publica:
  dados:
  chaves:
networks:
  default:
    ipam:
      config:
        - subnet: ${VIRADA_REDE:-10.219.42}.0/24
```

**Por**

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
  verde:
    stop_grace_period: 25s
    extends:
      service: azul
    image: ${VERDE:-virada-oficina:verde}
    environment:
      CANAL: web
      SIMULAR: "1"
  fiscal:
    image: ${VERDE:-virada-oficina:verde}
    pull_policy: never
    environment:
      SSL_CERT_FILE: /publica/raiz.crt
    volumes:
      - publica:/publica:ro
  porta:
    image: nginx:1.30.2-alpine
    entrypoint: ["sh", "/rota.sh"]
    networks:
      default:
        aliases: [oficina.test]
        ipv4_address: ${VIRADA_REDE:-10.219.42}.10
    volumes:
      - ./infra/rota.sh:/rota.sh:ro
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
  registro:
    image: registry:3.0.0
    ports:
      - "127.0.0.1::5000"
    volumes:
      - camadas:/var/lib/registry
  cliente:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    user: "1654:1654"
    volumes:
      - publica:/publica:ro
volumes:
  camadas:
  certificados:
  publica:
  dados:
  chaves:
networks:
  default:
    ipam:
      config:
        - subnet: ${VIRADA_REDE:-10.219.42}.0/24
```

Com a parada anunciada, ainda faltam doze segundos de trabalho simulado. O [host do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/generic-host?view=aspnetcore-10.0) recebe um orçamento de vinte para encerrar seus serviços. O [Compose](https://docs.docker.com/reference/compose-file/services/) permite vinte e cinco antes de forçar a parada. Esses prazos começam em momentos diferentes. O prazo do host abrange o encerramento coordenado, não um crédito individual para cada pedido. O cliente e o proxy também podem desistir antes de o servidor terminar.

Ao receber o sinal de parada, o host inicia o encerramento gracioso. A intenção é parar de aceitar trabalho novo e dar ao trabalho em andamento a oportunidade de terminar. Se o contêiner for morto à força, nenhum bloco de limpeza tem garantia de execução. Uma fila de trabalho importante precisa ter a própria política de recuperação.

## Faça a primeira drenagem

```bash
# Máquina A
docker build --build-arg REVISAO=verde -t "$VERDE" .
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --no-deps --force-recreate --wait --wait-timeout 75 verde
```

Na Máquina A use Bash e execute o bloco abaixo em conjunto. O `&` inicia o cliente em segundo plano. `$!` guarda seu processo e `wait` recolhe o resultado. O laço espera um fato observável no servidor. Dormir dois segundos sem conferir o contador poderia iniciar a troca antes da gravação.

```bash
# Máquina A
(
  set -e
  cliente=
  trap './m trocar azul || echo "ATENÇÃO: recuo não confirmado" >&2
        if [[ -n $cliente ]]; then wait "$cliente" || true; fi' EXIT
  ./m trocar verde
  docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal demorar &
  cliente=$!
  ocupados() {
    docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T porta wget -q -O - http://verde:8080/ocupados
  }
  for i in {1..60}; do
    if [[ $(ocupados) == 1 ]]; then break; fi
    sleep 0.2
  done
  test "$(ocupados)" = 1
  ./m trocar azul
  total=$(ocupados)
  echo "ocupados=$total"
  test "$total" = 1
  docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml stop -t 25 verde
  trap - EXIT
  wait "$cliente"
)
echo "$?"
```

Os parênteses isolam o ensaio. Com `set -e`, a falha da troca ou de um dos dois testes interrompe a sequência antes de parar a verde. O `trap` tenta voltar à azul ao sair e aguarda o cliente se ele chegou a iniciar. A parada normal cancela esse tratamento com `trap - EXIT`, pois a azul já foi confirmada.

Observe o contador logo depois da troca. Procure `ocupados=1`. Se aparecer zero, confira o prazo da preparação e a conexão do cliente. Uma interrupção antes do sinal invalida a medição. Repita a montagem e guarde o resultado da nova rodada. Ao terminar, espere `primeira=201` e uma linha com `azul 200`, com o cliente devolvendo zero.

## Force o prazo a vencer

O roteiro abaixo testa os dois lados com as mesmas condições. Falha cedo se perder a janela de observação. Uma falha de confirmação pode devolver 21 quando a porta já mudou de cor. Por isso, prepare o recuo antes de pedir a verde. Se a preparação falhar, a função de saída tenta voltar à azul, avisa se não conseguir confirmar o recuo e conserva o código da falha original. Só espere o cliente quando ele já tiver iniciado.

A confirmação das duas rotas também consome tempo. Se os quarenta segundos de espera pelo sinal acabarem antes da parada, o contador volta a zero. Descarte essa medição. O atalho remove o tratamento de saída após confirmar a azul e parar a verde. A partir desse ponto o resultado vem do cliente.

**Arquivo `drenar`**

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
[[ $# == 1 && $1 =~ ^(1|25)$ ]] || exit 2
./m palco up -d --wait --wait-timeout 75 verde
cliente=
recuar() {
  local codigo=$?
  trap - EXIT
  ./m trocar azul || echo "ATENÇÃO: recuo não confirmado" >&2
  if [[ -n $cliente ]]; then wait "$cliente" || true; fi
  exit "$codigo"
}
trap recuar EXIT
./m trocar verde
./m fiscal demorar &
cliente=$!
ocupados() { ./m palco exec -T porta wget -q -O - http://verde:8080/ocupados; }
for i in {1..60}; do
  if [[ $(ocupados) == 1 ]]; then break; fi
  sleep 0.2
done
test "$(ocupados)" = 1
./m trocar azul
test "$(ocupados)" = 1
./m palco stop -t "$1" verde
trap - EXIT
wait "$cliente"
```

```bash
# Máquina A
bash drenar 1
echo "$?"
```

Com um segundo para a parada, observamos `primeira=502`, repetição `azul 200` e retorno 24. O intermediário não recebeu uma resposta completa do processo que estava encerrando. Outra infraestrutura poderia produzir conexão interrompida ou expiração. Guarde a saída e investigue o ponto exato da interrupção se não observar o cenário proposto. Nunca conclua que houve reversão da reserva a partir de um erro HTTP isolado.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | trocar | medir | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | trocar | medir | drenar | dotnet | shell | down" ;;
  drenar) exec bash drenar "$@" ;;
```

```bash
# Máquina A
./m drenar 25
echo "$?"
./m palco up -d --wait --wait-timeout 75 verde
./m https https://oficina.test:8443/versao
```

Com a folga restaurada, o primeiro recibo voltou a 201 e a repetição continuou em 200. A verde sobe novamente para o exercício final. A porta deve permanecer em azul.

## Sua vez

Um envio ficou sem resposta. Um operador quer gerar outro identificador e reenviar. Outro quer informar imediatamente que a vaga foi perdida. Escreva o procedimento que usaria com Bia ainda no caixa.

### Depois da tentativa

Eu conservaria o identificador e o conteúdo do pedido original. Consultaria o resultado já confirmado ou repetiria com a mesma chave dentro do contrato acordado. Se a dependência continuasse indisponível, indicaria que o resultado está pendente e registraria a necessidade de reconciliação. Uma nova chave pode iniciar uma segunda operação e dizer que a primeira falhou pode fazer a pessoa abandonar uma reserva real.

Na próxima troca precisaremos fazer isso em escala de laboratório. Cada recibo precisa encontrar uma linha, inclusive os de pedidos que atravessaram a mudança de destino.

[Voltar ao sumário](Sum%C3%A1rio.md)
