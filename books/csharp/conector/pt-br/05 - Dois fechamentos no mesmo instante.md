# 5. Dois fechamentos no mesmo instante

O caixa precisa listar as três vendas confirmadas. A tela só comporta duas por vez. Na primeira página surgem os papéis 1 e 3. A segunda está vazia. Onde foi parar o papel 4?

## Trace a fronteira com um lápis

Ordene o diário pelo minuto. Risque a venda 2 porque o filtro pede apenas as confirmadas. Agora marque o limite depois da segunda venda visível.

| Papel | Minuto | Página esperada |
| ---: | ---: | ---: |
| 1 | 600 | 1 |
| 3 | 610 | 1 |
| 4 | 610 | 2 |

O cliente pode pedir “a partir da terceira posição”. Isso funciona na folha parada. Em uma lista viva, a remoção de um item no início desloca todos os seguintes. O banco ainda pode gastar trabalho percorrendo o trecho descartado. Outra opção é levar uma indicação do ponto onde paramos, chamada cursor.

Se ele guardar apenas o minuto 610, buscar minutos posteriores elimina o papel 4. Trocar `>` por `>=` traz o 3 de novo. O que identifica o corte é o par (610, 3). Tudo o que vem depois tem minuto maior **ou** mesmo minuto e identificação maior.

## Faça o servidor produzir a continuação

Em `aulas/05.cs`, mantenha a ordem crescente por minuto e identificação e aceite filtro de confirmação e limite. Repare por que pedimos um item além do tamanho escolhido. Essa linha adicional diz se existe outra página. Ela não pertence ainda à resposta atual.

```csharp
static partial class Conector
{
    record Pagina(int[] Itens, string? Proxima);
    static void Listar(WebApplication app, bool pular = false)
    {
        app.MapGet("/v1/vendas", (int limite, bool confirmada, int? minuto, int? id) =>
        {
            if (limite is < 1 or > 50 || minuto.HasValue != id.HasValue)
                return Results.Problem(statusCode: 400, title: "Limite ou posição inválida");
            var fatia = Diario.Where(v => v.Confirmada == confirmada)
                .Where(v => minuto is null || v.Minuto > minuto ||
                            (!pular && v.Minuto == minuto && v.Id > id))
                .OrderBy(v => v.Minuto).ThenBy(v => v.Id).Take(limite + 1).ToArray();
            var visiveis = fatia.Take(limite).ToArray();
            string? proxima = null;
            if (fatia.Length > limite)
            {
                var fim = visiveis[^1];
                proxima = $"/v1/vendas?limite={limite}&confirmada={confirmada}&minuto={fim.Minuto}&id={fim.Id}";
            }
            return Results.Ok(new Pagina(visiveis.Select(v => v.Id).ToArray(), proxima));
        });
    }

    public static async Task Aula05(bool erro, string[] args)
    {
        await using var app = Servidor();
        Listar(app, erro);
        using var http = await Cliente(app);
        List<int> ids = [];
        string? url = "/v1/vendas?limite=2&confirmada=true";
        while (url is not null)
        {
            var pagina = (await http.GetFromJsonAsync<Pagina>(url))!;
            ids.AddRange(pagina.Itens);
            url = pagina.Proxima;
            if (ids.Count > Diario.Length) throw new Exception("ciclo");
        }
        using var ruim = await http.GetAsync("/v1/vendas?limite=0&confirmada=true");
        if (ruim.StatusCode != HttpStatusCode.BadRequest) throw new Exception("limite");
        Console.WriteLine($"vendas={string.Join(',', ids)}");
        Exigir(ids.SequenceEqual([1, 3, 4]), "empate perdido");
    }
}
```

O próximo endereço usa o último item **entregue**. Se usássemos o item extra para montar o cursor, o consumidor perderia justamente o que acabou de descobrir que existia. O cliente segue o endereço, sem precisar reconstruir a regra de desempate. A rota rejeita um limite fora de 1 a 50 e exige as duas partes da posição juntas.

```bash
docker compose run --rm -T dev bash montar 05 aula
docker compose run --rm -T dev bash montar 05 erro

./m aula 05
./m erro 05
docker compose run --rm -T dev bash validar 05
```

A versão que deixa apenas o minuto avançar imprime `vendas=1,3`. A outra produz `vendas=1,3,4`. Conferir o comprimento de cada página separadamente não pegaria uma venda duplicada no lugar de outra. Por isso a prova compara os identificadores em ordem.

## Até onde essa ordem protege

O [guia de paginação do EF Core](https://learn.microsoft.com/en-us/ef/core/querying/pagination) explica a necessidade de uma ordem que desfaça todos os empates. Em uma tabela grande, avalie um índice compatível com o filtro e a ordenação. Se oferecer ordenação decrescente, inverta também o sentido da comparação do cursor. Aceite uma lista limitada de critérios. Cada combinação prometida aumenta o custo de testar e de escolher índices.

Nosso diário é fixo e os parâmetros são visíveis. Em uma API com vários parceiros, refaça a autorização em toda chamada. Para entregar um retrato imutável, vincule a continuação à consulta, à versão dos dados e ao parceiro. Um cursor não congela alterações. Um registro que passe de pendente a confirmado atrás do corte pode ficar fora desta passagem.

**Experimento.** Um aplicativo ordena mensagens pela hora da última edição. Uma mensagem da primeira página é editada e ganha uma hora posterior ao corte. Ela pode voltar a aparecer?

**Conferência.** Sim. Mesmo com identificador único, a chave de ordenação mudou. Se nenhuma repetição for aceitável, escolha uma sequência estável ou uma versão congelada. Guardar os identificadores vistos no cliente pode esconder uma repetição, mas não recupera uma ausência.

---

[Quando o mesmo número muda de sentido](04%20-%20Quando%20o%20mesmo%20n%C3%BAmero%20muda%20de%20sentido.md) · [Sumário](Sum%C3%A1rio.md) · [Cada parceiro no seu ritmo](06%20-%20Cada%20parceiro%20no%20seu%20ritmo.md)
