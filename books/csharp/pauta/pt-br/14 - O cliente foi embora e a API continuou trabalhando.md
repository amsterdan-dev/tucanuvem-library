# 14. O cliente foi embora e a API continuou trabalhando

A supervisora abre o relatório da fila. Dois segundos depois, muda de aba e o aplicativo cancela a consulta. Um colega tenta abrir o mesmo relatório no terceiro segundo. A API ainda está ocupada?

Vamos dar ao relatório uma única vaga e dez segundos de trabalho simulado. A pergunta que interessa ao colega é quando essa vaga volta a ficar livre. O cronômetro do primeiro cliente sozinho jamais responderia isso.

## Escolha o que limitar

Um teto de sessenta chamadas por minuto permitiria que várias operações longas começassem juntas. Uma única operação ativa por vez pode permitir milhares de operações curtíssimas por minuto. São políticas diferentes. Aqui queremos limitar quantos relatórios concorrem pelo mesmo recurso. A [documentação de limitação no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) compara concorrência, janela fixa, janela móvel e reposição de fichas.

Vamos recusar o excedente com `429`, sem fila. Guardar o segundo pedido na fila daria a ele uma chance de aproveitar a vaga, mas o cliente poderia desistir antes da execução. Ao recusar de imediato, a interface pode oferecer tentar mais tarde. Repetir em um laço sem pausa aumentaria a pressão justamente durante a sobrecarga.

**Arquivo `src/Pauta.Api/Work.cs`**

```csharp
using Microsoft.AspNetCore.RateLimiting;

static class Work
{
    public static void AddWork(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddConcurrencyLimiter("relatorio", limit =>
            {
                limit.PermitLimit = 1;
                limit.QueueLimit = 0;
            });
        });
    }

    public static void MapWork(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        int active = 0;
        app.MapGet("/laboratorio/ocupado", () => Volatile.Read(ref active) != 0);
        app.MapGet("/laboratorio/relatorio", async Task<IResult> (int ms, CancellationToken ct) =>
        {
            if (ms is < 0 or > 10000) return Results.BadRequest();
            try
            {
                Interlocked.Increment(ref active);
                await Task.Delay(ms, ct);
                return TypedResults.Ok(new { pronto = true });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                app.Logger.LogInformation("Cliente cancelou o relatório");
                throw;
            }
            finally
            {
                Interlocked.Decrement(ref active);
            }
        }).RequireRateLimiting("relatorio");
    }
}
```

Leia o trecho de trás para a frente.

1. `RequireRateLimiting` vincula a política à rota cara. A leitura de `ocupado` fica livre para que o experimento possa observar a outra rota.
2. O `finally` reduz o contador mesmo quando o trabalho falha. O middleware libera a permissão quando o processamento termina. O contador ajuda a observar a experiência. Quem decide a admissão é o limitador.
3. A espera aceita um `CancellationToken`. O ASP.NET Core associa esse parâmetro ao sinal de interrupção da requisição. Quando a espera percebe o cancelamento, lança uma exceção. Registramos o caso esperado e deixamos o sinal subir com `throw`.
4. `Interlocked` permite alterar o contador de forma atômica. `Volatile.Read` faz a leitura compartilhada. O valor descreve um instante. Ele pode mudar antes que a resposta chegue.

`Task.Delay` representa uma espera assíncrona cancelável. Não ocupa uma thread dormindo por dez segundos. Use a mesma ideia para passar o token a operações de rede e banco que o aceitem. Um cálculo longo em C# precisa verificar o token em pontos apropriados.

## Conecte a política ao pipeline

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddWork();
var app = builder.Build();
```

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
app.MapLab();
```

**Por**

```csharp
app.UseRateLimiter();
app.MapWork();
app.MapLab();
```

O roteamento já escolheu o endpoint quando o limitador procura seus metadados. Colocamos o limite depois da autorização. Assim, se amanhã a operação exigir um perfil, um pedido recusado pela política de acesso não tomará uma vaga de relatório. O custo de identificar e autorizar o cliente continua existindo.

Como as rotas de observação e de relatório só aparecem em Development, os dois modos de expor chamados podem usar o mesmo laboratório.

## Veja quanto tempo o servidor reteve o pedido

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
    await next(context);

    app.Logger.LogInformation("Saída {Id} HTTP {Status}",
        id, context.Response.StatusCode);
```

**Por**

```csharp
    var start = System.Diagnostics.Stopwatch.GetTimestamp();
    try
    {
        await next(context);
    }
    finally
    {
        var duration = System.Diagnostics.Stopwatch.GetElapsedTime(start);
        app.Logger.LogInformation("Fim do trecho {Id} com status provisório {Status} em {Ms} ms. Cancelada {Aborted}",
            id, context.Response.StatusCode, duration.TotalMilliseconds,
            context.RequestAborted.IsCancellationRequested);
    }
