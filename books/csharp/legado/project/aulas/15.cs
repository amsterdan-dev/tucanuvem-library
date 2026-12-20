static partial class Legado
{
    static async Task Contrair(NpgsqlConnection db)
    {
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db,"""
            set local lock_timeout='2s';
            drop trigger manter on ficha;
            alter table ficha drop constraint corresponde;
            alter table ficha drop column selo;
            drop function espelhar();
            drop function decifrar(text);
            """);
        await tx.CommitAsync();
    }

    static void Atual(WebApplication app)
    {
        Balcao(app,Nova);
        app.MapPost("/retiradas/{id:int}", async (int id) =>
            Results.StatusCode(await Baixar(id)));
    }

    public static async Task Aula15(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        await Inverter(db);
        await Contrair(db);
        string fora = await Codigo(() => Alterar(db,"update ficha set estado='ok' where id=45"));
        string nulo = await Codigo(() => Alterar(db,"update ficha set estado=null where id=45"));
        if (fora != "23514" || nulo != "23502" || await Estado(db,45) != "pronta")
            throw new Exception("as duas proteções de estado precisam continuar");
        string antigo = await Codigo(() => Anterior(42));
        await using var app = Servidor();
        Atual(app);
        using var tela = await Cliente(app);
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
        if (await Ler(tela,44) != Nao || await Pedir(tela,44) != 409 || await Estado(db,44) != "lavando")
            throw new Exception("a tela e a retirada discordam sobre a 44");
        int baixa = await Pedir(tela,42);
        var disputa = await Task.WhenAll(Pedir(tela,45), Pedir(tela,45));
        Array.Sort(disputa);
        Console.WriteLine($"sem selo={string.Join(",",disputa)}");
        Exigir(disputa.SequenceEqual([204,409]) && await Ler(tela,45) == Nao &&
            await Estado(db,45) == "entregue","disputar depois de retirar a coluna");
        var uso = erro ? antigo : await Codigo(() => Nova(42));
        Console.WriteLine($"dependência antiga={antigo} uso={uso} baixa={baixa}");
        Exigir(antigo == "42703" && uso == "aceito" && n == 0 && baixa == 204 &&
            await Ler(tela,42) == Nao && await Pedir(tela,42) == 409, "retirar a coluna somente depois dos consumidores");
    }
}
