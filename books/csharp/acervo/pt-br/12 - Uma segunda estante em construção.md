# 12. Uma segunda estante em construção

A equipe decide usar a receita nova. Refazer todas as etiquetas leva uma tarde. No meio do trabalho chega uma correção ao mapa da ponte. Quando as duas estantes tiverem quatro fichas cada, como saber se a nova guardou essa correção?

## Dê uma origem às fichas

Até aqui a lista em C# bastava para repetir os exemplos. Agora precisamos lembrar duas versões do mapa ao mesmo tempo. Use no PostgreSQL um diário em que cada linha recebe a próxima versão global, o código e uma ficha inteira. Um único escritor confirma as linhas em ordem. Não há exclusões neste ensaio.

Para descobrir o estado na versão 4, filtre primeiro `v <= 4`. Dentro de cada código, ordene as versões da maior para a menor. `distinct on` conserva a primeira linha de cada grupo. Inverter filtro e escolha faria o mapa desaparecer se sua versão mais recente fosse 5 e só depois aplicássemos o corte.

## Congele o recorte, permita a escrita

A [reindexação](https://docs.opensearch.org/latest/api-reference/document-apis/reindex/) pode copiar documentos entre índices. Escolhemos reconstruir a partir do diário porque ele também permite conferir o destino com uma fonte independente.

Em `aulas/12.cs` marque o corte 4. Registre a revisão 5 antes de terminar a cópia. O atraso é proposital e independe da velocidade do computador. Aplique ao destino as fichas cuja última revisão esteja depois do corte. Confira o que a pesquisa enxerga após cada atualização.

```csharp
static partial class Acervo
{
    static Task<int> Registrar(NpgsqlConnection db, int v, Ficha f) =>
        Alterar(db, "insert into diario values ($1,$2,$3::jsonb)", v, f.codigo, JsonSerializer.Serialize(f));

    static async Task<List<(int v, Ficha f)>> Ler(NpgsqlConnection db, int ate)
    {
        await using var cmd = Comando(db, """
            select distinct on (codigo) v, ficha::text from diario
             where v <= $1 order by codigo, v desc
            """, ate);
        await using var dados = await cmd.ExecuteReaderAsync();
        var lista = new List<(int, Ficha)>();
        while (await dados.ReadAsync())
            lista.Add((dados.GetInt32(0), JsonSerializer.Deserialize<Ficha>(dados.GetString(1))!));
        return lista;
    }
    static async Task Copiar(NpgsqlConnection db, string nome, int de, int ate)
    {
        foreach (var (v, f) in await Ler(db, ate))
        {
            if (v <= de) continue;
            var resposta = await Projetar(nome, f, v);
            if ((int?)resposta["status"] == 409)
            {
                var salvo = await Enviar("GET", $"{nome}/_doc/{f.codigo}");
                if ((long)salvo["_version"]! != v || salvo["_source"]!.Deserialize<Ficha>() != f)
                    throw new InvalidDataException("versão ou conteúdo diferente");
            }
            else Exigir(resposta["error"] == null, "versão recusada");
        }
        await Enviar("POST", nome + "/_refresh");
    }
    static async Task<bool> Igual(NpgsqlConnection db, string nome)
    {
        var faltam = (await Ler(db, int.MaxValue)).ToDictionary(x => x.f.codigo, StringComparer.Ordinal);
        int esperado = faltam.Count;
        var aberto = await Enviar("POST", nome +
            "/_search/point_in_time?keep_alive=1m&allow_partial_pit_creation=false");
        var id = (string)aberto["pit_id"]!;
        JsonNode? cursor = null;
        try
        {
            do
            {
                var corpo = new JsonObject {
                    ["pit"] = new JsonObject { ["id"] = id, ["keep_alive"] = "1m" },
                    ["sort"] = new JsonArray("codigo"), ["size"] = 2,
                    ["version"] = true, ["track_total_hits"] = true
                };
                if (cursor != null) corpo["search_after"] = cursor;
                var doc = await Enviar("POST", "_search?allow_partial_search_results=false", corpo);
                id = (string?)doc["pit_id"] ?? id;
                var total = doc["hits"]!["total"]!;
                if ((bool)doc["timed_out"]! || (string?)total["relation"] != "eq" ||
                    (long)total["value"]! != esperado) return false;
                var pagina = doc["hits"]!["hits"]!.AsArray();
                if (pagina.Count == 0) return faltam.Count == 0;
                foreach (var item in pagina)
                    if (!faltam.Remove(Id(item), out var linha) ||
                        (long)item!["_version"]! != linha.v ||
                        item["_source"]!.Deserialize<Ficha>() != linha.f) return false;
                cursor = pagina.Last()!["sort"]!.DeepClone();
            } while (faltam.Count > 0);
            return true;
        }
        finally
        {
            await Enviar("DELETE", "_search/point_in_time", new { pit_id = new[] { id } });
        }
    }
    static async Task Preparar(NpgsqlConnection db, bool atrasar = false)
    {
        await Alterar(db, "drop table if exists diario; create table diario(v int primary key, codigo text, ficha jsonb)");
        for (var i = 0; i < bairro.Length; i++) await Registrar(db, i + 1, bairro[i]);
        await Novo("antiga", Modelo(false));
        await Novo("nova", Modelo());
        await Copiar(db, "antiga", 0, 4);
        await Registrar(db, 5, bairro[2] with { descricao = "Ponte do cais" });
        await Copiar(db, "nova", 0, 4);
        await Copiar(db, "antiga", 4, 5);
        if (!atrasar) await Copiar(db, "nova", 4, 5);
    }
    public static async Task Aula12(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db, erro);
        await Novo("retomada", Modelo());
        await Projetar("retomada", bairro[0], 1);
        await Copiar(db, "retomada", 0, 5);
        if (!await Igual(db, "retomada")) throw new Exception("repetição incompleta");
        await Novo("conflito", Modelo());
        await Projetar("conflito", bairro[0] with { titulo = "Outra praça" }, 1);
        try { await Copiar(db, "conflito", 0, 5); throw new Exception("aceitou conflito"); }
        catch (InvalidDataException e) when (e.Message == "versão ou conteúdo diferente") {}
        var ok = await Igual(db, "nova");
        Console.WriteLine($"antiga={await Igual(db,"antiga")} nova={ok}");
        Exigir(ok && await Igual(db, "antiga"), "alcançar a correção pendente");

        await using var ensaio = await db.BeginTransactionAsync();
        await Novo("folhas", Modelo());
        try
        {
            for (int v = 6; v <= 21; v++)
                await Registrar(db, v, new Ficha($"P-{v:D2}", "Foto", "Rua"));
            await Copiar(db, "folhas", 0, 21);
            Exigir(await Igual(db, "folhas"), "vinte fichas");
            var sobra = new Ficha("Z-99", "Outra", "Rua");
            await Projetar("folhas", sobra, 22);
            await Enviar("POST", "folhas/_refresh");
            Exigir(!await Igual(db, "folhas"), "sobra na última página");
            await Registrar(db, 22, sobra);
            Exigir(await Igual(db, "folhas"), "última página incompleta");
            Console.WriteLine("20 iguais, sobra recusada, 21 iguais");
        }
        finally
        {
            await ensaio.RollbackAsync();
            await Enviar("DELETE", "folhas");
        }
    }
}
```

```bash
docker compose run --rm -T dev bash montar 12 aula
docker compose run --rm -T dev bash montar 12 erro

./m aula 12
./m erro 12
docker compose run --rm -T dev bash validar 12
```

## A primeira ficha já foi aceita

O destino recebeu F-01 e a cópia parou antes de marcar o avanço. Em `retomada`, a primeira gravação simula esse prefixo. Reinicie a faixa do zero. No `409`, procure o documento pelo código, confira a versão externa e compare a ficha inteira. Só a concordância das duas provas permite seguir. Uma versão superior à solicitada também exige investigação neste roteiro.

Em `conflito` preservamos versão e código e trocamos o título. Ignorar todo `409` levaria adiante o título errado. Queremos parar na primeira diferença. Esta comparação cobre o contrato de `Ficha` da aula. Ela não se destina a comparar a representação textual de dois arquivos JSON.

## Verifique o mapa sem usar o motor

```bash
docker compose exec -T db psql -U postgres -d fichas -v ON_ERROR_STOP=1 -c "select v,codigo,ficha->>'descricao' from diario order by v"
./m sql -c "select v,codigo,ficha->>'descricao' from diario order by v"
```

M-03 aparece nas versões 3 e 5. Na última a descrição é “Ponte do cais”. Sem a segunda passagem, `antiga=True nova=False`. Os dois índices têm quatro documentos. `Igual` ordena por código e confere identidade, versão e conteúdo. A comparação inclui a carta de acesso restrito. Este é um controle interno da cópia inteira. A consulta pública da aula 07 continua protegida pelo filtro de visibilidade.

## A vigésima primeira ficha muda o veredito

Imagine consultar uma página de vinte fichas e comparar cada uma com o diário de vinte. O índice contém ainda Z-99, uma sobra que aparece depois de todas as demais na ordenação. Que veredito daria o teste de uma só página? O tamanho e as vinte comparações estariam corretos.

Em `Igual`, abrimos um [PIT com paginação por `search_after`](https://docs.opensearch.org/latest/search-plugins/searching-data/point-in-time/) e pedimos duas fichas por vez para exercitar a passagem entre páginas mesmo no cenário mínimo. Com [`track_total_hits`](https://docs.opensearch.org/latest/api-reference/search-apis/search/) pedimos o total exato. A relação `eq` confirma que o número representa igualdade. Um limite inferior seria insuficiente para aprovar a troca.

O total permite rejeitar a sobra cedo. Para detectar a troca de um mapa por outro mantendo o total, criamos um dicionário das fichas que faltam conferir. Cada acerto remove uma entrada. Um código desconhecido ou já visitado não tem entrada para remover. Para o código presente, conferimos ainda a versão e a ficha desserializada. Só aprovamos a candidata quando o dicionário esvazia. Essa comparação evita depender de o PostgreSQL e o OpenSearch ordenarem textos da mesma maneira.

Repita `./m aula 12` e localize `20 iguais, sobra recusada, 21 iguais`. A montagem acrescenta dezesseis códigos aos quatro iniciais. Primeiro deixamos Z-99 só no índice `folhas`. Depois acrescentamos a mesma versão ao diário, sem mexer no índice. Agora a décima primeira página precisa entregar um item. No fim, desfazemos os acréscimos no PostgreSQL e removemos o índice de treino separadamente. A reversão no banco não alcançaria o motor de busca.

Na cópia de estudo, retire apenas `|| (long)total["value"]! != esperado` da condição, preservando a checagem da relação. O laço encerrará assim que eliminar os vinte itens do dicionário e deixará passar a sobra. Procure `FALHA 12 sobra na última página` e restaure a comparação. O dicionário ainda ocupa memória proporcional à fonte. Para volumes muito grandes, outra saída é percorrer duas sequências com uma ordenação idêntica comprovada. O PIT estabiliza apenas a leitura no motor. A coordenação do corte com o diário continua a cargo de quem faz a troca.

## Qual é a condição escondida?

Se dois escritores recebessem números antes de confirmar, o 5 poderia aparecer antes do 4. Avançar o marcador ao maior número visto poderia deixar uma lacuna permanente. Aqui garantimos a ordem pelo escritor único. Para aceitar vários, desenhe uma fronteira de confirmação confiável ou use um fluxo que represente a ordem confirmada e uma reconciliação. O relógio de cada computador não resolve essa disputa.

---

[Três buscas para julgar uma mudança](11%20-%20Tr%C3%AAs%20buscas%20para%20julgar%20uma%20mudan%C3%A7a.md) · [Sumário](Sum%C3%A1rio.md) · [Trocar o índice de portas abertas](13%20-%20Trocar%20o%20%C3%ADndice%20de%20portas%20abertas.md)
