public sealed class AtalhoQuente() : Etapa(35, "estrada", "patio")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("az","T35",60,"patio"));
        var cache=new Dictionary<string,string>();
        async Task<string> Ver()
        {
            if(!cache.TryGetValue("T35",out var valor))
                cache["T35"]=valor=await Posicao.Atual(db,"T35");
            return valor;
        }
        Mesa.Exigir(await Ver()=="patio","aquecimento");
        await Diario.Gravar(db,Relogio.Marco("bz","T35",65,"estrada"));
        if(!risco) cache.Remove("T35");
        return await Ver();
    }
}
