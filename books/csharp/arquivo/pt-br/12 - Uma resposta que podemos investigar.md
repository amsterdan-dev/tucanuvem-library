# 12. Uma resposta que podemos investigar

A escola recebeu um alerta. Houve recusas perto do horário do relatório. A equipe precisa distinguir uma credencial ausente, uma autorização insuficiente e uma consulta de documento alheio. Copiar pedidos inteiros para os logs criaria uma segunda coleção de dados sensíveis. Que informação mínima ajuda a começar?

## Faça uma previsão de risco

| Bem a proteger | O que pode dar errado | Evidência que procuramos |
| --- | --- | --- |
| Ata da escola | Outra organização a lê pelo número | Resposta de detalhe e conteúdo de lista e exportação |
| Integridade do título | Convite antigo permite gravar | Título e revisão depois da recusa |
| Conta de Ana | Um tíquete antigo sobrevive à recuperação | Novo pedido com o cliente anterior |
| Autoridade do relatório | Uma rotina de leitura ganha escrita | 403 e título preservado |
| Credenciais | Um erro copia material privado para os registros | Marcador de teste ausente da saída observada |

Comece com um registro operacional para pedidos concluídos. O identificador da requisição permite correlacionar observações no servidor. O modelo da rota agrupa várias consultas sem registrar cada número de documento. O status ajuda a decidir em qual fronteira procurar.

**Arquivo `src/Arquivo/Trail.cs`**

```csharp
public sealed partial class Trail(RequestDelegate next, ILogger<Trail> log)
{
    [LoggerMessage(EventId = 1201, Level = LogLevel.Information,
        Message = "Arquivo {Trace} {Route} {Status}")]
    private static partial void Completed(ILogger logger, string trace, string route, int status);

    public async Task InvokeAsync(HttpContext context)
    {
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        await next(context);
        if (route != null)
            Completed(log, context.TraceIdentifier, route, context.Response.StatusCode);
    }
}
```

### Dois números com trabalhos diferentes

O evento `1201` identifica a espécie de registro, uma requisição concluída que encontrou uma rota. Ele se repete em toda chamada desse método. Já `Trace` identifica o pedido que queremos acompanhar. Duas recusas seguidas na mesma rota devem ter o mesmo evento e identificadores de pedido distintos.

Com [LoggerMessage e geração de código durante a compilação](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/source-generation), declaramos os três campos em um método parcial. O compilador trabalha com a outra parte, escrita pelo gerador. Assim, o chamador precisa passar status numérico e dois textos. Uma chamada direta a `LogInformation` também atenderia um diagnóstico pontual. Para um registro que a equipe vai agrupar em toda requisição, preferimos ter um único contrato e um número estável para encontrá-lo.

Há um limite importante. Tanto `/documentos/{id:int}` quanto `/documentos/17` cabem em uma `string`. O modelo de rota revela a operação. O segundo valor identifica um documento concreto. O gerador não decide o que pode sair do servidor. Vamos verificar os campos e treinar o teste a reconhecer informação que deveria ficar de fora.

O middleware precisa ver o endpoint já selecionado e envolver as decisões de autenticação e autorização. Por isso entra depois de `UseRouting` e antes dos demais. Ative informação para essa categoria sem elevar a verbosidade de todos os componentes.

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddAccounts();
builder.Services.AddAccessTokens();
```

**Por**

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Logging.AddFilter("Trail", LogLevel.Information);
builder.Services.AddAccounts();
builder.Services.AddAccessTokens();
```

**Em `src/Arquivo/Program.cs`, substitua**

```csharp
});
app.UseRouting();
app.UseCors("panel");
app.UseAuthentication();
```

**Por**

```csharp
});
app.UseRouting();
app.UseMiddleware<Trail>();
app.UseCors("panel");
app.UseAuthentication();
```

Não registramos a consulta da URL, o corpo, os cookies ou os cabeçalhos de autorização. Rota e status ainda exigem controle de acesso, prazo de retenção e revisão de quem consome os registros. Um 404 pode representar tanto um documento ausente quanto uma recusa deliberada. O log de operação não autoriza concluir qual dos dois ocorreu.

## Verifique a presença e também a ausência

**Arquivo `tests/Checks/TrailTests.cs`**

```csharp
using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

public class TrailTests
{
    [Fact]
    public async Task RecusaSemRegistrarMaterialPrivado()
    {
        var sink = new Capture();
        await using var lab = new Lab();
        await using var logged = lab.WithWebHostBuilder(b =>
            b.ConfigureLogging(log => log.AddProvider(sink)));
        using var http = logged.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        var queryMarker = "consulta-" + Lab.Secret();
        var bodyMarker = "corpo-" + Lab.Secret();
        using var denied = await http.Post("/conta/entrar?hint=" + queryMarker,
            new Login("visitante", bodyMarker));
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        using var second = await http.Post("/conta/entrar?hint=" + queryMarker,
            new Login("visitante", bodyMarker));
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        using var probe = logged.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false,
            HandleCookies = false
        });
        var headerMarker = "cabecalho-" + Guid.NewGuid().ToString("N");
        var cookieMarker = "cookie-" + Guid.NewGuid().ToString("N");
        probe.DefaultRequestHeaders.Authorization = new("Bearer", headerMarker);
        probe.DefaultRequestHeaders.Add("Cookie", "sonda=" + cookieMarker);
        using var blocked = await probe.GetAsync("/eu", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);
        var sawProbe = sink.Events.Any(line => line.EndsWith(" /eu 401", StringComparison.Ordinal));
        Assert.True(sawProbe);

        var entries = sink.Events.Where(line =>
            line.StartsWith("Arquivo ", StringComparison.Ordinal)
            && line.EndsWith(" /conta/entrar 401", StringComparison.Ordinal)).ToArray();
        var observed = entries.Length == 2;
        Assert.True(observed);
        bool Found(string marker) =>
            sink.Lines.Any(line => line.Contains(marker, StringComparison.Ordinal));
        Assert.False(Found(queryMarker), "Marcador no registro (consulta)");
        Assert.False(Found(bodyMarker), "Marcador no registro (corpo)");
        Assert.False(Found(headerMarker), "Marcador no registro (cabeçalho)");
        Assert.False(Found(cookieMarker), "Marcador no registro (cookie)");
        var traces = entries.Select(line => line.Split(' ')[1]).ToArray();
        Assert.True(traces.All(t => !string.IsNullOrWhiteSpace(t)));
        Assert.True(traces[0] != traces[1]);
    }

    private sealed class Capture : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();
        public ConcurrentQueue<string> Events { get; } = new();
        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex,
            Func<TState, Exception?, string> format)
        {
            var line = format(state, ex);
            Lines.Enqueue(line);
            if (id.Id == 1201) Events.Enqueue(line);
            if (state is IEnumerable<KeyValuePair<string, object?>> fields)
                foreach (var field in fields)
                    if (field.Value is string value) Lines.Enqueue(value);
        }
        public void Dispose() { }
    }
}
```

