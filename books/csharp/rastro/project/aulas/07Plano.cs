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
        await using var c=await db.Abrir();
        await using var cmd=Banco.Comando(c,consulta);
        await using var leitor=await cmd.ExecuteReaderAsync();
        var ids=new List<string>();
        while (await leitor.ReadAsync()) ids.Add(leitor.GetString(0));
        Console.WriteLine($"do mais novo ao mais antigo: {string.Join(",",ids)}");
        var esperados=Enumerable.Range(0,12000)
            .Where(i => i%2000==9 || (risco && i%2000==99))
            .Reverse().Select(i => $"pl/{i}");
        Mesa.Exigir(ids.SequenceEqual(esperados),"ordem das leituras");
        using var doc=JsonDocument.Parse(json);
        return doc.RootElement[0].GetProperty("Plan").GetProperty("Actual Rows").GetDecimal().ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
    }
}
