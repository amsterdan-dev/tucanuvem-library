# 15. Dois balcões e uma última saída

São oito e dez. Lia chega ao balcão A e Rui chega ao B. Voltamos ao mesmo minuto da abertura do livro. Desta vez cada balcão tem seu próprio processo, seu próprio conjunto de conexões e uma resposta HTTP a entregar. A coordenadora deixou uma instrução simples. “Podem decidir quem sai primeiro. Antes de fechar o chamado, me mostrem quem ficou.”

Escreva o parecer que você gostaria de assinar no fim do plantão. Se disser apenas que os dois pedidos terminaram sem exceção, releia o incidente do primeiro capítulo. Até o programa que esvaziava o portão poderia passar nesse teste.

## Escolha a garantia e a fronteira

Usaremos a linha do turno como ponto comum de coordenação. A sequência é curta e conhecida. Obter a vez, reconhecer uma repetição, verificar a presença, contar os ativos, decidir, registrar o resultado e confirmar. Os pedidos de saída deste serviço passam por `Pedidos.Sair`. Uma trava em memória estaria limitada a uma instância.

Por que não usar apenas a versão de cada pessoa? São duas linhas. Por que não repetir tudo em `Serializable`? Poderíamos. A regra é concentrada por turno e os dois escritores controlados já usam a mesma função. A fila explícita dá um lugar conhecido para observar a espera. Se a decisão passasse a combinar muitos turnos, reavaliaríamos o custo de ordenar e obter todas as travas em comparação com executar de forma otimista e repetir conflitos.

Este laboratório isola uma única operação do turno `final`. Ele não recebe tráfego público. Deixe o banco e as APIs na rede interna do Compose. Não há autenticação e qualquer participante nessa rede com acesso ao serviço pode tentar pedir uma saída. Uma entrega para clientes reais precisaria, entre outras medidas, autenticar o solicitante, verificar sua autoridade sobre a presença, limitar pedidos, definir retenção das chaves e proteger os canais de comunicação. A conta de laboratório ainda consegue alterar o esquema.

## Defina a linguagem dos balcões

O terminal envia `POST /turnos/final/saidas` com `Content-Type: application/json`. Este é **um corpo de exemplo**, gerado pelo cliente de teste mais adiante.

```json
{"pessoa":"Lia","chave":"pedido-1"}
```

| Situação | HTTP | Decisão do terminal |
| --- | --- | --- |
| Pessoa ou chave em branco, com U+0000 ou além do tamanho permitido | 400 | Corrigir o pedido |
| Pessoa ausente no turno | 404 | Conferir a inscrição |
| Saída confirmada ou confirmação recuperada | 200 | Exibir a autorização |
| Sem cobertura, presença inativa ou chave incompatível | 409 | Ler o motivo antes de propor outra ação |
| Espera interrompida por trava ou transação abortada por disputa prevista | 503 | Se houver prazo, tentar de novo com a mesma chave e um limite de tentativas |

Esses mapeamentos são decisões do nosso contrato. Um `409` com `sem-cobertura` e um `409` com `chave-incompativel` pedem intervenções distintas. Uma falha de conexão também pode deixar o cliente em dúvida sem produzir status algum. Preserve a identidade original se precisar recuperar aquela resposta. Consulte as [respostas das Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/responses?view=aspnetcore-10.0) e a [semântica dos códigos HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-15).

## Conserve a ferramenta de linha de comando

Vamos mudar o SDK do projeto para incluir ASP.NET Core. Os comandos de console continuam sendo rotas de execução do mesmo programa. Se está recuperando o projeto em banco vazio, faça `./m up`, `./m inscricao nova` e `./m turno aberto` para preparar a base antes de rodar a prova.

**Em `Escala/Escala.csproj`, substitua**

```xml
<Project Sdk="Microsoft.NET.Sdk">
```

**Por**

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
```

**Arquivo `Escala/Balcao.cs`**

```csharp
using Npgsql;

record Solicitacao(string? Pessoa, string? Chave);

