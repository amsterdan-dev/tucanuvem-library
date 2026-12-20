public sealed class Retencao() : Etapa(39, "2,1,410", "0,0,410")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("tr39","T39",3,"fila"));
        await Diario.Gravar(db,Relogio.Marco("tr40","T39",4,"via"));
        await Consumidor.Avancar(db,"T39");
        var saida=Relogio.Marco("x","T39",2,"x").Instante;
        Mesa.Exigir(await Cais.Importar(db,new Portao("T39:3","T39","saida.v1",saida))==201,
            "faltou a saída do portão");
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("tr41","T39",1,"fila",92))==201,
            "faltou a leitura atrasada");
        Mesa.Exigir(await Conferencia.Mapa(db,"T39")=="via","mapa antes da limpeza");
        var limite=Relogio.Marco("x","T39",6,"x").Instante.UtcDateTime;
        await db.Mudar("""
            delete from diario d where carga='T39' and instante<$1
            and ($2 or (
                not exists(select from pendente p where p.id=d.id)
                and not exists(select from atual a where a.carga=d.carga and a.id=d.id)
            ))
            """,limite,risco);
        var mapa=await mesa.Http.GetStringAsync("/mapa/T39");
        Console.WriteLine($"mapa após a limpeza: {mapa}");
        Mesa.Exigir(mapa==(risco?"saiu":"via"),"a limpeza mudou a posição");
        var codigo=await mesa.Post("/leituras",Relogio.Marco("tr39","T39",3,"fila",95));
        Mesa.Exigir(codigo==410,"id encerrado voltou ao diário");
        Mesa.Exigir(await db.Ler("select decimos from processado where id='tr39'")=="45",
            "a projeção antiga foi reescrita");
        try
        {
            await Reconstrucao.Reconstruir(db,"T39");
            throw new InvalidOperationException("reparo aceitou fonte incompleta");
        }
        catch (InvalidOperationException e) when (e.Message=="fonte incompleta") { }
        Mesa.Exigir(await db.Ler("select count(*) from processado where carga='T39'")=="2",
            "o reparo apagou a cópia restante");
        var contagens=await db.Ler("""
            select count(*) || ',' || count(p.id) from diario d left join pendente p using(id)
            where d.carga='T39'
            """);
        return $"{contagens},{codigo}";
    }
}
