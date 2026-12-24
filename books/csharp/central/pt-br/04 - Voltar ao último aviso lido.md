# 4. Voltar ao último aviso lido

Bia viu a pergunta aparecer na conversa. O sinal caiu antes da resposta. Quando o serviço voltar, Bia sabe uma coisa que a central talvez não saiba. Até que linha a tela chegou?

Na primeira conexão, a central enviou um número no campo `id` de cada evento. Ao reabrir o fluxo, esse número pode retornar no cabeçalho `Last-Event-ID`. O [procedimento de reconexão do EventSource](https://html.spec.whatwg.org/multipage/server-sent-events.html) descreve o comportamento do navegador. Para testar o servidor em C#, vamos construir o cabeçalho explicitamente.

## Transforme a frase em um intervalo

“Recebi até 1” pede as posições **maiores** que 1. Incluir a posição 1 de novo muda a conversa. Escreva os resultados esperados para quatro entradas. Sem cabeçalho, o exercício começa do zero. Com 1, recebe 2 e 3. Com 3, não há novidades. Com um número negativo, a central rejeita a solicitação.

Em `aulas/04.cs` faça a entrada chegar a uma rota diferente da anterior. A fita já está pronta e a resposta termina depois de entregar o lote. Assim conseguimos comparar os números e os textos que o cliente realmente interpretou. A rota aceita só algarismos decimais no intervalo de 0 a 3. Também testaremos 4 e uma letra. Manter a conexão aberta depois dessa recuperação exige uma passagem cuidadosa para os avisos futuros. Aplique o mesmo raciocínio no capítulo 12. Lá faremos a passagem da consulta aos avisos novos por SignalR. Nesta aula a resposta SSE continua sendo um lote finito.

## Uma linha em branco no meio da mensagem

A atendente quer registrar uma nota em que o próprio texto contém linhas parecidas com instruções do protocolo. Imagine uma fala com o número 4 e este conteúdo.

```text
Anote

id: 99
data: balcão
```

Se colarmos esse texto depois de um único `data:`, o que a linha vazia fará? O leitor pode encerrar a primeira fala e abrir outra com o número 99. Guardar esse número como posição de retorno faria Bia pular parte da conversa. O formato [prevê uma linha de dados por linha do texto](https://html.spec.whatwg.org/multipage/server-sent-events.html#event-stream-interpretation). Até a linha vazia precisa ser representada como dado.

No ASP.NET Core 10, [`TypedResults.ServerSentEvents`](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.http.typedresults.serversentevents?view=aspnetcore-10.0) recebe uma sequência de itens. Cada `SseItem<string>` separa o identificador do texto. `ToAsyncEnumerable` adapta a coleção já disponível ao formato esperado pela API. A adaptação por si só não aguarda novas mensagens. A rota `/nota` isola o exercício de formatação. A sala de `/retomar` continua com três mensagens.

```csharp
using System.Globalization;
using System.Net.ServerSentEvents;

static partial class Central
{
    static IResult Enviar(IEnumerable<Mensagem> mensagens)
    {
        var eventos = mensagens.Select(m => new SseItem<string>(m.Texto)
        {
            EventId = m.Posicao.ToString(CultureInfo.InvariantCulture)
        });
        return TypedResults.ServerSentEvents<string>(eventos.ToAsyncEnumerable());
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        await using var app = Servidor();
        app.MapGet("/retomar", IResult (HttpRequest req) =>
        {
            string inicio = req.Headers["Last-Event-ID"].ToString();
            if (inicio == "") inicio = "0";
            if (!long.TryParse(inicio, NumberStyles.None, CultureInfo.InvariantCulture, out var p) || p > 3)
                return Results.BadRequest();
            return Enviar(Historico.Where(m => m.Sala == "azul" && (erro ? m.Posicao >= p : m.Posicao > p)));
        });
        var nota = new Mensagem("azul", 4, "Anote\n\nid: 99\ndata: balcão");
        app.MapGet("/nota", () => Enviar([nota]));
        using var http = await Cliente(app);
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(8));

        async Task<List<(string Id, string Texto)>> LerEventos(string caminho, string? ultimo = null)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, caminho);
            if (ultimo is not null) req.Headers.Add("Last-Event-ID", ultimo);
            using var r = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, prazo.Token);
            r.EnsureSuccessStatusCode();
            Exigir(r.Content.Headers.ContentType?.MediaType == "text/event-stream", "tipo de resposta");
            using var corpo = await r.Content.ReadAsStreamAsync(prazo.Token);
            var lidos = new List<(string, string)>();
            await foreach (var item in SseParser.Create(corpo).EnumerateAsync(prazo.Token))
                lidos.Add((item.EventId ?? "", item.Data));
            return lidos;
        }

        var notaLida = await LerEventos("/nota");
        Exigir(notaLida.SequenceEqual([("4", nota.Texto)]), "nota dividida");
        using var manual = new MemoryStream(Encoding.UTF8.GetBytes(Evento(nota)));
        var partes = await SseParser.Create(manual).EnumerateAsync(prazo.Token).ToListAsync(prazo.Token);
        Exigir(partes.Count == 2 && partes[1].EventId == "99", "controle manual");
        Console.WriteLine($"eventos na nota={notaLida.Count} no controle manual={partes.Count}");

        var todas = await LerEventos("/retomar");
        var noFim = await LerEventos("/retomar", "3");
        var faltantes = await LerEventos("/retomar", "1");
        foreach (var item in faltantes) Console.WriteLine($"{item.Id} {item.Texto}");
        foreach (var valor in new[] { "-1", "4", "x" })
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "/retomar");
            req.Headers.Add("Last-Event-ID", valor);
            using var invalido = await http.SendAsync(req, prazo.Token);
            Exigir((int)invalido.StatusCode == 400, "posição inválida");
        }
        Exigir(todas.SequenceEqual([("1", "Onde ficou a caixa?"), ("2", "Na portaria."),
                                    ("3", "Peça a ficha 27.")]) && noFim.Count == 0 &&
               faltantes.SequenceEqual([("2", "Na portaria."), ("3", "Peça a ficha 27.")]),
               "retomada duplicada");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

A saída correta contém `Na portaria.` e `Peça a ficha 27.` com seus respectivos números. O modo defeituoso inclui também a pergunta. Uma tela pode remover a duplicata. A consulta ainda consumiria dados e, se o cliente disparasse um som a cada entrega, produziria um aviso a mais.

Compare agora `eventos na nota=1 no controle manual=2`. Nos dois casos, o [`SseParser`](https://learn.microsoft.com/dotnet/api/system.net.serversentevents.sseparser.create?view=net-10.0) lê os bytes como eventos. Para a rota real do exercício, a prova exige uma única mensagem com o número 4 e todo o texto, inclusive a linha vazia. No controle, aplicamos o formatador simplificado da aula 03 à mesma nota apenas em memória. O segundo evento ganha o número 99. A diferença ensina por que conferir uma string construída pelo mesmo formatador nas duas pontas deixaria passar o problema.

O cliente de ensaio acumula a lista para comparar o lote finito. Num fluxo contínuo, aplique cada item à medida que chegar e mantenha um limite para o que ainda espera processamento. Ler com `SseParser` também não abre uma conexão nova quando a anterior termina. Esta prova constrói a próxima requisição de propósito.

## Que posição merece ser guardada?

O navegador pode ter interpretado um evento enquanto a aplicação ainda tenta gravar o texto em seu armazenamento. O último identificador recebido pelo protocolo e o último efeito persistido pelo cliente podem estar em pontos diferentes. Se a interface precisa continuar depois de fechar a aba, guarde o conteúdo e a posição de forma coerente. Avançar a posição antes de salvar a mensagem cria uma janela de perda.

No laboratório só existe uma conversa disponível nessa rota. No serviço real, autorize a pessoa para a sala a cada retomada. Um cursor recebido informa a posição declarada. Ele não dá acesso aos dados. O identificador precisa ter significado dentro da conversa correta e do período de retenção disponível.

## A mensagem mais antiga já saiu do arquivo

O cliente trouxe 19. O servidor conserva a partir de 30. Começar silenciosamente em 30 criaria um buraco de dez posições. Uma solução é informar que a retomada incremental expirou e oferecer uma nova fotografia consistente da conversa disponível. Em um placar atualizado por totais, essa fotografia pode bastar. Em um atendimento que exige o conteúdo exato do histórico, informe a perda ou busque o arquivo de longa duração.

Até aqui o servidor fala sempre pela mesma resposta e o cliente escreve por outros pedidos. Agora vamos colocar as duas direções em uma só conexão.

---

[Um aviso por vez com SSE](03%20-%20Um%20aviso%20por%20vez%20com%20SSE.md) · [Sumário](Sum%C3%A1rio.md) · [Duas direções no mesmo fio](05%20-%20Duas%20dire%C3%A7%C3%B5es%20no%20mesmo%20fio.md)