static class Balcao
{
    public static WebApplication Criar(NpgsqlDataSource fonte, string nome, string endereco)
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());
        builder.Configuration["HTTP_PORTS"] = "";
        builder.WebHost.UseUrls(endereco);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var app = builder.Build();
        app.MapGet("/pronto", () => Results.Text(nome));
        app.MapPost("/turnos/final/saidas", async (Solicitacao pedido) =>
        {
            if (string.IsNullOrWhiteSpace(pedido.Pessoa) || pedido.Pessoa.Length > 60 ||
                pedido.Pessoa.Contains('\0') ||
                string.IsNullOrWhiteSpace(pedido.Chave) || pedido.Chave.Length > 80 ||
                pedido.Chave.Contains('\0'))
                return Results.BadRequest();
            try
            {
                var r = await Pedidos.Sair(fonte, "final", pedido.Pessoa, pedido.Chave);
                int status = r.Resultado switch
                {
                    "liberada" => 200,
                    "ausente" => 404,
                    _ => 409
                };
                return Results.Json(r, statusCode: status);
            }
            catch (PostgresException e) when (e.SqlState is "55P03" or "40P01" or "40001")
            {
                return Results.StatusCode(503);
            }
        });
        return app;
    }

    public static async Task<int> Servir(NpgsqlDataSource fonte)
    {
        string nome = Environment.GetEnvironmentVariable("BALCAO") ?? "local";
        await using var app = Criar(fonte, nome, "http://0.0.0.0:8080");
        await app.RunAsync();
        return 0;
    }
}
```

`Criar` recebe a fonte de dados e o endereço. No modo de estudo local, cada servidor pede uma porta livre ao sistema com `127.0.0.1:0`. No modo de rede, o processo precisa ouvir nas interfaces do contêiner em 8080. Limpamos a lista de portas HTTP herdada da imagem porque escolhemos o endereço explicitamente com `UseUrls`. Cada contêiner tem seu próprio espaço de rede, então dois serviços podem usar a mesma porta interna. `GET /pronto` identifica a instância. Esse diagnóstico simples não atesta que o banco está utilizável.

A operação assíncrona só devolve a decisão depois da confirmação. Repare que nenhum atributo do JSON recebido escolhe o resultado, o nome de uma tabela ou o nível de isolamento. A função de preparação, que apaga os dados da rodada anterior, pertence ao cliente de **teste**. Não há uma rota para executar essa limpeza.

## Construa um teste que possa discordar de você

Antes da disputa, separe duas situações que podem parecer a mesma recusa. O JSON permite representar o caractere de código zero, U+0000, com `\u0000`. A coluna de texto do PostgreSQL não o armazena. Por isso o balcão valida a pessoa e a chave antes de chamar o serviço. Depois dos dois `400`, procure a lista intacta, sem pedidos nem recibos.

O pedido de Eva é bem formado, mas ela ainda não está na escala. O `404` agora registra uma decisão. Inscreva Eva. Antes de reenviar ao outro balcão, escolha o que quer saber. **O que aconteceu com o primeiro pedido?** Repita a chave e procure a recusa original, marcada como repetição. **Eva pode sair agora?** Use uma nova chave. A segunda decisão deve liberar Eva. E se ela tentar sair outra vez? Use uma terceira chave e volte ao primeiro balcão. Espere um `409` com o motivo `inativa`. Conte três decisões e um único recibo de saída. A prova confere os registros antes de preparar de novo o turno para a disputa.

Na disputa, o cliente terá quatro responsabilidades. Leia o próximo arquivo em quatro passagens, começando por `Provar` se quiser acompanhar a ordem dos acontecimentos.

1. **Oriente os endereços.** `Testar` prepara o turno uma vez. No modo local, inicia dois servidores Kestrel dentro do processo de teste. Na rede, aponta para dois serviços Compose. `Provar` consulta a identidade de cada balcão. Testar duas vezes a mesma URL não exercitaria as duas instâncias.
2. **Crie uma espera que termine em erro.** Uma chave vazia deve produzir 400. Em seguida, uma conexão de controle segura o turno. Enviamos uma tentativa válida e esperamos 503. O programa conserva a mesma chave válida para o reenvio. Esperar a ocorrência natural do conflito tornaria o teste imprevisível.
3. **Force a sobreposição.** Ainda com a trava de controle, disparamos as duas chamadas sem aguardar a primeira antes de iniciar a segunda. `Observar` usa outra conexão para procurar duas sessões esperando a aquisição. Só então liberamos a trava. Se a observação faltar, a prova falha mesmo que o resultado final tenha boa aparência.
4. **Inverta os balcões.** A e B recebem o pedido que antes foi ao outro. Cada decisão deve permanecer a mesma, desta vez marcada como repetida. Depois, tente apropriar-se da chave de Lia em nome de Rui. Termine auditando quem ficou e qual decisão tem recibo.

**Arquivo `Escala/Plantao.cs`**

```csharp
using System.Diagnostics;
using System.Net.Http.Json;
using Npgsql;

