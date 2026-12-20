public sealed class Plantao() : Etapa(40, "saiu,alarme,0,0", "saiu,pendente,1,0")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        var carga="ROTA40";
        var entrada=Relogio.Marco("z1",carga,840,"patio");
        var fim=new Portao("ROTA40:3",carga,"saida.v1",entrada.Instante.AddHours(1));
        Mesa.Exigir(await mesa.Post("/leituras",entrada)==201,"chegada");
        Mesa.Exigir(await mesa.Post("/doca",fim)==201,"saída");
        Mesa.Exigir(await mesa.Post("/doca",fim)==200,"repetição");
        async Task<int> RodarLote()
        {
            using var r=await mesa.Http.PostAsJsonAsync("/processar/"+carga,new {});
            r.EnsureSuccessStatusCode();
            return await r.Content.ReadFromJsonAsync<int>();
        }
        Mesa.Exigir(await RodarLote()==1,"primeiro processamento");
        Mesa.Exigir(await mesa.Http.GetStringAsync("/alertas/"+carga)=="normal","controle inicial");
        var antiga=Relogio.Marco("z0",carga,810,"fila",92);
        Mesa.Exigir(await mesa.Post("/leituras",antiga)==201,"atraso");
        Mesa.Exigir(await mesa.Post("/leituras",antiga)==200,"reenvio");
        Mesa.Exigir(await mesa.Http.GetStringAsync("/alertas/"+carga)=="pendente",
            "o alerta ignorou a fila");
        if(!risco)
        {
            var lotes=await Task.WhenAll(RodarLote(),RodarLote());
            Mesa.Exigir(lotes.Order().SequenceEqual(new[]{0,1}),"um efeito entre os dois trabalhadores");
        }
        Mesa.Exigir(await db.Ler("""
            select count(*) from pendente join diario using(id) where carga=$1
            """,carga)==(risco?"1":"0"),"confira a fila real");
        var mapa=await mesa.Http.GetStringAsync("/mapa/"+carga);
        var alerta=await mesa.Http.GetStringAsync("/alertas/"+carga);
        return $"{mapa},{alerta},{await Reconstrucao.Diferencas(db,carga)}";
    }
}
