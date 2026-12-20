public sealed class Destino() : Etapa(20, "1,0", "1,1")
{
    public override string Sql => """
        create table if not exists destino(
            id text primary key, carga text not null, instante timestamptz not null)
        """;
    public static async Task<int> Receber(Banco db, Saida s)
    {
        var instante = s.Instante.UtcDateTime;
        var n = await db.Mudar("insert into destino values($1,$2,$3) on conflict do nothing",
            s.Id,s.Carga,instante);
        if (n == 1) return 1;
        var igual = await db.Ler("""
            select 1 from destino where id=$1 and carga=$2 and instante=$3
            """,s.Id,s.Carga,instante);
        if (igual != "1") throw new InvalidDataException("identidade com outro conteúdo");
        return 0;
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var s = new Saida("X:3","X","saida.v1",DateTimeOffset.UnixEpoch);
        var um = await Receber(mesa.Db,s);
        var dois = await Receber(mesa.Db,s with { Id = risco ? "X:4" : s.Id });
        foreach (var trocada in new[]{s with {Carga="Y"}, s with {Instante=s.Instante.AddSeconds(1)}})
        {
            try
            {
                await Receber(mesa.Db,trocada);
                throw new InvalidOperationException("colisão aceita como repetição");
            }
            catch (InvalidDataException) { /* o aviso será investigado */ }
        }
        Mesa.Exigir(await Receber(mesa.Db,s)==0,"o primeiro aviso mudou");
        return $"{um},{dois}";
    }
}
