static partial class Galeria
{
    static async Task MontarMostra()
    {
        await using var db = await Abrir();
        await Alterar(db, """
            drop table if exists obra, artista;
            create table artista(id int primary key, nome text not null);
            insert into artista values(7,'Luz'),(8,'Bia');
            create table obra(id int primary key, titulo text not null,
                artista int references artista(id) not null, publica bool not null, revisao int default 1);
            """);
        foreach (var o in obras)
            await Alterar(db, "insert into obra(id,titulo,artista,publica) values($1,$2,$3,$4)",
                o.Id, o.Titulo, o.Artista, o.Publica);
    }
    sealed class Leituras
    {
        public int Total;
        public async Task<List<Obra>> Listar(int depois = 0, int limite = 10)
        {
            await using var db = await Abrir();
            await using var cmd = Comando(db, """
                select id,titulo,artista,publica from obra
                where publica and id > $1 order by id limit $2
                """, depois, limite);
            Interlocked.Increment(ref Total);
            await using var linhas = await cmd.ExecuteReaderAsync();
            var lista = new List<Obra>();
            while (await linhas.ReadAsync())
                lista.Add(new(linhas.GetInt32(0), linhas.GetString(1), linhas.GetInt32(2), true));
            return lista;
        }

        public async Task<IDictionary<int, string>> Nomes(IEnumerable<int> ids)
        {
            await using var db = await Abrir();
            await using var cmd = Comando(db,
                "select id,nome from artista where id = any($1) order by id desc", ids.Distinct().ToArray());
            Interlocked.Increment(ref Total);
            await using var linhas = await cmd.ExecuteReaderAsync();
            var mapa = new Dictionary<int, string>();
            while (await linhas.ReadAsync()) mapa.Add(linhas.GetInt32(0), linhas.GetString(1));
            return mapa;
        }
    }

    static bool TitulosCorretos(JsonNode resposta) =>
        resposta["errors"] == null && resposta["data"]?["obras"] is JsonArray lista &&
        lista.Select(o => (string?)o?["titulo"]).SequenceEqual(["Vento", "Pátio", "Riacho"]);

    public static async Task Aula08(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        var tipo = Etiqueta();
        tipo.Field<StringGraphType>("autoria").ResolveAsync(async c =>
            (await bd.Nomes([c.Source.Artista]))[c.Source.Artista]);
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(tipo)).ResolveAsync(async _ => {
            var lista = await bd.Listar();
            if (erro) await bd.Nomes(lista.Select(o => o.Artista));
            return lista;
        });
        using var esquema = new Schema { Query = raiz };
        var curta = await Executar(esquema, "{ obras { titulo } }");
        if (!TitulosCorretos(curta)) throw new Exception("lista simples incorreta");
        var curtas = bd.Total;
        bd.Total = 0;
        var r = await Executar(esquema, "{ obras { titulo autoria } }");
        Console.WriteLine($"SQL simples={curtas} com autoria={bd.Total}");
        if (!TitulosCorretos(r) || !r["data"]!["obras"]!.AsArray()
            .Select(o => (string?)o!["autoria"]).SequenceEqual(["Luz", "Bia", "Luz"]))
            throw new Exception("lista com autoria incorreta");
        Exigir(curtas == 1 && bd.Total == 4, "poupar o banco sem autoria");
    }
}
