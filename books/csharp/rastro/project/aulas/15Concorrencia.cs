public sealed class Concorrencia() : Etapa(15, "2", "1")
{
    public override string Sql =>
        "create table if not exists contagem(carga text primary key,n int not null)";

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("insert into contagem values('A',0)");
        var a=int.Parse(await db.Ler("select n from contagem where carga='A'"));
        var b=int.Parse(await db.Ler("select n from contagem where carga='A'"));
        foreach(var antigo in new[]{a,b})
        {
            if(risco) await db.Mudar("update contagem set n=$1 where carga='A'",antigo+1);
            else await db.Mudar("update contagem set n=n+1 where carga='A'");
        }
        return await db.Ler("select n from contagem where carga='A'");
    }
}
