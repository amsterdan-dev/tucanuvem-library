public static class Fluxo
{
    public static bool Permite(string de, string para) => (de, para) switch
    {
        ("reservada", "patio" or "cancelada") => true,
        ("patio", "saiu") => true,
        _ => false
    };
}

public sealed class Passagem() : Etapa(8, "recusada", "saiu")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var de = risco ? "patio" : "reservada";
        return Task.FromResult(Fluxo.Permite(de,"saiu") ? "saiu" : "recusada");
    }
}
