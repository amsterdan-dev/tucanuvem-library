public sealed class Disputa() : Etapa(3, "1 de 16", "2 de 16")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var pedidos = Enumerable.Range(0, 16).Select(i =>
            new Pedido(risco ? 4 + i % 2 : 4, $"D{i}", "Lua")).ToArray();
        var codigos = await Task.WhenAll(pedidos.Select(p => mesa.Post("/reservas",p)));
        Mesa.Exigir(codigos.All(c => c is 201 or 409), "resposta inesperada");
        var linhas = await mesa.Db.Ler("select count(*) from agenda where carga like 'D%'");
        Mesa.Exigir(int.Parse(linhas) == codigos.Count(c => c == 201), "promessa sem linha");
        for (var i=0; i<codigos.Length; i++)
        {
            if (codigos[i] != 201) continue;
            var p = pedidos[i];
            Mesa.Exigir(await mesa.Db.Ler("""
                select 1 from agenda where hora=$1 and carga=$2 and empresa=$3
                """,p.Hora,p.Carga,p.Empresa)=="1","confirmação para outro pedido");
        }
        return $"{linhas} de {codigos.Length}";
    }
}
