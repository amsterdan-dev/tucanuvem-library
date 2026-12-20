public sealed class Circuito
{
    private int falhas;
    private int liberar;
    public async Task<string> Executar(int segundo,Func<Task<int?>> chamar)
    {
        if (segundo < liberar) return "bloqueado";
        var valor = await chamar();
        if (valor.HasValue)
        {
            falhas = 0;
            return valor.Value.ToString();
        }
        if (++falhas >= 2) liberar = segundo+10;
        return "falha";
    }
}

public sealed class Disjuntor() : Etapa(25, "falha,falha,bloqueado,1250", "falha,falha,falha,1250")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var d = new Circuito();
        var lista = new List<string>();
        foreach (var segundo in new[]{0,1,risco?12:2,30})
            lista.Add(await d.Executar(segundo,() => Task.FromResult<int?>(segundo==30 ? 1250 : null)));
        return string.Join(",",lista);
    }
}
