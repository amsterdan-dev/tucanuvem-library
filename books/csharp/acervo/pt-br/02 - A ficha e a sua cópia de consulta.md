# 2. A ficha e a sua cópia de consulta

A atendente salva uma ficha. Abre o detalhe pelo número que acabou de receber e lê “Praça”. Volta à listagem. A ficha sumiu.

Joana tem razão para estranhar. Antes de mandar a atendente repetir o cadastro, precisamos descobrir se perdemos a escrita ou se consultamos uma vista que ainda não a enxerga.

## Faça duas perguntas ao mesmo serviço

Uma ficha tem um número estável. Quem conhece esse número pode pedir diretamente o documento ao OpenSearch com [GET por identificador](https://docs.opensearch.org/latest/api-reference/document-apis/get-documents/). Quem procura palavras depende das estruturas preparadas para a busca. A operação chamada **refresh** torna as alterações disponíveis para novas pesquisas.

Vamos separar de propósito os dois momentos. Crie `vista` com um fragmento principal, sem cópias extras e com atualização periódica desativada. Um fragmento, ou *shard*, é uma parte do índice que pode atender uma busca. Nessa bancada, deixar tudo junto elimina a distribuição como explicação para o resultado.

## Construa o cliente em aulas/02.cs

Monte primeiro `Enviar`. O cliente vive enquanto o programa está em execução. Cada requisição e resposta é liberada depois do uso. O endereço `busca` é resolvido dentro da rede do Compose. Use um objeto para JSON normal. A exceção para linhas de texto será usada na importação em lote.

No primeiro ensaio o índice ainda não existe. Aceite 404 ao limpar esse nome específico. Se o servidor recusar a gravação, queremos ver a falha. Evite transformar todo erro HTTP em uma lista vazia.

```csharp
static partial class Acervo
{
    static readonly HttpClient motor = new() { BaseAddress = new Uri("http://busca:9200/") };
    static async Task<JsonNode> Enviar(string verbo, string rota, object? corpo = null,
        int? tolerar = null)
    {
        using var req = new HttpRequestMessage(new HttpMethod(verbo), rota);
        if (corpo is string linhas)
            req.Content = new StringContent(linhas, Encoding.UTF8, "application/x-ndjson");
        else if (corpo != null) req.Content = JsonContent.Create(corpo);
        using var res = await motor.SendAsync(req);
        var doc = JsonNode.Parse(await res.Content.ReadAsStringAsync())!;
        if ((int)res.StatusCode != tolerar) res.EnsureSuccessStatusCode();
        return doc;
    }
    static async Task Novo(string nome, object? modelo = null)
    {
        await Enviar("DELETE", nome, tolerar: 404);
        await Enviar("PUT", nome, modelo ?? new { settings = new {
            number_of_shards = 1, number_of_replicas = 0, refresh_interval = "-1" } });
    }
    static async Task<JsonArray> Buscar(string nome, object corpo)
    {
        var dados = await Enviar("POST", nome + "/_search?allow_partial_search_results=false", corpo);
        Exigir(!dados["timed_out"]!.GetValue<bool>(), "tempo de busca");
        return dados["hits"]!["hits"]!.AsArray();
    }
    public static async Task Aula02(bool erro, string[] args)
    {
        await Novo("vista");
        await Enviar("PUT", "vista/_doc/7", new { titulo = "Praça" });
        var original = await Enviar("GET", "vista/_doc/7");
        int antes = (await Buscar("vista", new { })).Count;
        if (!erro) await Enviar("POST", "vista/_refresh");
        int depois = (await Buscar("vista", new { })).Count;
        Console.WriteLine($"por id={original["found"]} pesquisa={antes}->{depois}");
        if (!(bool)original["found"]! || antes != 0 || (erro && depois != 0))
            throw new Exception("controle da vista inicial");
        Exigir(depois == 1, "atualizar a vista");
    }
}
```

## Preveja os dois números

O corpo vazio de `_search` admite todas as fichas. Assim, uma diferença de grafia não explica a ausência. Anote o que deve mudar entre as duas leituras e execute.

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

A execução corrigida imprime `por id=true pesquisa=0->1`. Sem atualizar a vista, a contagem permanece em zero. Guarde a distinção. Uma consulta pelo número comprova que aquele documento pode ser obtido. Uma consulta à listagem testa outra garantia.

## Quanto tempo é aceitável?

O [refresh explícito](https://docs.opensearch.org/latest/api-reference/index-apis/refresh/) custa trabalho. Forçá-lo para cada linha de um arquivo grande cria muitos segmentos pequenos que depois precisarão ser combinados. Aqui o usamos como fronteira observável. Na aplicação, agrupe as gravações e decida se a interface precisa de uma confirmação de visibilidade. Esperar pelo próximo ciclo automático só faz sentido se ele estiver habilitado ou houver outra fonte de atualização.

Em um cadastro de associados, você pode abrir o detalhe pela chave retornada na gravação e informar que a busca está atualizando. Antes de escolher essa solução pergunte o que acontece quando outra pessoa precisa encontrar o novo cadastro imediatamente.

---

[A busca que não encontra a praça](01%20-%20A%20busca%20que%20n%C3%A3o%20encontra%20a%20pra%C3%A7a.md) · [Sumário](Sum%C3%A1rio.md) · [Como a palavra vira uma pista](03%20-%20Como%20a%20palavra%20vira%20uma%20pista.md)
