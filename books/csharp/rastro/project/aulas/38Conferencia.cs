public sealed class Conferencia() : Etapa(38, "saiu,via", "saiu,fila")
{
    public static Task<string> Mapa(Banco db,string carga) => db.Ler("""
        select estado from (
          select 'saiu' estado,instante,1 prioridade from baixas where carga=$1
          union all
          select ponto,instante,0 from atual where carga=$1
        ) fatos order by instante desc,prioridade desc limit 1
        """,carga);
    public override void Mapear(WebApplication app,Banco db)
    {
        app.MapGet("/mapa/{carga}",async Task<IResult> (string carga) =>
        {
            var p=await Mapa(db,carga);
            return p=="-" ? Results.NotFound() : Results.Text(p);
        });
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        var t=Relogio.Marco("c38","T38",900,"via").Instante;
        await Cais.Importar(db,new Portao("T38:3","T38","saida.v1",t));
        await Diario.Gravar(db,Relogio.Marco("ir","T38",810,"fila"));
        var empate=Relogio.Marco("emp","EMP",900,"fila");
        await Diario.Gravar(db,empate);
        await Cais.Importar(db,new Portao("EMP:3","EMP","saida.v1",t));
        Mesa.Exigir(await Mapa(db,"EMP")=="saiu" && await Posicao.Atual(db,"EMP")=="fila",
            "a cancela perdeu o empate");
        var a=await mesa.Http.GetStringAsync("/mapa/T38");
        await Diario.Gravar(db,Relogio.Marco("voltar","T38",901,risco?"fila":"via"));
        var b=await mesa.Http.GetStringAsync("/mapa/T38");
        var gps=await mesa.Http.GetStringAsync("/posicao/T38");
        Console.WriteLine($"posição do sensor={gps}, mapa={b}");
        return $"{a},{b}";
    }
}