Usamos quatro marcadores inventados. Dois viajam na consulta da URL e no corpo. Os outros dois entram em um cliente separado, sem armazenamento automático de cookies. O cookie de nome `sonda` não é uma sessão do Arquivo. O cabeçalho de autorização também carrega apenas um marcador. A rota `/eu` precisa da sessão local. Exigimos a recusa e a presença do evento correspondente para saber que esse terceiro pedido passou pelo trecho observado. A experiência examina o registro dos cabeçalhos recebidos. A validação de um token do provedor pertence à prova de federação.

`Events` conserva as mensagens do evento procurado. `Lines` recebe mensagens de todos os eventos capturados e também valores textuais quando o provedor recebe pares de nome e valor. Isso importa quando um coletor guarda campos que o console não exibe. Se usássemos o mesmo marcador nos quatro lugares, saberíamos que algum dado apareceu, mas não de qual parte do pedido veio. A linha da asserção que falhou indica onde começar a investigação. Não envie uma senha real na URL. As asserções recebem apenas valores booleanos para não despejar a coleção inteira em caso de falha.

Se o provedor de log deixar de funcionar, também não encontrará o marcador. É por isso que primeiro exigimos duas linhas com a rota e o 401, uma por tentativa. Depois procuramos vazamentos. As mensagens fixas identificam o canal que falhou sem repetir os dados recebidos. Se falhar a verificação de consulta, por exemplo, procure a origem do dado na montagem do evento. Se todas as linhas trouxessem o mesmo identificador, seria impossível separar as duas recusas. Confira se os dois identificadores estão preenchidos e são diferentes. A prova cobre as mensagens formatadas e os valores de texto capturados nessa forma de registro, nesse processo e nessas chamadas. Um proxy, um exportador de rastreamento, uma exceção e um agente de monitoramento merecem verificações próprias. O middleware atual não gera evento se o próximo componente interromper o fluxo com uma exceção.

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class TrailTests --minimum-expected-tests 1
./m only TrailTests
./m build -warnaserror
./m test --no-build --minimum-expected-tests 19
```

## Exercício · Torne a falha observável

Em uma cópia descartável de `Trail.cs` substitua somente `context.TraceIdentifier` por `context.Request.QueryString.ToString()` na chamada de log. Rode a classe de teste com o marcador fictício. Remova a alteração antes de continuar.

**Resposta comentada.** A linha com o resultado da entrada continua presente. A verificação de `queryMarker` detecta o marcador da consulta. Omitir todos os registros faria a verificação de `observed` falhar. A solução é projetar a lista de campos permitidos e testar essa decisão. A [orientação da OWASP sobre logs](https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html) oferece critérios para ampliar a revisão.

Em uma segunda cópia, passe `context.Request.Headers.Authorization.ToString()` em lugar de `context.TraceIdentifier`. Espere que a verificação de `headerMarker` falhe mesmo que o status continue correto. Restaure o identificador original e repita `./m only TrailTests`. Se a mensagem mencionar uma credencial real, interrompa o exercício e confira a origem dos dados.

## Defenda uma decisão de entrega

Repita a prova das três instâncias e a do provedor depois de restaurar o código. Cada comando abre e descarta seu próprio conjunto de serviços.

```bash
# Máquina
./m test
./m down
./m cluster
./m federation
```

Volte à reunião do primeiro capítulo. Se alguém sugerir exigir MFA para corrigir o incidente da oficina, mostre o caso de Bia. A entrada pode ser legítima, o token pode estar no prazo e o alvo ainda pertencer a outra organização. A autorização precisa da pessoa, da operação e do documento atual. Use a lista, a exportação e a tentativa de escrita para sustentar a conclusão.

Agora escolha o que impediria uma instalação pública. A caixa de correio é uma simulação. O cadastro é de laboratório. O diretório de pessoas é fixo. O compartilhamento de chaves não demonstra proteção em repouso. A retirada de um convite é observada imediatamente na leitura seguinte, enquanto um token de acesso já assinado pode continuar válido depois de uma mudança no emissor.

Escreva sua decisão em quatro linhas. Que operação você liberaria? Para qual identidade? Qual efeito conseguiu verificar? Que observação ainda faria você interromper a entrega? Leve essa última pergunta para o próximo sistema que construir.