static class Plantao
{
    record Leitura(int Status, Resposta? Corpo);

    static async Task<Leitura> Enviar(HttpClient cliente, string url, Solicitacao pedido)
    {
        using var res = await cliente.PostAsJsonAsync(url + "/turnos/final/saidas", pedido);
        int status = (int)res.StatusCode;
        var corpo = status is 200 or 404 or 409
            ? await res.Content.ReadFromJsonAsync<Resposta>() : null;
        return new Leitura(status, corpo);
    }

    static async Task<bool> Observar(NpgsqlConnection fiscal)
    {
        var tempo = Stopwatch.StartNew();
        while (tempo.ElapsedMilliseconds < 1500)
        {
            await using var cmd = new NpgsqlCommand("""
                SELECT count(*) FROM pg_stat_activity
                WHERE datname=current_database() AND usename=current_user
                  AND state='active' AND wait_event_type='Lock'
                  AND query LIKE 'SELECT nome FROM turno WHERE nome=%FOR UPDATE%'
                  AND cardinality(pg_blocking_pids(pid)) > 0
                """, fiscal);
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 2) return true;
            await Task.Delay(20);
        }
        return false;
    }

    public static async Task<int> Testar(NpgsqlDataSource fonte, bool rede)
    {
        await Pedidos.Preparar(fonte, "final");
        if (rede) return await Provar(fonte, "http://api-a:8080", "http://api-b:8080");
        await using var a = Balcao.Criar(fonte, "A", "http://127.0.0.1:0");
        await using var b = Balcao.Criar(fonte, "B", "http://127.0.0.1:0");
        await a.StartAsync();
        await b.StartAsync();
        try
        {
            return await Provar(fonte, a.Urls.Single(), b.Urls.Single());
        }
        finally
        {
            await a.StopAsync();
            await b.StopAsync();
        }
    }

    static async Task<bool> Registrados(NpgsqlConnection c,
        params (string Chave, string Pessoa, string Resultado)[] esperados)
    {
        var faltam = esperados.ToHashSet();
        await using var cmd = new NpgsqlCommand(
            "SELECT chave,pessoa,resultado FROM pedido WHERE turno='final'", c);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            if (!faltam.Remove((r.GetString(0), r.GetString(1), r.GetString(2)))) return false;
        return faltam.Count == 0;
    }

    static async Task<bool> ConferirDecisao(NpgsqlDataSource fonte, HttpClient http,
        string a, string b)
    {
        var eva = new Solicitacao("Eva", "pedido-eva");
        if ((await Enviar(http, a, eva with { Pessoa = "E\0va" })).Status != 400 ||
            (await Enviar(http, b, eva with { Chave = "p\0" })).Status != 400) return false;
        await using var c = await fonte.OpenConnectionAsync();
        if (!await Registrados(c) ||
            await Dados.Contar(c, "final", true) != 0 ||
            await Relatorio.Lista(c, "final") != "Lia, Rui") return false;
        var inicial = await Enviar(http, a, eva);
        await Dados.Gravar(c, "INSERT INTO presenca(turno,pessoa) VALUES ('final','Eva')");
        var deNovo = await Enviar(http, b, eva);
        if (inicial != new Leitura(404, new Resposta("ausente", false)) ||
            deNovo != new Leitura(404, new Resposta("ausente", true)) ||
            await Dados.Contar(c, "final") != 3 ||
            !await Registrados(c, ("pedido-eva", "Eva", "ausente"))) return false;
        async Task<bool> ReciboDeEva()
        {
            await using var titular = new NpgsqlCommand("""
                SELECT EXISTS (
                    SELECT 1 FROM pedido d
                    JOIN presenca p USING (turno,pessoa)
                    JOIN recibo r USING (turno,pessoa)
                    WHERE d.turno='final' AND d.chave='nova-eva' AND d.pessoa='Eva'
                      AND d.resultado='liberada' AND NOT p.ativa AND r.motivo='fim')
                """, c);
            return await titular.ExecuteScalarAsync() is true &&
                await Dados.Contar(c, "final", true) == 1 &&
                await Relatorio.Lista(c, "final") == "Lia, Rui";
        }

        var novo = await Enviar(http, b, eva with { Chave = "nova-eva" });
        if (novo != new Leitura(200, new Resposta("liberada", false)) ||
            !await Registrados(c, ("pedido-eva", "Eva", "ausente"), ("nova-eva", "Eva", "liberada")) ||
            !await ReciboDeEva()) return false;
        var saiu = await Enviar(http, a, eva with { Chave = "depois-eva" });
        if (saiu != new Leitura(409, new Resposta("inativa", false)) ||
            !await Registrados(c, ("pedido-eva", "Eva", "ausente"), ("nova-eva", "Eva", "liberada"),
                ("depois-eva", "Eva", "inativa")) ||
            !await ReciboDeEva()) return false;
        Console.WriteLine("U+0000=400,400 Eva=404,404 nova=200 inativa=409");
        return true;
    }

    static async Task<int> Provar(NpgsqlDataSource fonte, string a, string b)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        foreach (var (url, id) in new[] { (a, "A"), (b, "B") })
        {
            for (int i = 0; ; i++)
            {
                try
                {
                    if (await http.GetStringAsync(url + "/pronto") != id) return 39;
                    break;
                }
                catch (HttpRequestException) when (i < 30) { await Task.Delay(200); }
            }
        }
        if (!await ConferirDecisao(fonte, http, a, b))
        {
            Console.Error.WriteLine("Confira a recusa de U+0000 e as decisões de Eva antes da disputa.");
            return 45;
        }
        await Pedidos.Preparar(fonte, "final");
        var lia = new Solicitacao("Lia", "pedido-1");
        var rui = new Solicitacao("Rui", "pedido-2");
        var sem = await Enviar(http, a, lia with { Chave = "" });
        await using var guarda = await fonte.OpenConnectionAsync();
        await using var fiscal = await fonte.OpenConnectionAsync();
        await using var tx = await guarda.BeginTransactionAsync();
        await Fila.Travar(guarda, "final");
        var limite = await Enviar(http, a, lia);
        Console.WriteLine($"balcões=A,B inválida={sem.Status} espera={limite.Status}");
        if (sem.Status != 400 || limite.Status != 503) return 40;

        var primeira = Enviar(http, a, lia);
        var segunda = Enviar(http, b, rui);
        bool juntas = await Observar(fiscal);
        await tx.CommitAsync();
        var par = await Task.WhenAll(primeira, segunda);
        var ok = new Leitura(200, new Resposta("liberada", false));
        var conflito = new Leitura(409, new Resposta("sem-cobertura", false));
        if (!juntas || !par.Contains(ok) || !par.Contains(conflito))
        {
            Console.WriteLine($"fila={juntas} A={par[0]} B={par[1]}");
            return 41;
        }

        var outra = await Enviar(http, b, lia);
        var volta = await Enviar(http, a, rui);
        var troca = await Enviar(http, b, lia with { Pessoa = "Rui" });
        if (outra != new Leitura(par[0].Status, new Resposta(par[0].Corpo!.Resultado, true)) ||
            volta != new Leitura(par[1].Status, new Resposta(par[1].Corpo!.Resultado, true)) ||
            troca != new Leitura(409, new Resposta("chave-incompativel", false))) return 42;
        Console.WriteLine("fila=2 HTTP=200,409 repetições=2 troca=409");

        string ficou = par[0] == ok ? "Rui" : "Lia";
        if (await Relatorio.Lista(fiscal, "final") != ficou) return 43;
        if (!await Registrados(fiscal, ("pedido-1", "Lia", par[0].Corpo!.Resultado),
                ("pedido-2", "Rui", par[1].Corpo!.Resultado)))
        {
            Console.Error.WriteLine("Chave, titular ou decisão divergente após a troca recusada.");
            return 44;
        }
        await using var cmd = new NpgsqlCommand("""
            SELECT count(*),count(*) FILTER (WHERE p.resultado='liberada' AND r.motivo='fim'),
                   count(*) FILTER (WHERE p.resultado='sem-cobertura' AND r.pessoa IS NULL)
            FROM pedido p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='final'
            """, fiscal);
        await using var leitor = await cmd.ExecuteReaderAsync();
        await leitor.ReadAsync();
        if (leitor.GetInt64(0) != 2 || leitor.GetInt64(1) != 1 || leitor.GetInt64(2) != 1)
            return 44;
        Console.WriteLine($"pedidos=2 ficou={ficou}");
        return await Cobertura.Auditar(fonte, "final");
    }
}
```

O que guardar de cada pedido para reconhecer uma repetição? A chave, a pessoa e a decisão. `Registrados` recebe as trincas esperadas em qualquer ordem e monta um conjunto. Cada linha lida precisa retirar uma trinca. Se não conseguir, há uma linha inesperada. Se sobrar alguma trinca ao fim, faltou um registro. A chave primária da tabela garante uma linha por chave no turno.

Antes da disputa, o cliente verifica o que aconteceu com Eva. Imagine que o programa dê baixa na presença dela e emita o recibo em nome de Rui. A lista de pessoas ativas e o total de recibos continuariam certos. Por isso `ReciboDeEva` cruza a liberação `nova-eva`, a presença inativa e o recibo pelo turno e pela pessoa. Confira o vínculo depois da liberação e de novo após a tentativa recusada. O 409 de `depois-eva` também deve deixar a decisão `inativa` gravada. Se o balcão registrasse uma liberação, o erro só apareceria para o cliente no reenvio. Fazemos a conferência agora porque, ao preparar a disputa, a bancada apaga os pedidos desse turno.

`Task.WhenAll` preserva a posição das respostas em relação às tarefas entregues. A posição zero corresponde a Lia. A prova aceita qualquer ordem de vitória. Se o primeiro resultado é uma liberação, Rui tem de ficar. Caso contrário, a liberação precisa ser de Rui e Lia é quem fica. A comparação usa os valores dos `record`, incluindo o campo de repetição.

O fiscal observa [pg_stat_activity](https://www.postgresql.org/docs/18/monitoring-stats.html#MONITORING-PG-STAT-ACTIVITY-VIEW) com o mesmo papel da aplicação em banco dedicado. O filtro pelo início da consulta depende do SQL de `Fila.Travar`. Se mudar o texto, confira o filtro. Não rode outro ensaio nesse banco ao mesmo tempo. A prova procura duas esperas dentro de 1,5 segundo, antes do limite de dois segundos de cada comando bloqueado. Essa margem serve à reprodução da disputa e não mede a capacidade do serviço.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto | retorno nova|troca|mesma | memoria marcar|conferir");
```

