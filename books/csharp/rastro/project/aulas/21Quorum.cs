public sealed class Quorum() : Etapa(21, "2", "1")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        int[] versoes=[2,2,1];
        int[] ler=risco?[2]:[2,0];
        var maxima=ler.Max(i => versoes[i]);
        return Task.FromResult(maxima.ToString());
    }
}
