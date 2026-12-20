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