**Por**

```csharp
if (args is ["api"]) return await Balcao.Servir(fonte);
if (args is ["prova", "local" or "rede"])
    return await Plantao.Testar(fonte, args[1] == "rede");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto | retorno nova|troca|mesma | memoria marcar|conferir | api | prova local|rede");
```

## Primeira rodada, duas instâncias dentro do SDK

```bash
# Máquina A
docker compose run --rm -T dev dotnet build Escala -c Release -warnaserror
docker compose run --rm -T dev dotnet run --project Escala -c Release -- prova local
echo "$?"
```

```text
U+0000=400,400 Eva=404,404 nova=200 inativa=409
balcões=A,B inválida=400 espera=503
fila=2 HTTP=200,409 repetições=2 troca=409
pedidos=2 ficou=Rui
cobertura=1 recibos=1
0
```

`ficou=Lia` também é correto. A ordem `200,409` na mensagem descreve o par de resultados verificado e não indica quem ganhou a disputa. No modo local as instâncias compartilham uma fonte de dados. Vamos remover essa conveniência e verificar se o mesmo contrato vale em processos separados.

## Segunda rodada, um contêiner por balcão

Crie estes dois arquivos ao lado de `compose.yaml`. O primeiro limita a entrada da construção aos fontes e scripts, sem entregar `.env`, caches ou compilações anteriores ao construtor.

