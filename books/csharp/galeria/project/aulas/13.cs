static partial class Galeria
{
    public static async Task Aula13(bool erro, string[] args)
    {
        await MontarMostra();
        using var esquema = Atual(new Leituras());
        var edicao = new ObjectGraphType { Name = "Edicao" };
        var encontro = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int prontos = 0, acessos = 0;
        async Task<NpgsqlConnection> ParaEditor(bool editor)
        {
            if (!editor) throw new ExecutionError("Acesso negado");
            Interlocked.Increment(ref acessos);
            return await Abrir();
        }
        var ficha = new ObjectGraphType<(string Nome, int Revisao)> { Name = "FichaEditorial" };
        ficha.Field<StringGraphType>("nome").Resolve(c => c.Source.Nome);
        ficha.Field<IntGraphType>("revisao").Resolve(c => c.Source.Revisao);
        ((ObjectGraphType)esquema.Query).Field("ficha", ficha)
            .Argument<NonNullGraphType<IntGraphType>>("id").ResolveAsync(async c => {
                await using var db = await ParaEditor((bool)c.UserContext["editor"]!);
                await using var cmd = Comando(db, "select titulo,revisao from obra where id=$1",
                    c.GetArgument<int>("id"));
                await using var r = await cmd.ExecuteReaderAsync();
                if (!await r.ReadAsync()) return null;
                return (r.GetString(0), r.GetInt32(1));
            });
        edicao.Field<BooleanGraphType>("renomear")
            .Argument<NonNullGraphType<IntGraphType>>("id")
            .Argument<NonNullGraphType<IntGraphType>>("versao")
            .Argument<NonNullGraphType<StringGraphType>>("nome")
            .ResolveAsync(async c => {
                await using var db = await ParaEditor((bool)c.UserContext["editor"]!);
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
        async Task<JsonNode> Pedir(string consulta, bool editor, string? novo = null)
        {
            var r = await new DocumentExecuter().ExecuteAsync(o => {
                o.Schema = esquema;
                o.Query = consulta;
                o.Variables = new Inputs(new Dictionary<string, object?> { ["n"] = novo });
                o.UserContext = new Dictionary<string, object?> { ["editor"] = editor };
            });
            var json = JsonNode.Parse(new GraphQLSerializer().Serialize(r))!;
            if (!editor)
                Exigir((string?)json["errors"]?[0]?["message"] == "Acesso negado" &&
                       acessos == 0 && prontos == 0, "recusar visitante");
            else if (json["errors"] != null) throw new Exception("operação de editor falhou");
            return json;
        }
        async Task<bool?> Editar(string novo, bool editor)
        {
            var json = await Pedir("mutation($n:String!){renomear(id:1,versao:1,nome:$n)}", editor, novo);
            return (bool?)json["data"]?["renomear"];
        }
        var visitante = await Editar("Invasão", false);
        const string consulta = "{ ficha(id:1){ nome revisao } }";
        await Pedir(consulta, false);
        var inicial = (await Pedir(consulta, true))["data"]!["ficha"]!;
        if ((int)inicial["revisao"]! != 1 || (string)inicial["nome"]! != "Vento")
            throw new Exception("leitura inicial");
        var disputa = await Task.WhenAll(Editar("Brisa", true), Editar("Sopro", true));
        var atual = (await Pedir(consulta, true))["data"]!["ficha"]!;
        await using var origem = await Abrir();
        var v = (int)(await Valor(origem, "select revisao from obra where id=1"))!;
        var titulo = (string)(await Valor(origem, "select titulo from obra where id=1"))!;
        Console.WriteLine($"revisão={v} título={titulo}");
        Exigir((string)atual["nome"]! == titulo && (int)atual["revisao"]! == v &&
            visitante == null && disputa.Order().SequenceEqual([false, true]) && v == 2 &&
            titulo == (disputa[0] == true ? "Brisa" : "Sopro"), "aceitar uma única revisão concorrente");
        var nova = await Pedir("mutation($n:String!){renomear(id:1,versao:2,nome:$n)}", true, "Ar");
        var depois = (await Pedir(consulta, true))["data"]!["ficha"]!;
        if ((bool?)nova["data"]?["renomear"] != true ||
            (int)depois["revisao"]! != 3 || (string)depois["nome"]! != "Ar")
            throw new Exception("a revisão atual precisa permitir outra edição");
    }
}
