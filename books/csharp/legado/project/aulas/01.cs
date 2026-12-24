static partial class Legado
{
    static async Task Preparar(NpgsqlConnection db)
    {
        await Alterar(db, """
            drop table if exists ficha;
            create table ficha (id int primary key, selo text not null);
            insert into ficha values (41,'L'),(42,'P '),(43,'E'),(44,' P'),(45,'P');
            """);
    }

    static void Herdado(WebApplication app)
    {
        app.MapGet("/fichas/{id:int}", async (int id) =>
        {
            await using var db = await Abrir();
            var valor = await Valor(db, "select selo from ficha where id=$1", id);
            if (valor is not string selo) return Results.NotFound();
            return Results.Text(selo.TrimEnd(' ') == "P" ? "SIM" : "NAO");
        });
    }

    record Resposta(int Codigo, string Corpo);
    static async Task<Resposta> Ler(HttpClient cliente, int id)
    {
        using var r = await cliente.GetAsync($"/fichas/{id}");
        return new((int)r.StatusCode, await r.Content.ReadAsStringAsync());
    }

    public static async Task Aula01(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Herdado(app);
        using var cliente = await Cliente(app);
        var real = await Ler(cliente,42);
        Console.WriteLine(real);
        if (erro && real != new Resposta(200, "SIM"))
            throw new Exception("controle da ficha 42");
        Exigir(real == new Resposta(200,erro ? "NAO" : "SIM"), "reproduzir a ficha 42");
        if (args.Length == 1) Console.WriteLine(await Ler(cliente,int.Parse(args[0])));
    }
}