```

Use o ID para ligar os registros de entrada e saída. `Stopwatch` mede tempo decorrido. O início aqui vem depois do roteamento. A duração exclui o trabalho anterior e o que o cliente gastou para receber e desenhar a resposta.

**Cuidado com o status.** Se uma exceção atravessar esse `finally`, o tratador instalado antes poderá escolher o status depois. Em um cancelamento é possível ver um `200` ainda padrão sem que o cliente tenha recebido sequer os cabeçalhos. Observe também `Cancelada`, o evento do relatório e o resultado do segundo pedido.

### De qual resposta veio o 200?

Em A, inicie `./m run`. Abra B com `./m shell`. Retome a falha intencional do capítulo 6.

```bash
# dev B
curl -sS -w '\nHTTP recebido: %{http_code}\n' http://127.0.0.1:5094/laboratorio/falha
```

Procure o `requestId` da resposta nos registros de A. Na nossa execução, o cliente recebeu `500` e o registro do mesmo pedido mostrou `status provisório 200`. Quando a exceção atravessou o `finally`, ninguém havia mudado o valor inicial. Só depois o manipulador externo preparou a resposta de erro. Se alguém contar sucessos por essa linha do log, vai incluir uma chamada que falhou.

## Faça o segundo cliente chegar a tempo

Mantenha os dois terminais abertos. Em B, cole o bloco seguinte inteiro. O primeiro `curl` roda em segundo plano, e o mesmo terminal continua disponível para o segundo cliente.

```bash
# dev B
base=http://127.0.0.1:5094/laboratorio
curl -sS --max-time 2 "$base/relatorio?ms=10000" -o /dev/null &
lento=$!
for i in {1..40}; do
  if [[ $(curl -fsS "$base/ocupado") == true ]]; then break; fi
  sleep 0.03
done
curl -i "$base/relatorio?ms=0"
codigo=0
wait "$lento" || codigo=$?
echo "Código do primeiro curl = $codigo"
sleep 0.3
curl -i "$base/relatorio?ms=0"
```

| Momento | Dado observável | O que ele prova |
| --- | --- | --- |
| Enquanto o relatório está ativo | `429` no pedido curto | A política recusou a segunda execução |
| Após cerca de dois segundos | `28` no primeiro `curl` | O prazo do cliente venceu |
| No servidor A | Registro de cancelamento | A espera recebeu o sinal |
| Antes de dez segundos | `200` e `{"pronto":true}` na nova tentativa | Outro pedido já consegue trabalhar |

O `28` é um código de saída do programa. Não existe resposta HTTP 28 aqui. `wait` devolve o resultado do processo iniciado em segundo plano. O `||` permite guardá-lo mesmo em um roteiro configurado para parar quando um comando falha.

O laço reduz a chance de o pedido curto largar primeiro. Se aparecer `200` cedo demais, confira em A qual chamada entrou primeiro. Se ainda aparecer `429` logo após o cancelamento, acompanhe `ocupado`. Dispensar o cliente, detectar a desconexão e devolver a vaga são eventos separados.

## Teste a recuperação

**Em `scripts/http.sh`, substitua**

```bash
echo 'OK — repetição recuperou o mesmo recibo.'
```

**Por**

```bash
echo 'OK — repetição recuperou o mesmo recibo.'

deadline=$((SECONDS + 6))
curl -s --max-time 2 "$base/laboratorio/relatorio?ms=10000" -o /dev/null &
slow=$!
for i in {1..40}; do
    if (( SECONDS >= deadline )); then break; fi
    if [[ $(curl --max-time 1 -fsS "$base/laboratorio/ocupado") == true ]]; then break; fi
    sleep 0.03
done
busy=
for i in {1..30}; do
    if (( SECONDS >= deadline )); then break; fi
    status=$(curl --max-time 1 -sS -o /dev/null -w '%{http_code}' "$base/laboratorio/relatorio?ms=0")
    if [[ $status == 429 ]]; then busy=yes; break; fi
    sleep 0.03
done
test "$busy" = yes
exit_code=0
wait "$slow" || exit_code=$?
test "$exit_code" = 28
for i in {1..40}; do
    if (( SECONDS >= deadline )); then break; fi
    status=$(curl --max-time 1 -sS -o /dev/null -w '%{http_code}' "$base/laboratorio/relatorio?ms=0")
    if [[ $status == 200 ]]; then break; fi
    sleep 0.05
done
if [[ $status != 200 ]] || (( SECONDS >= deadline )); then
    echo "A vaga não voltou dentro do prazo do ensaio." >&2
    exit 1
fi
echo 'OK — 429 durante o trabalho, vaga livre após cancelamento.'
```

Execute `./m test`. O teste espera uma recusa e verifica se a vaga voltou antes de seis segundos contados desde o início do ensaio. A variável `SECONDS` do Bash mede segundos inteiros. Cada consulta curta tem prazo de um segundo. Conferimos o relógio também depois da resposta, pois um 200 recebido ao fim dos dez segundos de trabalho chegaria tarde demais para demonstrar cancelamento. Ela é uma tolerância do ensaio local. Escolher uma meta de latência para os usuários exigiria medições sob carga representativa.

## Exercício · Tire um argumento

Troque temporariamente `Task.Delay(ms, ct)` por `Task.Delay(ms)`. O cliente continua com o mesmo prazo. Quais linhas da tabela mudam? Rode `./m test` e depois restaure o token.

**Resposta comentada.** A recusa durante a ocupação e o código 28 permanecem. A espera deixa de reagir ao sinal e segura a vaga até terminar. O teste de recuperação falha. Quando o trabalho finalmente sair, o log ainda pode dizer que a requisição foi interrompida. Ler o sinal no fim e cooperar durante o trabalho são capacidades diferentes.

Em uma gravação, a desconexão pode ocorrer depois da confirmação no banco. Cancelar o pedido não desfaz automaticamente uma alteração confirmada. A chave do capítulo anterior ajuda justamente quando o cliente perdeu a resposta e não sabe se deve repetir. E cada processo mantém seu próprio limitador. Com duas réplicas, uma vaga por processo pode significar dois relatórios em andamento.

**A seguir** · [Uma versão nova, um cliente antigo](15%20-%20Uma%20vers%C3%A3o%20nova%2C%20um%20cliente%20antigo.md)
