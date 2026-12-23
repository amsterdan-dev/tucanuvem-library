# 6. Erros que o cliente entende

O aplicativo móvel recebeu dois `404`. Em uma versão a tela pediu um chamado apagado. Na outra, uma atualização do cliente escreveu `/chamado` no singular. Sugerir que o usuário recrie o chamado no segundo caso só esconde o defeito da integração.

Precisamos de uma diferença que um programa consiga ler. Tentar reconhecer frases em português criaria uma dependência da redação de um aviso.

## Combine o que a tela pode usar

Um erro no formato [Problem Details](https://www.rfc-editor.org/rfc/rfc9457.html) pode trazer `type`, `title`, `status`, `detail` e `instance`. Esses campos têm funções diferentes. O status HTTP orienta o tratamento geral. Um tipo de problema estável ou uma extensão documentada indica a decisão específica. O título serve à pessoa. Uma referência à ocorrência ajuda a equipe a investigar.

Vamos adotar duas extensões no Pauta. `code` identifica uma condição conhecida. `requestId` permite encontrar o pedido sem registrar seu conteúdo. O cliente precisa aceitar membros adicionais. Adicionar um identificador não deveria quebrar uma versão que só conhece o título.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
        ctx.ProblemDetails.Extensions["requestId"] = ctx.HttpContext.TraceIdentifier;
});
var app = builder.Build();
```

`AddProblemDetails` registra o serviço que escreve os problemas. A personalização usa o mesmo identificador do capítulo 2. O registro por si só não intercepta uma exceção nem preenche uma resposta vazia. Para isso, intervenha no pipeline.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
app.UseRouting();
```

**Por**

```csharp
app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapGet("/laboratorio/falha", IResult () =>
        throw new InvalidOperationException("Simulação local"));
}
app.UseRouting();
```

`UseExceptionHandler` envolve os componentes seguintes. Se o processamento falhar antes de iniciar a resposta, pode gerar a resposta de erro. `UseStatusCodePages` tenta preencher respostas 4xx e 5xx que terminaram sem corpo. Um corpo de validação já escrito deve permanecer intacto. A rota de falha só existe em Development. Sua função é lançar uma exceção conhecida antes de qualquer escrita. [Tratamento de erros de API](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-10.0)

Ao preparar um erro, o manipulador pode limpar cabeçalhos que já tínhamos preenchido. Se o identificador sumir, como ligar a resposta à linha de entrada? Registre uma função com `OnStarting`. Ela aplica o identificador imediatamente antes de enviar os cabeçalhos, inclusive quando o tratamento da exceção troca a resposta. O valor de `id` continua sendo o do pedido original.

**Em `src/Pauta.Api/Program.cs`, substitua**

```csharp
    context.Response.Headers["X-Pauta-Id"] = id;
```

**Por**

```csharp
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Pauta-Id"] = id;
        return Task.CompletedTask;
    });
```

A ordem importa. Imagine que um endpoint já enviou as primeiras linhas de um arquivo grande. Se a leitura falhar, o servidor não pode voltar ao começo da mesma resposta e substituir o status por um `500` limpo. Um teste de resposta curta não cobre esse cenário.

## Nomeie a ausência que a aplicação conhece

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
        db.Find(id) is { } ticket ? Results.Ok(ticket) : Results.NotFound();
```

**Por**

```csharp
        db.Find(id) is { } ticket ? Results.Ok(ticket) : Missing();

    private static IResult Missing() =>
        Results.Problem(statusCode: 404, title: "Chamado inexistente.",
            extensions: new Dictionary<string, object?> { ["code"] = "chamado_ausente" });
```

**Em `src/Pauta.Api/Actions.cs`, substitua**

```csharp
        return db.Replace(id, edit) ? Results.NoContent() : Results.NotFound();
```

**Por**

```csharp
        return db.Replace(id, edit) ? Results.NoContent() : Missing();
```

Só `Actions` sabe que a busca ou a substituição terminou porque a identidade não existe. Um endereço que não corresponde a nenhuma rota não passa por `Missing`. Evitamos deduzir a regra da aplicação a partir de todo `404`.

## Investigue como cliente e como operador

Reinicie A e faça os pedidos em B. Observe primeiro o status e `Content-Type`. Depois leia o JSON.

```bash
# dev B
base=http://127.0.0.1:5094
curl -i "$base/chamado/42"
curl -i "$base/chamados/0"
curl -i -X PUT "$base/chamados/0" --json '{"title":"Teste","priority":"normal"}'
curl -i "$base/laboratorio/falha"
```

Na rota escrita errado, espere `404` sem `chamado_ausente`. Na leitura e na substituição de um ID inexistente, procure `code` igual a `chamado_ausente`. Na última chamada, espere `500`. A exceção simulada pertence ao diagnóstico do servidor. Não inclua a mensagem interna, credenciais ou a pilha no contrato da tela.

```bash
# dev B
curl -sS "$base/chamados/0" | jq '{status, code, requestId}'
curl -sS "$base/laboratorio/falha" | jq '{status, requestId}'
```

Na resposta `500` do comando com `curl -i`, confirme que o cabeçalho `X-Pauta-Id` e o campo `requestId` têm o mesmo valor. Cada nova chamada ganha outro identificador. Copie o segundo `requestId` e procure a entrada correspondente em A. Uma exceção saiu do middleware de registro antes da linha de saída. O manipulador mais externo concluiu o pedido. Por isso um registro de entrada pode existir sem o seu par. Voltaremos à medição de duração mesmo em falhas.

## Exercício · Uma decisão que sobreviva à tradução

Redija a decisão do aplicativo móvel para três respostas. Um `404` com `chamado_ausente`, um `404` sem essa extensão e um `422` com `errors.priority`. Troque temporariamente o texto de `title` em `Missing` e confirme que sua decisão continua funcionando.

**Resposta comentada.** Para a ausência conhecida, ofereça voltar à lista e atualizar. Sem o código conhecido, preserve o endereço e o identificador para diagnóstico e apresente uma mensagem geral. Para o `422`, mantenha o formulário e aponte o campo. Um proxy pode devolver texto puro ou HTML. Verifique o tipo de conteúdo antes de tentar ler o problema como JSON. Restaure o título original.

O próximo pedido será encerrar um chamado. Até aqui, quem conhece o endereço pode tentar qualquer escrita que implementamos. Precisamos decidir quem tem permissão para a nova operação.

**A seguir** · [Quem pode encerrar o chamado?](07%20-%20Quem%20pode%20encerrar%20o%20chamado.md)
