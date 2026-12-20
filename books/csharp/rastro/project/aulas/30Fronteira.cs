public sealed class Fronteira() : Etapa(30, "2,1", "3,0")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var fronteira=int.MinValue;
        int fluxo=0,revisar=0;
        foreach(var t in new[]{840,900,810})
        {
            if(t<fronteira) revisar++; else fluxo++;
            fronteira=Math.Max(fronteira,t-(risco?100:15));
        }
        return Task.FromResult($"{fluxo},{revisar}");
    }
}