**Arquivo `.dockerignore`**

```text
*
!Escala/
!Escala/**
!db/
!db/**
Escala/bin/
Escala/obj/
```

**Arquivo `Dockerfile`**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src
COPY Escala/Escala.csproj Escala/
RUN dotnet restore Escala
COPY db/ db/
COPY Escala/ Escala/
RUN dotnet publish Escala -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet","Escala.dll","api"]
```

O primeiro estágio usa o SDK que já conhecemos. Copiar o projeto antes do restante dos arquivos permite reaproveitar a restauração quando só o código muda. O segundo recebe os arquivos publicados e usa a imagem do runtime ASP.NET Core. A execução usa o usuário sem privilégios indicado pela imagem. O comando de entrada seleciona `api`. Para adaptar a uma aplicação sua, compare com a [construção de imagens do .NET](https://learn.microsoft.com/en-us/dotnet/core/docker/build-container).

Localize a declaração de volumes **na margem esquerda, no fim do arquivo**. O bloco abaixo acrescenta dois serviços ainda dentro de `services` e mantém a declaração original do volume no final.

**Em `compose.yaml`, substitua**

```yaml
volumes:
  dados:
```

**Por**

```yaml
  api-a: &api
    build: .
    depends_on:
      db:
        condition: service_healthy
    environment:
      BALCAO: A
      ESCALA_CHAVE: ${ESCALA_CHAVE:?prepare o arquivo .env}
  api-b:
    <<: *api
    environment:
      BALCAO: B
      ESCALA_CHAVE: ${ESCALA_CHAVE:?prepare o arquivo .env}
