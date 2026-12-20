public sealed class Viagem() : Etapa(19, "3", "9")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        int movimentos=0;
        for(var i=0;i<12;i++)
        {
            int antes=i%3;
            int depois=risco?i%4:i%4==3?3:antes;
            if(antes!=depois) movimentos++;
        }
        return Task.FromResult(movimentos.ToString());
    }
}
