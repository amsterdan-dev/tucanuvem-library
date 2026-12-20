public interface ICobranca
{
    int Centavos(int minutos);
}

public sealed class BlocoIniciado : ICobranca
{
    public int Centavos(int minutos)
    {
        if (minutos is < 0 or > 1440) throw new ArgumentOutOfRangeException(nameof(minutos));
        return (Math.Max(0,minutos-30)+29)/30*1250;
    }
}

public sealed class Piso : ICobranca
{
    public int Centavos(int minutos) => Math.Max(0,minutos-30)/30*1250;
}

public sealed class Politica() : Etapa(14, "0,1250,2500", "0,0,1250")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        ICobranca regra = risco ? new Piso() : new BlocoIniciado();
        return Task.FromResult(string.Join(",", new[]{30,31,61}.Select(regra.Centavos)));
    }
}
