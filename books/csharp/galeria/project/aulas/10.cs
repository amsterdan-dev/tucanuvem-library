static partial class Galeria
{
    static string Marca(int id) => Convert.ToBase64String(Encoding.UTF8.GetBytes($"obra:{id}"));
    static int Codigo(string? marca)
    {
        if (marca == null) return 0;
        try
        {
            string texto = Encoding.UTF8.GetString(Convert.FromBase64String(marca));
            if (texto.StartsWith("obra:", StringComparison.Ordinal) &&
                int.TryParse(texto[5..], out var id) && id > 0) return id;
        }
        catch (FormatException) { }
        throw new ExecutionError("Marcador inválido");
    }
    static Schema Vitrine(Leituras bd, bool ignorar = false,
        Action<ObjectGraphType<Obra>>? ajustar = null)
    {
        var tipo = ComAutoria(bd);
        ajustar?.Invoke(tipo);
        tipo.Field<StringGraphType>("cursor").Resolve(c => Marca(c.Source.Id));
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(tipo))
            .Argument<IntGraphType>("primeiras").Argument<StringGraphType>("apos")
            .ResolveAsync(async c => {
                int n = c.GetArgument("primeiras", 2);
                if (n is < 1 or > 3) throw new ExecutionError("Escolha de 1 a 3 obras");
                int fim = Codigo(c.GetArgument<string?>("apos"));
                return await bd.Listar(ignorar ? 0 : fim, n);
            });
        return new Schema { Query = raiz };
    }

    public static async Task Aula10(bool erro, string[] args)
    {
        await MontarMostra();
        var bd = new Leituras();
        using var esquema = Vitrine(bd, erro);
        var a = await Executar(esquema, "{ obras { id cursor } }");
        if (a["errors"] != null || !a["data"]!["obras"]!.AsArray()
            .Select(o => (int)o!["id"]!).SequenceEqual([1, 2]))
            throw new Exception("primeira página");
        string cursor = (string)a["data"]!["obras"]![1]!["cursor"]!;
        await using var db = await Abrir();
        await Alterar(db, "insert into obra values(5,'Norte',8,true,1)");
        var b = await Executar(esquema, "query($c:String!){obras(apos:$c){id}}",
            new Inputs(new Dictionary<string, object?> { ["c"] = cursor }));
        var ids = b["data"]!["obras"]!.AsArray().Select(x => (int)x!["id"]!);
        var ruim = await Executar(esquema, "{ obras(primeiras:500){ id } }");
        Exigir((string?)ruim["errors"]?[0]?["message"] == "Escolha de 1 a 3 obras" &&
            b["errors"] == null && bd.Total == 2 && ids.SequenceEqual([3,5]),
            "continuar pelo último código visto");
        bd.Total = 0;
        var unica = await Executar(esquema, "{ obras(primeiras:1){ id } }");
        var zero = await Executar(esquema, "{ obras(primeiras:0){ id } }");
        if (!JsonNode.DeepEquals(unica, JsonNode.Parse("""{"data":{"obras":[{"id":1}]}}""")) ||
            (string?)zero["errors"]?[0]?["message"] != "Escolha de 1 a 3 obras" || bd.Total != 1)
            throw new Exception("limite inferior da página");
        bd.Total = 0;
        var maximo = await Executar(esquema, "{ obras(primeiras:3){ id } }");
        var acima = await Executar(esquema, "{ obras(primeiras:4){ id } }");
        if (maximo["errors"] != null || !maximo["data"]!["obras"]!.AsArray()
                .Select(o => (int)o!["id"]!).SequenceEqual([1, 2, 3]) ||
            (string?)acima["errors"]?[0]?["message"] != "Escolha de 1 a 3 obras" || bd.Total != 1)
            throw new Exception("limite superior da página");
        bd.Total = 0;
        var invalido = await Executar(esquema, """{ obras(apos:"!"){id} }""");
        if ((string?)invalido["errors"]?[0]?["message"] != "Marcador inválido" || bd.Total != 0)
            throw new Exception("cursor deveria falhar antes do banco");
        string primeiro = (string)a["data"]!["obras"]![0]!["cursor"]!;
        async Task<int[]> Depois(string marca)
        {
            var pagina = await Executar(esquema, "query($c:String!){obras(apos:$c){id}}",
                new Inputs(new Dictionary<string, object?> { ["c"] = marca }));
            if (pagina["errors"] != null) throw new Exception("consulta inesperada");
            return pagina["data"]!["obras"]!.AsArray().Select(x => (int)x!["id"]!).ToArray();
        }
        if (!(await Depois(primeiro)).SequenceEqual([2, 3]) || (await Depois(Marca(5))).Length != 0 ||
            bd.Total != 2) throw new Exception("fronteiras da página");
    }
}
