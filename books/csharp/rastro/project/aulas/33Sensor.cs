public sealed class Sensor() : Etapa(33, "90", "120")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach(var (id,m) in new[]{("la",840),("lc",960),("lb",870)})
            await Diario.Gravar(db,Relogio.Marco(id,"T33",m,"via"));
        var ordem=risco?"numero":"instante";
        return await db.Ler($"""
            select max(extract(epoch from delta)/60)::int
            from (
                select instante-lag(instante) over(order by {ordem}) delta
                from diario where carga='T33'
            ) l
            """);
    }
}