volumes:
  dados:
```

`&api` nomeia o bloco compartilhado. `<<: *api` reaproveita as configurações no segundo serviço. Ao fornecer um novo `environment`, substituímos o mapa inteiro nessa chave. Por isso a credencial aparece como referência em ambos os serviços. O valor é fornecido em tempo de execução. A montagem do diretório de desenvolvimento continua limitada a `dev`.

```bash
# Máquina A
docker compose config -q
docker compose up -d --build api-a api-b
docker compose ps
docker compose run --rm -T dev dotnet run --project Escala -c Release -- prova rede
echo "$?"
```

`--build` refaz as imagens necessárias para que as instâncias executem o código atual. `-d` as mantém em segundo plano. Procure os dois serviços e o banco saudável. O cliente usa os nomes `api-a` e `api-b` na rede do projeto. Ele pode repetir a consulta de identidade enquanto os servidores iniciam. A saída esperada tem a mesma forma da primeira rodada. Mesmo se a pessoa vencedora mudar, a cobertura e os recibos devem coincidir.

## Dê nomes curtos aos comandos que já conhece

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | lote | retorno | memoria | reiniciar | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | lote | retorno | memoria | reiniciar | prova | balcoes | dotnet | shell | down" ;;
  prova) escala prova "$@" ;;
  balcoes) exec docker compose up -d --build api-a api-b ;;
```

```bash
# Máquina A
./m prova local
./m balcoes
./m prova rede
echo "$?"
```

Cada prova recompõe o turno `final`. Para auditar o resultado, faça a consulta antes de iniciar outra rodada.

```bash
# Máquina A
./m sql -c "SELECT d.chave,p.pessoa,p.ativa,d.resultado,r.motivo FROM presenca p JOIN pedido d USING (turno,pessoa) LEFT JOIN recibo r USING (turno,pessoa) WHERE p.turno='final' ORDER BY p.pessoa;"
```

Confira primeiro as chaves. Mesmo que Rui tente usar a de Lia, `pedido-1` continua com Lia e `pedido-2` com Rui. Compare o resultado de cada linha com a resposta original. A pessoa com `liberada` deve estar inativa, com motivo `fim`. A pessoa com `sem-cobertura` deve estar ativa e sem recibo. A tabela mostra os dois desfechos aceitos para a rodada.

