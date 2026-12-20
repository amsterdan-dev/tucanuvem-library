public sealed class Alerta() : Etapa(28, "alarme,1", "normal,0")
{
    public override string Sql => """
        create or replace view alertas as
            select id,carga,instante,decimos from processado where decimos>80
        """;
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/alertas/{carga}",async (string carga) =>
            await db.Ler("""
                select case
                  when exists(select from alertas where carga=$1) then 'alarme'
                  when exists(select from pendente join diario using(id) where carga=$1) then 'pendente'
                  when exists(select from processado where carga=$1) then 'normal'
                  else 'sem_dados'
                end
                """,carga));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        Task<string> Ler() => mesa.Http.GetStringAsync("/alertas/T28");
        Mesa.Exigir(await Ler()=="sem_dados","normal sem medição");
        var leitura=Relogio.Marco("q28","T28",835,"via",risco ? 80:81);
        Mesa.Exigir(await Diario.Gravar(db,leitura)==201,"a medição não entrou");
        Mesa.Exigir(await Ler()=="pendente","normal antes de processar");
        Mesa.Exigir(await Consumidor.Avancar(db,"T28")==1,"primeiro lote");
        Mesa.Exigir(await Consumidor.Avancar(db,"T28")==0,"lote repetido");
        var status=await mesa.Http.GetStringAsync("/alertas/T28");
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("extra28","T28",836,"via",40))==201,
            "a segunda medição não entrou");
        Mesa.Exigir(await Ler()==(risco ? "pendente" : "alarme"),"prioridade do alerta");
        await Consumidor.Avancar(db,"T28");
        Mesa.Exigir(await Ler()==status,"perda do histórico");
        return $"{status},{await db.Ler("select count(*) from alertas where carga='T28'")}";
    }
}
