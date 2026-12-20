public sealed class Reinicio() : Etapa(14, "90", "135")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        int soma=45,marca=risco?0:1;
        foreach(var (seq,x) in new[]{(1,45),(2,45)})
            if(seq>marca) { soma+=x;marca=seq; }
        return Task.FromResult(soma.ToString());
    }
}
