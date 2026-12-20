public sealed class Retencao() : Etapa(39, "1,1,410", "0,0,410")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("tr39","T39",3,"fila"));
        await Diario.Gravar(db,Relogio.Marco("tr40","T39",4,"via"));
        await Consumidor.Avancar(db,"T39");
        await Diario.Gravar(db,Relogio.Marco("tr41","T39",5,"via"));
        var limite=Relogio.Marco("x","T39",6,"x").Instante.UtcDateTime;
        await db.Mudar("""
            delete from diario d where carga='T39' and instante<$1
            and ($2 or not exists(select from pendente p where p.id=d.id))
            """,limite,risco);
        var codigo=await mesa.Post("/leituras",Relogio.Marco("tr39","T39",3,"fila",95));
        Mesa.Exigir(codigo==410,"id encerrado voltou ao diário");
        Mesa.Exigir(await db.Ler("select decimos from processado where id='tr39'")=="45",
            "a projeção antiga foi reescrita");
        var contagens=await db.Ler("""
            select count(*) || ',' || count(p.id) from diario d left join pendente p using(id)
            where d.carga='T39'
            """);
        return $"{contagens},{codigo}";
    }
}
