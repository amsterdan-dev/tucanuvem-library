# 5. Duas vendas no mesmo instante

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
        app.MapGet("/ciclo", () => Results.Ok(new Pagina([], "/ciclo")));
        int visitas = 0;
        app.MapGet("/desvio", () => Results.Ok(new Pagina([], "/outra")));
        app.MapGet("/mudou", () => Results.Redirect("/outra"));
        app.MapGet("/outra", () =>
        {
            Interlocked.Increment(ref visitas);
            return Results.Ok(new Pagina([], null));
        });
        using var http = await Cliente(app);
        async Task<List<int>> Percorrer(string? url, List<Pagina>? paginas = null)
        {
            using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var vistas = new HashSet<string>(StringComparer.Ordinal);
            List<int> resultado = [];
            while (url is not null)
            {
                if (!vistas.Add(url)) throw new InvalidDataException("ciclo");
                // A tela escolhe a primeira rota. Todas as demais vêm da resposta.
                if (vistas.Count > 1 && !url.StartsWith("/v1/vendas?", StringComparison.Ordinal))
                    throw new InvalidDataException("continuação fora do contrato");
                if (vistas.Count > Diario.Length + 1) throw new InvalidDataException("páginas demais");
                var pagina = (await http.GetFromJsonAsync<Pagina>(url, prazo.Token))!;
                paginas?.Add(pagina);
                resultado.AddRange(pagina.Itens);
                url = pagina.Proxima;
                if (resultado.Count > Diario.Length) throw new InvalidDataException("itens demais");
            }
            return resultado;
        }
        try { await Percorrer("/desvio"); throw new Exception("seguiu outra rota"); }
        catch (InvalidDataException e) when (e.Message == "continuação fora do contrato") {}
        try { await Percorrer("/mudou"); throw new Exception("seguiu o redirecionamento"); }
        catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.Found) {}
        Exigir(visitas == 0, "destino indevido");
        Console.WriteLine($"visitas fora da consulta={visitas}");
        try { await Percorrer("/ciclo"); throw new Exception("não detectou o ciclo"); }
        catch (InvalidDataException e) when (e.Message == "ciclo") {}
        foreach (var consulta in new[] { "limite=0", "limite=51", "limite=2&minuto=610", "limite=2&id=3" })
        {
            using var ruim = await http.GetAsync("/v1/vendas?confirmada=true&" + consulta);
            if (ruim.StatusCode != HttpStatusCode.BadRequest) throw new Exception("limite ou posição");
        }
        if (!(await Percorrer("/v1/vendas?limite=50&confirmada=false")).SequenceEqual([2]))
            throw new Exception("filtro");
        List<Pagina> paginas = [];
        var ids = await Percorrer("/v1/vendas?limite=2&confirmada=true", paginas);
        Console.WriteLine($"vendas={string.Join(',', ids)}");
        Exigir(ids.SequenceEqual([1, 3, 4]), "empate perdido");
        if (paginas.Count != 2 || !paginas[0].Itens.SequenceEqual([1, 3]) || paginas[0].Proxima is null ||
            !paginas[1].Itens.SequenceEqual([4]) || paginas[1].Proxima != null)
            throw new Exception("limite ou continuação");
        var link = new Uri(http.BaseAddress!, paginas[0].Proxima!);
        var consultaSeguinte = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(link.Query);
        if (consultaSeguinte["limite"] != "2" ||
            !string.Equals(consultaSeguinte["confirmada"], "true", StringComparison.OrdinalIgnoreCase))
            throw new Exception("consulta mudou de limite ou filtro");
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

## Como sair de uma página vazia

O servidor devolve zero vendas e aponta de novo para a mesma página. Quantas chamadas seriam necessárias para o total de vendas ultrapassar quatro? Nenhuma soma de zeros chega lá. Na rota de ensaio `/ciclo`, guardamos o endereço lido e recusamos a segunda visita. O prazo cobre o percurso inteiro, inclusive respostas que mudem de endereço a cada vez. A continuação deste exemplo vem de um servidor local sob nosso controle.

Imagine receber `1,3,4` de uma vez. A lista final estaria certa e a tela ainda teria uma venda a mais do que cabe. Guardamos as páginas dessa consulta para exigir duas respostas. A primeira contém 1 e 3 e aponta para a próxima. A segunda contém só 4 e encerra a lista.

