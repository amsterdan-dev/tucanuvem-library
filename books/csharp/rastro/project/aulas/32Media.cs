public sealed class Media() : Etapa(32, "35", "50")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach(var (id,m,d) in new[]{("ma",1,20),("mb",2,20),("mc",3,20),("md",61,80)})
            await Diario.Gravar(db,Relogio.Marco(id,"T32",m,"via",d));
        await Consumidor.Avancar(db,"T32");
        return await db.Ler(risco ?
            "select round(avg(soma::numeric/n))::int from resumo where carga='T32'" :
            "select round(sum(soma)/sum(n))::int from resumo where carga='T32'");
    }
}
