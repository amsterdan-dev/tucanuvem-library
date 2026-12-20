static partial class Galeria
{
    static IEnumerable<Obra> Visiveis(bool equipe) => obras.Where(o => equipe || o.Publica);

    static Schema Exposicao(bool equipe, bool atalho, ObjectGraphType<Obra> tipo)
    {
        var raiz = new ObjectGraphType { Name = "Consulta" };
        raiz.Field("obras", new ListGraphType(tipo)).Resolve(c => Visiveis(equipe));
        raiz.Field("obra", tipo).Argument<NonNullGraphType<IntGraphType>>("id")
            .Resolve(c => (atalho ? obras : Visiveis(equipe))
                .SingleOrDefault(o => o.Id == c.GetArgument<int>("id")));
        return new Schema { Query = raiz };
    }

    public static async Task Aula06(bool erro, string[] args)
    {
        const string q = "{ obras { id } reservada:obra(id:4){ titulo } }";
        using var publico = Exposicao(false, erro, Etiqueta());
        using var interno = Exposicao(true, false, Etiqueta());
        var fora = await Executar(publico, q);
        var dentro = await Executar(interno, q);
        var a = fora["data"]!.AsObject();
        var b = dentro["data"]!.AsObject();
        static int[] Ids(JsonObject dados) => dados["obras"]!.AsArray()
            .Select(o => (int)o!["id"]!).Order().ToArray();
        Exigir(fora["errors"] == null && dentro["errors"] == null &&
            Ids(a).SequenceEqual([1, 2, 3]) && Ids(b).SequenceEqual([1, 2, 3, 4]) &&
            a.ContainsKey("reservada") && a["reservada"] == null
            && (string)b["reservada"]!["titulo"]! == "Amanhã", "respeitar o embargo também pelo código");
    }
}
