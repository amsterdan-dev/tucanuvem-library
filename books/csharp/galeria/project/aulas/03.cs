static partial class Galeria
{
    static ObjectGraphType<Obra> Etiqueta()
    {
        var tipo = new ObjectGraphType<Obra> { Name = "Obra" };
        tipo.Field<NonNullGraphType<IntGraphType>>("id").Resolve(c => c.Source.Id);
        tipo.Field<NonNullGraphType<StringGraphType>>("titulo").Resolve(c => c.Source.Titulo);
        return tipo;
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        int autores = 0;
        string Nome(Obra o) { autores++; return o.Artista == 7 ? "Luz" : "Bia"; }
        var tipo = Etiqueta();
        tipo.Field<StringGraphType>("autoria").Resolve(c => Nome(c.Source));
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("destaque", tipo).Resolve(_ => {
            if (erro) Nome(obras[0]);
            return obras[0];
        });
        using var esquema = new Schema { Query = raiz };
        var curta = await Executar(esquema, "{ destaque { titulo } }");
        if (curta["errors"] != null || (string?)curta["data"]?["destaque"]?["titulo"] != "Vento")
            throw new Exception("seleção de título inválida");
        var antes = autores;
        var r = await Executar(esquema, "{ destaque { autoria } }");
        Console.WriteLine($"autorias={antes}->{autores}");
        Exigir(r["errors"] == null && antes == 0 && autores == 1 && (string)r["data"]!["destaque"]!["autoria"]! == "Luz",
            "resolver autoria só quando pedida");
    }
}
