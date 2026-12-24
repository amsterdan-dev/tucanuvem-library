# 3. Um aviso por vez com SSE

O atendente sugere deixar a linha aberta. Enquanto nada acontece, Bia não precisa perguntar de novo. Quando o pacote chegar, o atendente fala e ela ouve. Para esse trecho da conversa, basta uma direção de envio.

O navegador tem uma forma de receber eventos de um servidor mantendo aberta uma resposta HTTP. Vamos observar os bytes desse formato, conhecido como Server-Sent Events ou SSE, antes de confiar o trabalho a uma biblioteca.

![Na consulta periódica há uma resposta vazia. Com a resposta de eventos aberta, a central envia as três frases sem outra consulta para cada uma.](imagens/espera.png)

## Ache a fronteira entre dois recados

```text
id: 1
data: Onde ficou a caixa?

: pulso
```

A linha vazia depois da pergunta encerra o evento. A linha iniciada por dois-pontos é um comentário do protocolo e pode servir como pulso durante períodos de silêncio. Na [especificação de SSE](https://html.spec.whatwg.org/multipage/server-sent-events.html), o tipo `text/event-stream`, o uso de UTF-8 e as regras de separação tornam possível interpretar a sequência sem esperar que o servidor feche a resposta. Um texto com várias linhas exige tratar cada linha como dado. O formatador mínimo do exercício recebe apenas as frases controladas da bancada.

## Prove que o primeiro evento chega cedo

Em `aulas/03.cs` faça o servidor mandar o primeiro recado e aguardar uma liberação do cliente. O cliente só libera depois de ler as linhas. Se a biblioteca esperar o corpo completo para devolver o controle, os dois lados ficarão esperando um pelo outro. `ResponseHeadersRead` permite iniciar a leitura assim que a resposta começa. O prazo limita a espera também na leitura do corpo.

```csharp
static partial class Central
{
    static string Evento(Mensagem m, bool erro = false) =>
        $"id: {m.Posicao}\ndata: {m.Texto}\n" + (erro ? "" : "\n");

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var app = Servidor();
        var liberar = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        app.MapGet("/fluxo", async (HttpContext ctx) =>
        {
            ctx.Response.ContentType = "text/event-stream";
            await ctx.Response.WriteAsync(Evento(Historico[0], erro) + ": pulso\n");
            await ctx.Response.Body.FlushAsync();
            await liberar.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await ctx.Response.WriteAsync(Evento(Historico[1]));
        });
        using var http = await Cliente(app);
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var r = await http.GetAsync("/fluxo", HttpCompletionOption.ResponseHeadersRead, prazo.Token);
        using var leitor = new StreamReader(await r.Content.ReadAsStreamAsync());
        try
        {
            var id = await leitor.ReadLineAsync(prazo.Token);
            var dado = await leitor.ReadLineAsync(prazo.Token);
            var fim = await leitor.ReadLineAsync(prazo.Token);
            Console.WriteLine($"{id} delimitador={fim == ""}");
            Exigir(r.Content.Headers.ContentType?.MediaType == "text/event-stream" &&
                id == "id: 1" && dado == "data: Onde ficou a caixa?" && fim == "", "evento sem limite");
        }
        finally { liberar.TrySetResult(); }
        if (await leitor.ReadLineAsync(prazo.Token) != ": pulso" ||
            await leitor.ReadLineAsync(prazo.Token) != "id: 2" ||
            await leitor.ReadLineAsync(prazo.Token) != "data: Na portaria." ||
            await leitor.ReadLineAsync(prazo.Token) != "")
            throw new Exception("segundo evento incompleto");
        Console.WriteLine("id: 2 delimitador=True");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 03 aula
docker compose run --rm -T dev bash montar 03 erro

./m aula 03
./m erro 03
docker compose run --rm -T dev bash validar 03
```

Observe `id: 1 delimitador=True`. Depois de liberar o servidor, o leitor exige o comentário `: pulso`, o identificador 2, a resposta “Na portaria.” e a linha vazia. Só então imprime `id: 2 delimitador=True`. Assim também detectamos um servidor que nunca enviou a resposta. Na contraprova a linha seguinte aos dados é o comentário. O cliente de ensaio inspeciona a fronteira diretamente. Um interpretador SSE completo ignoraria o comentário e continuaria acumulando dados até encontrar uma linha vazia. A instrução que deveria ter chegado agora poderia acabar reunida com a próxima.

Na sua cópia de estudo, troque `HttpCompletionOption.ResponseHeadersRead` por `HttpCompletionOption.ResponseContentRead` em `aulas/03.cs` e rode `./m aula 03`. Preveja o que vai acontecer. O servidor ainda está aguardando `liberar`. O cliente aguarda a conclusão da resposta. Nesta bancada o cliente cancela a operação em cinco segundos, antes do limite de dez do servidor. Espere uma exceção de cancelamento, fora da contraprova com código 42. Restaure `ResponseHeadersRead` e repita `./m aula 03` até obter `OK  03`. Esse ensaio ensina mais do que cronometrar uma execução rápida em que o conteúdo inteiro já estava disponível.

## O que falta em uma instalação pública

`FlushAsync` pede a liberação dos bytes acumulados no processo. Outro componente, como um proxy, ainda pode armazená-los antes de encaminhar. Verifique a entrega passando pelo mesmo caminho do cliente. O [resultado SSE do ASP.NET Core](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.http.typedresults.serversentevents?view=aspnetcore-10.0) também pode receber uma sequência assíncrona e cuidar da formatação. Aqui escrevemos as linhas para enxergar exatamente o delimitador.

Um mural de cotações precisa só do caminho de ida. Para Bia responder, um pedido HTTP separado pode acompanhar o fluxo SSE. Mas a linha aberta ainda não resolve o problema da queda. Para isso teremos de levar uma informação da resposta anterior à próxima conexão.

---

[A conta das consultas vazias](02%20-%20A%20conta%20das%20consultas%20vazias.md) · [Sumário](Sum%C3%A1rio.md) · [Voltar ao último aviso lido](04%20-%20Voltar%20ao%20%C3%BAltimo%20aviso%20lido.md)
