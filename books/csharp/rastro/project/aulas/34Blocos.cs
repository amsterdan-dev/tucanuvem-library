public sealed class Blocos() : Etapa(34, "60", "120")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("create table pistas as select i as minuto from generate_series(0,99999) i");
        await db.Mudar("create index pistas_brin on pistas using brin(minuto) with (pages_per_range=8)");
        await db.Mudar("analyze pistas");
        var corte=risco?180:120;
        var plano=await db.Ler("""
            explain(analyze,buffers,format json)
            select minuto from pistas where minuto >= 60 and minuto < $1
            """,corte);
        Console.WriteLine(plano);
        using var json=JsonDocument.Parse(plano);
        var raiz=json.RootElement[0].GetProperty("Plan");
        Console.WriteLine($"Plano {raiz.GetProperty("Node Type")}, blocos {raiz.GetProperty("Shared Hit Blocks")}");
        return await db.Ler("select count(*) from pistas where minuto>=60 and minuto<$1",corte);
    }
}
