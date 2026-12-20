public sealed class Correcao() : Etapa(31, "2,60", "1,40")
{
    public override string Sql => """
        create table if not exists boletim(
          carga text,hora timestamptz,n bigint,soma bigint,media int,revisao int,
          primary key(carga,hora))
        """;
    public static Task<int> Publicar(Banco db,string carga) => db.Mudar("""
        insert into boletim select carga,hora,n,soma,round(soma::numeric/n)::int,1
        from resumo where carga=$1
        on conflict (carga,hora) do update set n=excluded.n,soma=excluded.soma,
          media=excluded.media,revisao=boletim.revisao+1
        where (boletim.n,boletim.soma) is distinct from (excluded.n,excluded.soma)
        """,carga);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("ca","T31",850,"fila",40));
        await Consumidor.Avancar(db,"T31");
        await Publicar(db,"T31");
        await Diario.Gravar(db,Relogio.Marco("cb","T31",845,"fila",80));
        await Consumidor.Avancar(db,"T31");
        if (!risco) { await Publicar(db,"T31");await Publicar(db,"T31"); }
        return await db.Ler("select revisao||','||media from boletim where carga='T31'");
    }
}
