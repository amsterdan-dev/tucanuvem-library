static partial class Galeria
{
    public static async Task Aula13(bool erro, string[] args)
    {
        await MontarMostra();
        using var esquema = Atual(new Leituras());
        var edicao = new ObjectGraphType { Name = "Edicao" };
        var encontro = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int prontos = 0;
        edicao.Field<BooleanGraphType>("renomear")
            .Argument<NonNullGraphType<IntGraphType>>("id")
            .Argument<NonNullGraphType<IntGraphType>>("versao")
            .Argument<NonNullGraphType<StringGraphType>>("nome")
            .ResolveAsync(async c => {
                if (!(bool)c.UserContext["editor"]!) throw new ExecutionError("Acesso negado");
                await using var db = await Abrir();
                if (Interlocked.Increment(ref prontos) == 2) encontro.TrySetResult();
                await encontro.Task.WaitAsync(TimeSpan.FromSeconds(8));
                var n = await Alterar(db, """
                    update obra set titulo=$1, revisao=revisao+1
                    where id=$2 and (revisao=$3 or $4)
                    """, c.GetArgument<string>("nome"), c.GetArgument<int>("id"),
                    c.GetArgument<int>("versao"), erro);
                return n == 1;
            });
        esquema.Mutation = edicao;
        esquema.Initialize();
        async Task<bool?> Editar(string novo, bool editor)
        {
            var r = await new DocumentExecuter().ExecuteAsync(o => {
                o.Schema = esquema;
                o.Query = "mutation($n:String!){renomear(id:1,versao:1,nome:$n)}";
                o.Variables = new Inputs(new Dictionary<string, object?> { ["n"] = novo });
                o.UserContext = new Dictionary<string, object?> { ["editor"] = editor };
            });
            var json = JsonNode.Parse(new GraphQLSerializer().Serialize(r))!;
            if (!editor) Exigir(json["errors"] != null, "recusar visitante");
            return (bool?)json["data"]?["renomear"];
        }
        var visitante = await Editar("Invasão", false);
        var disputa = await Task.WhenAll(Editar("Brisa", true), Editar("Sopro", true));
        await using var origem = await Abrir();
        var v = (int)(await Valor(origem, "select revisao from obra where id=1"))!;
        var titulo = (string)(await Valor(origem, "select titulo from obra where id=1"))!;
        Console.WriteLine($"revisão={v} título={titulo}");
        Exigir(visitante == null && disputa.Order().SequenceEqual([false, true]) && v == 2 &&
            titulo == (disputa[0] == true ? "Brisa" : "Sopro"), "aceitar uma única revisão concorrente");
    }
}
