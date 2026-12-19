# 5. Duas direções no mesmo fio

Quando Bia começa a digitar, o atendente quer ver um pequeno sinal. Quando ele responde, a mensagem deve aparecer no celular de Bia. Os dois lados têm algo a dizer. Se cada alteração exigir uma nova consulta, o custo cresce depressa.

Um WebSocket mantém uma conexão na qual ambas as pontas podem enviar mensagens. O [protocolo WebSocket](https://www.rfc-editor.org/rfc/rfc6455.html) define mensagens, fragmentos e encerramento. A primeira surpresa é que uma única frase pode exigir várias leituras no programa.

## Pare no meio de uma letra

Escreva `Bia: peça a ficha` e conte os bytes em UTF-8. Os cinco primeiros correspondem a `Bia: `. As letras `p` e `e` ocupam mais dois. O `ç` usa dois bytes. Se a primeira parte tiver oito bytes, o corte fica dentro dessa letra.

A estratégia que transforma cada parte em uma string independente pode perder um caractere ou gerar uma exceção. Acumule os bytes até o final da mensagem e só então faça a conversão. Para mensagens grandes, um decodificador incremental também consegue conservar uma sequência incompleta entre leituras.

## Force o limite das leituras

Em `aulas/05.cs` o cliente envia duas partes e marca só a última como final. O servidor recebe em blocos de no máximo quatro bytes. Ele reúne o texto e o devolve. O cliente precisa reconhecer a mensagem completa mesmo que o servidor tenha feito um único envio na volta.

```csharp
using System.Net.WebSockets;

static partial class Central
{
    static async Task<string> LerTexto(WebSocket ws, bool erro, CancellationToken ct)
    {
        byte[] parte = new byte[4];
        using var bytes = new MemoryStream();
        WebSocketReceiveResult r;
        do
        {
            r = await ws.ReceiveAsync(new ArraySegment<byte>(parte), ct);
            if (r.MessageType != WebSocketMessageType.Text || bytes.Length + r.Count > 512)
                throw new InvalidDataException();
            bytes.Write(parte, 0, r.Count);
        } while (!erro && !r.EndOfMessage);
        return new UTF8Encoding(false, true).GetString(bytes.ToArray());
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var ct = prazo.Token;
        await using var app = Servidor();
        app.UseWebSockets();
        app.MapGet("/conversa", async (HttpContext ctx) =>
        {
            if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
            using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            string texto = await LerTexto(ws, false, ct);
            await ws.SendAsync(Encoding.UTF8.GetBytes(texto).AsMemory(), WebSocketMessageType.Text, true, ct);
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "fim", ct);
        });
        using var http = await Cliente(app);
        using var cliente = new ClientWebSocket();
        var uri = new UriBuilder(http.BaseAddress!) { Scheme = "ws", Path = "/conversa" };
        await cliente.ConnectAsync(uri.Uri, ct);
        byte[] pedido = Encoding.UTF8.GetBytes("Bia: peça a ficha");
        await cliente.SendAsync(pedido.AsMemory(0, 8), WebSocketMessageType.Text, false, ct);
        await cliente.SendAsync(pedido.AsMemory(8), WebSocketMessageType.Text, true, ct);
        var volta = await LerTexto(cliente, erro, ct);
        await cliente.CloseAsync(WebSocketCloseStatus.NormalClosure, "recebi", ct);
        Console.WriteLine($"eco={volta}");
        Exigir(volta == "Bia: peça a ficha", "frase cortada");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

A frase inteira deve voltar com o acento. Na contraprova a leitura do cliente termina no primeiro bloco. O servidor recebeu a pergunta inteira e respondeu corretamente. O defeito ficou na última ponta. Mude o tamanho do bloco para três e repita o caminho correto. A quantidade de leituras muda, o resultado precisa ser o mesmo.

## A conexão também tem um fim

O método de atendimento permanece ativo enquanto o socket trabalha. Se a rota terminasse e deixasse um escritor usando a conexão em segundo plano, o servidor poderia encerrar a resposta antes do último envio. O [guia do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/websockets?view=aspnetcore-10.0) mostra essa relação entre a vida da requisição e o WebSocket.

O exercício faz uma troca de texto e fecha de modo cooperativo. A leitora aceita no máximo 512 bytes e rejeita outro tipo de mensagem. Numa implementação geral, trate separadamente o quadro de fechamento, negocie o encerramento para entradas inválidas, propague o cancelamento da requisição e serialize os envios concorrentes a uma conexão. Use WSS, valide a origem esperada em clientes de navegador e autentique a pessoa. A rota de eco isolada não expõe dados de clientes.

Se o atendente passar a enviar áudio, o limite de 512 bytes serve? Primeiro escolha a unidade a tocar e o tempo máximo de espera. Um arquivo longo pede limites e reprodução diferentes de uma frase curta. Nas duas situações a próxima dificuldade será o que fazer quando uma ponta produz mais depressa do que a outra consegue ler.

---

[Voltar ao último aviso lido](04%20-%20Voltar%20ao%20%C3%BAltimo%20aviso%20lido.md) · [Sumário](Sum%C3%A1rio.md) · [Quando a tela não acompanha](06%20-%20Quando%20a%20tela%20n%C3%A3o%20acompanha.md)
