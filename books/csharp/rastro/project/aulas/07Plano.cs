public sealed class Plano() : Etapa(7, "6", "12")
{
    public override string Sql => """
        create index if not exists busca_diario on diario(carga,instante desc,id collate "C" desc)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("""
            insert into diario(id,carga,instante,ponto,decimos)
            select 'pl/'||i,'PL'||(i%2000),now()+i*interval '1 minute','via',50
            from generate_series(0,11999) i
            """);
        await db.Mudar("analyze diario");
        var filtro=risco ? "carga in ('PL9','PL99')" : "carga='PL9'";
        var consulta="select id from diario where "+filtro+" order by instante desc";
        var json=await db.Ler("explain (analyze,buffers,format json) "+consulta);
        Console.WriteLine(json);
        var ids=await db.Ler("select string_agg(id,',' order by instante desc) from diario where "+filtro);
        Console.WriteLine($"do mais novo ao mais antigo: {ids}");
        if(!risco)
            Mesa.Exigir(ids=="pl/10009,pl/8009,pl/6009,pl/4009,pl/2009,pl/9","ordem de PL9");
        using var doc=JsonDocument.Parse(json);
        return doc.RootElement[0].GetProperty("Plan").GetProperty("Actual Rows").GetDecimal().ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
    }
}
