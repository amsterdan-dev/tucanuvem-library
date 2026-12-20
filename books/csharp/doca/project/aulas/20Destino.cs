public sealed class Destino() : Etapa(20, "1,0", "1,1")
{
    public override string Sql => """
        create table if not exists destino(
            id text primary key, carga text not null, instante timestamptz not null)
        """;
    public static Task<int> Receber(Banco db, Saida s) =>
        db.Mudar("insert into destino values($1,$2,$3) on conflict do nothing",
            s.Id,s.Carga,s.Instante.UtcDateTime);

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var s = new Saida("X:3","X","saida.v1",DateTimeOffset.UnixEpoch);
        var um = await Receber(mesa.Db,s);
        var dois = await Receber(mesa.Db,s with { Id = risco ? "X:4" : s.Id });
        return $"{um},{dois}";
    }
}