E se a continuação trouxer `limite=50`? Neste diário só resta a venda 4, por isso o resultado visível não muda. Leia no endereço o limite e o filtro com `ParseQuery` para comparar os parâmetros sem depender da posição em que apareceram.

Agora peça só as vendas pendentes, com o limite máximo de 50. O diário deve devolver a venda 2. Se o filtro fosse sempre verdadeiro, a primeira consulta às vendas confirmadas poderia parecer perfeita. Confira também a recusa de 51 e do par incompleto de minuto e identificador.

## Quem escolheu o próximo destino?

A tela pede vendas. Uma página vazia traz `"/outra"` como continuação. Essa resposta chegaria depressa, sem repetir endereço e sem exceder quatro vendas. Qual das verificações anteriores impediria a visita? Agora compare a mesma indicação enviada como cabeçalho `Location` em uma resposta HTTP 302.

Na primeira situação, o nosso laço decide. [`BaseAddress`](https://learn.microsoft.com/dotnet/api/system.net.http.httpclient.baseaddress?view=net-10.0) serve para resolver endereços relativos. Sozinha, essa propriedade não restringe o que passamos ao cliente. A tela escolhe a consulta inicial entre caminhos conhecidos. Para as demais aceitamos apenas o prefixo literal `/v1/vendas?` deste contrato. O ponto de interrogação marca o fim do caminho. Um endereço absoluto ou outra operação fica de fora. Se a API evoluir para várias rotas, uma alternativa é receber apenas o cursor e construir o caminho localmente.

Na segunda situação, a decisão pode acontecer antes de o laço receber a resposta. Em `Base.cs`, o cliente usa [`AllowAutoRedirect = false`](https://learn.microsoft.com/dotnet/api/system.net.http.httpclienthandler.allowautoredirect?view=net-10.0). Assim, o 302 chega à operação de leitura de JSON, que exige sucesso e sinaliza a falha. A [orientação da OWASP para chamadas feitas por servidores](https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html) explica por que controlar redirecionamentos faz parte da escolha do destino.

Na própria bancada, `/desvio` devolve a primeira indicação e `/mudou` devolve a segunda. Repita `./m aula 05`. Procure `visitas fora da consulta=0` e também `vendas=1,3,4`. A recusa de toda continuação falharia na consulta correta. Na cópia de estudo, habilite temporariamente o redirecionamento em `Base.cs` e rode só essa aula. O destino local responderá com uma página válida e o teste acusará `seguiu o redirecionamento`. Restaure `false`.

O conjunto de endereços também ocupa memória. Limitamos a visita a uma página por venda do diário mais uma página de encerramento. Isso interrompe sequências de páginas vazias com endereços sempre diferentes mesmo em uma rede rápida. O orçamento é uma decisão deste cliente. A rota ainda precisa autorizar o parceiro, validar os parâmetros e manter o filtro acordado.

## Até onde essa ordem protege

O [guia de paginação do EF Core](https://learn.microsoft.com/en-us/ef/core/querying/pagination) explica a necessidade de uma ordem que desfaça todos os empates. Em uma tabela grande, avalie um índice compatível com o filtro e a ordenação. Se oferecer ordenação decrescente, inverta também o sentido da comparação do cursor. Aceite uma lista limitada de critérios. Cada combinação prometida aumenta o custo de testar e de escolher índices.

Nosso diário é fixo e os parâmetros são visíveis. Em uma API com vários parceiros, refaça a autorização em toda chamada. Para entregar um retrato imutável, vincule a continuação à consulta, à versão dos dados e ao parceiro. Um cursor não congela alterações. Um registro que passe de pendente a confirmado atrás do corte pode ficar fora desta passagem.

**Experimento.** Um aplicativo ordena mensagens pela hora da última edição. Uma mensagem da primeira página é editada e ganha uma hora posterior ao corte. Ela pode voltar a aparecer?

**Conferência.** Sim. Mesmo com identificador único, a chave de ordenação mudou. Se nenhuma repetição for aceitável, escolha uma sequência estável ou uma versão congelada. Guardar os identificadores vistos no cliente pode esconder uma repetição, mas não recupera uma ausência.

---

[Quando o mesmo número muda de sentido](04%20-%20Quando%20o%20mesmo%20n%C3%BAmero%20muda%20de%20sentido.md) · [Sumário](Sum%C3%A1rio.md) · [Cada parceiro no seu ritmo](06%20-%20Cada%20parceiro%20no%20seu%20ritmo.md)
