public sealed class Tumba() : Etapa(12, "ausente", "8")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var m=new Camadas();
        m.Por("caixa",8);
        m.Descarregar();
        if (!risco) m.Por("caixa",null);
        m.Descarregar();
        m.Juntar();
        return Task.FromResult(m.Buscar("caixa")?.ToString() ?? "ausente");
    }
}
