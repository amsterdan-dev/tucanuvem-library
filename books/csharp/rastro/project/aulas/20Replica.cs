public sealed class Replica() : Etapa(20, "via,via", "via,patio")
{
    public override string Sql => "create table if not exists copia(carga text primary key,ponto text,id text)";
    public static Task<int> Replicar(Banco db,string carga) => db.Mudar("""
        insert into copia select carga,ponto,id from atual where carga=$1
        on conflict (carga) do update set ponto=excluded.ponto,id=excluded.id
        """,carga);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("cp1","T20",840,"patio"));
        await Replicar(db,"T20");
        await Diario.Gravar(db,Relogio.Marco("cp2","T20",900,"via"));
        if (!risco) await Replicar(db,"T20");
        var atual=await db.Ler("select id from atual where carga='T20'");
        var espelho=await db.Ler("select id from copia where carga='T20'");
        Console.WriteLine($"origem={atual}, cópia={espelho}");
        Mesa.Exigir(atual=="cp2" && espelho==(risco?"cp1":"cp2"),"a cópia tem a versão errada");
        return $"{await Posicao.Atual(db,"T20")},{await db.Ler("select ponto from copia where carga='T20'")}";
    }
}
