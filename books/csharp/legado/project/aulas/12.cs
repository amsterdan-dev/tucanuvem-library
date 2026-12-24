static partial class Legado
{
    sealed class Encontro
    {
        readonly TaskCompletionSource sinal = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int prontos;
        public async Task Esperar()
        {
            if (Interlocked.Increment(ref prontos) == 2) sinal.TrySetResult();
            await sinal.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    static async Task<int> Retirar(int id, Encontro? ponto = null, bool erro = false)
    {
        await using var db = await Abrir();
        if (await Estado(db,id) != "pronta") return 409;
        if (ponto != null) await ponto.Esperar();
        string sql = erro ? "update ficha set selo='E' where id=$1" :
            "update ficha set selo='E' where id=$1 and estado='pronta'";
        return await Alterar(db,sql,id) == 1 ? 204 : 409;
    }

    static async Task<int> Pedir(HttpClient c, int id)
    {
        using var r = await c.PostAsync($"/retiradas/{id}",null);
        return (int)r.StatusCode;
    }

    public static async Task Aula12(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        var ponto = new Encontro();
        await using var app = Servidor();
        app.MapPost("/retiradas/{id:int}", async (int id) =>
            Results.StatusCode(await Retirar(id,ponto,erro)));
        using var tela = await Cliente(app);
        if (await Pedir(tela,99) != 409)
            throw new Exception("controle da retirada sem ficha");
        var resultados = await Task.WhenAll(Pedir(tela,42),Pedir(tela,42));
        Array.Sort(resultados);
        Console.WriteLine($"retiradas={string.Join(",",resultados)}");
        string atraso = await Codigo(() => Turno(42,"P "));
        int terceira = await Pedir(tela,42);
        Console.WriteLine($"atraso={atraso} terceira={terceira}");
        if (erro && (!resultados.SequenceEqual([204,204]) || atraso != "23514" ||
                     terceira != 409 || await Par(42,false) != (Nao,Nao)))
            throw new Exception("controle da retirada dupla");
        Exigir(resultados.SequenceEqual([204,409]) && atraso == "23514" && terceira == 409 &&
            await Par(42,false) == (Nao,Nao), "aceitar uma retirada por peça");
    }
}
