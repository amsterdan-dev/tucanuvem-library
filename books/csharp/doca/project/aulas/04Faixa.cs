public interface IAgenda
{
    Task<bool> Tentar(Pedido pedido);
}

public sealed class Programar(IAgenda agenda)
{
    public Task<int> Executar(Pedido p)
    {
        if (p.Hora is < 0 or > 23 || string.IsNullOrWhiteSpace(p.Carga)
            || string.IsNullOrWhiteSpace(p.Empresa)) return Task.FromResult(400);
        return Salvar(p);
    }

    private async Task<int> Salvar(Pedido p) => await agenda.Tentar(p) ? 201 : 409;
}

public sealed class AgendaSql(Banco db) : IAgenda
{
    public async Task<bool> Tentar(Pedido p) => await Reserva.Gravar(db, p) == 1;
}

public sealed class Faixa() : Etapa(4, "400,201", "201,409")
{
    public override void Mapear(WebApplication app, Banco db)
    {
        var caso = new Programar(new AgendaSql(db));
        app.MapPost("/turnos", async (Pedido p) => Results.StatusCode((int)await caso.Executar(p)));
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var porta = new Programar(new AgendaSql(mesa.Db));
        var fora = await porta.Executar(new Pedido(6, risco ? "x" : "  ", "Mar"));
        var dentro = await porta.Executar(new Pedido(6, "P6", "Mar"));
        return $"{fora},{dentro}";
    }
}
