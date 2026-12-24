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
        async Task<JsonNode> Pedir(string consulta, bool editor, string? novo = null, int? versao = null, int id = 1)
        {
            var r = await new DocumentExecuter().ExecuteAsync(o => {
                o.Schema = esquema;
                o.Query = consulta;
                o.Variables = new Inputs(new Dictionary<string, object?> { ["n"] = novo, ["v"] = versao, ["id"] = id });
                o.UserContext = new Dictionary<string, object?> { ["editor"] = editor };
            });
            var json = JsonNode.Parse(new GraphQLSerializer().Serialize(r))!;
            if (!editor)
                Exigir((string?)json["errors"]?[0]?["message"] == "Acesso negado" &&
                       acessos == 0 && prontos == 0, "recusar visitante");
            else if (json["errors"] != null)
                throw new Exception(novo == null ? "falha ao ler ficha" : $"falha ao propor {novo} na revisão {versao}");
            return json;
        }
        async Task<bool?> Editar(string novo, int versao, bool editor, int id = 1)
        {
            var json = await Pedir("mutation($n:String!,$v:Int!,$id:Int!){renomear(id:$id,versao:$v,nome:$n)}",
                editor, novo, versao, id);
            return (bool?)json["data"]?["renomear"];
        }
        var visitante = await Editar("Invasão", 1, false);
        const string consulta = "{ ficha(id:1){ nome revisao } }";
        await Pedir(consulta, false);
        var inicial = (await Pedir(consulta, true))["data"]!["ficha"]!;
        if ((int)inicial["revisao"]! != 1 || (string)inicial["nome"]! != "Vento")
            throw new Exception("leitura inicial");
        int lida = (int)inicial["revisao"]!;
        var disputa = await Task.WhenAll(Editar("Brisa", lida, true), Editar("Sopro", lida, true));
        var atual = (await Pedir(consulta, true))["data"]!["ficha"]!;
        await using var origem = await Abrir();
        var v = (int)(await Valor(origem, "select revisao from obra where id=1"))!;
        var titulo = (string)(await Valor(origem, "select titulo from obra where id=1"))!;
        Console.WriteLine($"disputa revisão={v} título={titulo}");
        Exigir((string)atual["nome"]! == titulo && (int)atual["revisao"]! == v &&
            visitante == null && disputa.Order().SequenceEqual([false, true]) && v == 2 &&
            titulo == (disputa[0] == true ? "Brisa" : "Sopro"), "aceitar uma única revisão concorrente");
        var nova = await Editar("Ar", (int)atual["revisao"]!, true);
        var depois = (await Pedir(consulta, true))["data"]!["ficha"]!;
        if (nova != true ||
            (int)depois["revisao"]! != 3 || (string)depois["nome"]! != "Ar")
            throw new Exception("a revisão atual precisa permitir outra edição");
        Console.WriteLine($"edição seguinte revisão={depois["revisao"]} título={depois["nome"]}");

        const string par = "{ primeira:ficha(id:1){nome revisao} segunda:ficha(id:2){nome revisao} }";
        var segunda = (await Pedir(par, true))["data"]!["segunda"]!;
        if ((string)segunda["nome"]! != "Pátio" || (int)segunda["revisao"]! != 1 ||
            await Editar("Sol", (int)segunda["revisao"]!, true, id: 2) != true)
            throw new Exception("editar a segunda obra");
        var final = (await Pedir(par, true))["data"]!;
        if (!JsonNode.DeepEquals(final["primeira"], depois) ||
            (string)final["segunda"]!["nome"]! != "Sol" || (int)final["segunda"]!["revisao"]! != 2)
            throw new Exception("a edição precisa preservar a outra obra");
        Console.WriteLine("obra 1: Ar (3), obra 2: Sol (2)");
    }
}
