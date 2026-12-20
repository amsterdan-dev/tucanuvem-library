public sealed class Empate() : Etapa(5, "B,B", "B,A")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        foreach (var x in new[]{"1B","1A","2A","2B"})
            await Diario.Gravar(db,Relogio.Marco("e"+x,"E"+x[0],900,x[1..]));
        var um=await Posicao.Atual(db,"E1");
        var dois=risco ? await db.Ler("""
            select ponto from diario where carga='E2' order by numero limit 1
            """) : await Posicao.Atual(db,"E2");
        return $"{um},{dois}";
    }
}