| Pessoa que saiu | Pessoa que ficou | Recibos | Decisões persistidas |
| --- | --- | --- | --- |
| Lia | Rui | 1 | 2 |
| Rui | Lia | 1 | 2 |

O tempo limite inicial não gerou uma terceira decisão. Repetir os pedidos também não aumentou os totais. A relação entre decisão e recibo foi conferida no banco, em vez de deduzida só do status HTTP.

## Se o plantão falhar

| Retorno | Onde começar |
| --- | --- |
| 39 | Confira se `/pronto` identifica A e B em endereços distintos. |
| 45 | Confira os dois campos com U+0000, a negativa de Eva antes e depois da inscrição e as duas decisões seguintes, primeiro liberar e depois recusar uma nova saída. O único recibo deve ser de Eva, ligado a `nova-eva` por turno e pessoa. |
| 40 | Verifique a validação da chave e o limite de espera da transação. |
| 41 | Leia `fila` e os dois resultados. Confira o texto da consulta observada, o banco e a margem de tempo. |
| 42 | Confira a busca do pedido original e a comparação de pessoa antes da releitura da ficha. |
| 43 | Confira quem ficou no turno. |
| 44 | Confira as duas chaves, os titulares e as decisões após a troca recusada. Confronte as linhas com o único recibo e seu motivo. |
| 18 ou 19 | A auditoria final encontrou cobertura ou totais incorretos. |

Uma falha de rede persistente ou exceção fora dos caminhos previstos pode interromper o programa antes desses retornos. Confira `docker compose ps`, o nome do projeto e os dois serviços. Se editar o código, use `./m balcoes` antes da prova de rede. Quando terminar, `./m down` encerra os balcões e preserva o volume. Para retomar, use `./m up` e `./m balcoes` na mesma cópia, com a mesma chave.

## Sua vez · assine o parecer

A coordenadora quer abrir três novos portões. Um importador poderá mover pessoas entre turnos e um painel consultará os nomes a cada minuto. Uma voluntária vai ler no celular a resposta de um pedido transmitido pela rede instável da feira.

Escreva um parecer curto com cinco itens. Indique a regra protegida, as evidências, um caminho que ainda pode violá-la, uma alternativa de desenho e a condição que faria você mudar de ideia. Inclua o que diria a uma pessoa que ficou sem resposta depois de apertar o botão. Tente antes de ler o parecer de referência.

### Depois da tentativa

Eu adotaria a fila por turno para pedidos curtos de saída, desde que todos os escritores relevantes respeitassem o protocolo. A prova reuniu duas esperas reais e terminou com uma decisão para cada pessoa, uma saída e um recibo. A repetição no outro balcão recuperou o resultado sem repetir o efeito. Diante de uma resposta perdida, o celular preservaria a chave e consultaria a mesma intenção, com tentativas limitadas.

O importador é um risco. Uma transferência precisa verificar cobertura e travar os turnos na ordem comum. Uma alteração direta de `ativa` pode ignorar o acordo. Restringiria os privilégios da aplicação e do importador antes de abrir o serviço. O painel poderia usar uma leitura comum e informar o instante da consulta. Não usaria a tela como autorização de saída. Se a espera por turno começasse a consumir o prazo dos pedidos, mediria a duração das transações, a distribuição por portão e a taxa de conflitos antes de experimentar uma solução serializável com repetição.

Guarde quatro lembranças da feira. **Atomicidade** apareceu na baixa que não podia ficar sem recibo. **Consistência** exigiu declarar quais estados e transições eram válidos e proteger as regras em todos os caminhos. **Isolamento** mudou o que cada atendente podia observar e quais decisões podiam coexistir. **Durabilidade** deu significado à confirmação que precisávamos recuperar depois do reinício, nas condições que medimos.

Agora volte ao minuto inicial. O computador anunciou sucesso. A pergunta que encerra o plantão continua a mesma. Quem ficou no portão? Desta vez você sabe onde procurar a resposta, por que pode confiar nela e quando precisa desconfiar.

[Voltar ao sumário](Sum%C3%A1rio.md)
