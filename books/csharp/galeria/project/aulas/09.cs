static partial class Galeria
{
    static ObjectGraphType<Obra> ComAutoria(Leituras bd, bool separar = false)
    {
        var tipo = Etiqueta();
        tipo.Field<StringGraphType>("autoria").Resolve(c => {
            var chave = separar ? "autoria:" + c.Source.Id : "autoria";
            BatchDataLoader<int, string> lote;
            lock (c.UserContext)
            {
                if (!c.UserContext.TryGetValue(chave, out var existente))
                    c.UserContext[chave] = existente =
                        new BatchDataLoader<int, string>((ids, ct) => bd.Nomes(ids));
                lote = (BatchDataLoader<int, string>)existente!;
            }
            return lote.LoadAsync(c.Source.Artista);
        });
        return tipo;
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(ComAutoria(bd, erro)))
            .ResolveAsync(async _ => await bd.Listar());
        using var esquema = new Schema { Query = raiz };
        var r = await Executar(esquema, "{ obras { titulo autoria } }");
        if (!TitulosCorretos(r)) throw new Exception("lista em lote incorreta");
        var nomes = r["data"]!["obras"]!.AsArray().Select(o => (string?)o!["autoria"]);
        Console.WriteLine($"SQL={bd.Total}");
        Exigir(bd.Total == 2 && nomes.SequenceEqual(["Luz", "Bia", "Luz"]),
            "resolver três autorias com dois comandos");
    }
}
