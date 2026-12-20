public sealed class AgendaMemoria : IAgenda
{
    private readonly List<Pedido> itens = [];
    public Task<bool> Tentar(Pedido pedido)
    {
        lock (itens)
        {
            if (itens.Any(p => p.Hora == pedido.Hora || p.Carga == pedido.Carga))
                return Task.FromResult(false);
            itens.Add(pedido);
            return Task.FromResult(true);
        }
    }
}

public sealed class Contrato() : Etapa(5, "201,409", "201,201")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        IAgenda memoria = new AgendaMemoria();
        var casos = new[] { new Programar(memoria), new Programar(new AgendaSql(mesa.Db)) };
        var provas = new List<string>();
        foreach (var caso in casos)
        {
            var a = await caso.Executar(new Pedido(7, "CX7", "Lua"));
            var b = await caso.Executar(new Pedido(8, risco ? "CX8" : "CX7", "Mar"));
            provas.Add($"{a},{b}");
        }
        Mesa.Exigir(provas.Distinct().Count() == 1, "adaptadores diferentes");
        return provas[0];
    }
}
