static partial class Acervo
{
    static Task<int> Registrar(NpgsqlConnection db, int v, Ficha f) =>
        Alterar(db, "insert into diario values ($1,$2,$3::jsonb)", v, f.codigo, JsonSerializer.Serialize(f));

    static async Task<List<(int v, Ficha f)>> Ler(NpgsqlConnection db, int ate)
    {
        await using var cmd = Comando(db, """
            select distinct on (codigo) v, ficha::text, codigo from diario
             where v <= $1 order by codigo, v desc
            """, ate);
        await using var dados = await cmd.ExecuteReaderAsync();
        var lista = new List<(int, Ficha)>();
        while (await dados.ReadAsync())
        {
            var fonte = JsonNode.Parse(dados.GetString(1))!;
            var f = fonte.Deserialize<Ficha>()!;
            if (f.codigo != dados.GetString(2) || !MesmoConteudo(fonte, f))
                throw new InvalidDataException("ficha inconsistente no diário");
            lista.Add((dados.GetInt32(0), f));
        }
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
                if ((long)salvo["_version"]! != v || !MesmoConteudo(salvo["_source"], f))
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
                if ((bool)doc["timed_out"]! || (string?)total["relation"] != "eq")
                    throw new InvalidDataException("busca incompleta ou total inexato");
                if ((long)total["value"]! != esperado) return false;
                var pagina = doc["hits"]!["hits"]!.AsArray();
                if (pagina.Count == 0) return faltam.Count == 0;
                foreach (var item in pagina)
                    if (!faltam.Remove(Id(item), out var linha) ||
                        (long)item!["_version"]! != linha.v ||
                        !MesmoConteudo(item["_source"], linha.f)) return false;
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
    static async Task ConferirAusencia(NpgsqlConnection db, string campo)
    {
        await Novo("faltante", Modelo());
        var parcial = JsonSerializer.SerializeToNode(bairro[0])!.AsObject();
        if (!parcial.Remove(campo)) throw new Exception("campo de controle inexistente");
        await Enviar("PUT", "faltante/_doc/F-01?version_type=external&version=1", parcial);
        await Copiar(db, "faltante", 1, 5);
        if (await Igual(db, "faltante")) throw new Exception("aceitou ficha incompleta");
        try
        {
            await Copiar(db, "faltante", 0, 5);
            throw new Exception("aceitou repetição incompleta");
        }
        catch (InvalidDataException e) when (e.Message == "versão ou conteúdo diferente") { }

        var doc = await Enviar("POST", "faltante/_search?allow_partial_search_results=false", new {
            query = Publicas(new { match_all = new { } }),
            aggs = new { fotos = new { filter = new { term = new { tipo = "foto" } } } }
        });
        var lista = doc["hits"]!["hits"]!.AsArray();
        int fotos = (int)doc["aggregations"]!["fotos"]!["doc_count"]!;
        Console.WriteLine($"sem {campo}: públicas={lista.Count} fotos={fotos}");
        if ((bool)doc["timed_out"]! || fotos != 1 || lista.Count != (campo == "tipo" ? 3 : 2) ||
            lista.Any(h => Id(h) == "F-01") != (campo == "tipo"))
            throw new Exception("efeito da omissão");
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
        await Novo("revisao", Modelo());
        await Projetar("revisao", bairro[0], 6);
        await Copiar(db, "revisao", 1, 5);
        if (await Igual(db, "revisao")) throw new Exception("aceitou versão diferente");
        try
        {
            await Copiar(db, "revisao", 0, 5);
            throw new Exception("aceitou repetição de versão diferente");
        }
        catch (InvalidDataException e) when (e.Message == "versão ou conteúdo diferente") { }
        Console.WriteLine("mesma ficha, versão 6 recusada");
        await ConferirAusencia(db, "publico");
        await ConferirAusencia(db, "tipo");
        var ok = await Igual(db, "nova");
        bool anterior = await Igual(db, "antiga");
        Console.WriteLine($"antiga={anterior} nova={ok}");
        if (!anterior) throw new Exception("controle da geração antiga");
        if (erro)
        {
            var ponte = await Enviar("GET", "nova/_doc/M-03");
            if ((long)ponte["_version"]! != 3 || !MesmoConteudo(ponte["_source"], bairro[2]))
                throw new Exception("controle da revisão pendente");
        }
        Exigir(ok, "alcançar a correção pendente");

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
