# 4. Voltar ao último aviso lido

Bia viu a pergunta aparecer na conversa. O sinal caiu antes da resposta. Quando o serviço voltar, Bia sabe uma coisa que a central talvez não saiba. Até que linha a tela chegou?

Na primeira conexão, a central enviou um número no campo `id` de cada evento. Ao reabrir o fluxo, esse número pode retornar no cabeçalho `Last-Event-ID`. O [procedimento de reconexão do EventSource](https://html.spec.whatwg.org/multipage/server-sent-events.html) descreve o comportamento do navegador. Para testar o servidor em C#, vamos construir o cabeçalho explicitamente.

## Transforme a frase em um intervalo

“Recebi até 1” pede as posições **maiores** que 1. Incluir a posição 1 de novo muda a conversa. Escreva os resultados esperados para quatro entradas. Sem cabeçalho, o exercício começa do zero. Com 1, recebe 2 e 3. Com 3, não há novidades. Com um número negativo, a central rejeita a solicitação.

Em `aulas/04.cs` faça a entrada chegar a uma rota diferente da anterior. A fita já está pronta e a resposta termina depois de entregar o lote. Assim conseguimos comparar todos os eventos, inclusive as linhas vazias. Manter a conexão aberta depois dessa recuperação exige uma passagem cuidadosa para os avisos futuros. Voltaremos a ela no capítulo 12.

```csharp
static partial class Central
{
    public static async Task Aula04(bool erro, string[] args)
    {
        await using var app = Servidor();
        app.MapGet("/retomar", async (HttpContext ctx) =>
        {
            string inicio = ctx.Request.Headers["Last-Event-ID"].ToString();
            if (inicio == "") inicio = "0";
            if (!long.TryParse(inicio, out var p) || p < 0 || p > 3)
            {
                ctx.Response.StatusCode = 400;
                return;
            }
            ctx.Response.ContentType = "text/event-stream";
            foreach (var m in Historico.Where(m => m.Sala == "azul" && (erro ? m.Posicao >= p : m.Posicao > p)))
                await ctx.Response.WriteAsync(Evento(m));
        });
        using var http = await Cliente(app);
        var desdeInicio = await http.GetStringAsync("/retomar");
        http.DefaultRequestHeaders.Add("Last-Event-ID", "3");
        var noFim = await http.GetStringAsync("/retomar");
        bool limites = desdeInicio == string.Concat(Historico.Take(3).Select(m => Evento(m))) && noFim == "";
        http.DefaultRequestHeaders.Remove("Last-Event-ID");
        http.DefaultRequestHeaders.Add("Last-Event-ID", "1");
        var texto = await http.GetStringAsync("/retomar");
        http.DefaultRequestHeaders.Remove("Last-Event-ID");
        http.DefaultRequestHeaders.Add("Last-Event-ID", "-1");
        using var invalido = await http.GetAsync("/retomar");
        Console.WriteLine(texto.TrimEnd());
        Exigir(limites && texto == Evento(Historico[1]) + Evento(Historico[2]) &&
            (int)invalido.StatusCode == 400, "retomada duplicada");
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

## Que posição merece ser guardada?

O navegador pode ter interpretado um evento enquanto a aplicação ainda tenta gravar o texto em seu armazenamento. O último identificador recebido pelo protocolo e o último efeito persistido pelo cliente podem estar em pontos diferentes. Se a interface precisa continuar depois de fechar a aba, guarde o conteúdo e a posição de forma coerente. Avançar a posição antes de salvar a mensagem cria uma janela de perda.

No laboratório só existe uma conversa disponível nessa rota. No serviço real, autorize a pessoa para a sala a cada retomada. Um cursor recebido informa a posição declarada. Ele não dá acesso aos dados. O identificador precisa ter significado dentro da conversa correta e do período de retenção disponível.

## A mensagem mais antiga já saiu do arquivo

O cliente trouxe 19. O servidor conserva a partir de 30. Começar silenciosamente em 30 criaria um buraco de dez posições. Uma solução é informar que a retomada incremental expirou e oferecer uma nova fotografia consistente da conversa disponível. Em um placar atualizado por totais, essa fotografia pode bastar. Em um atendimento que exige o conteúdo exato do histórico, informe a perda ou busque o arquivo de longa duração.

Até aqui o servidor fala sempre pela mesma resposta e o cliente escreve por outros pedidos. Agora vamos colocar as duas direções em uma só conexão.

---

[Um aviso por vez com SSE](03%20-%20Um%20aviso%20por%20vez%20com%20SSE.md) · [Sumário](Sum%C3%A1rio.md) · [Duas direções no mesmo fio](05%20-%20Duas%20dire%C3%A7%C3%B5es%20no%20mesmo%20fio.md)
