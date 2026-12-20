public record Recibo(string Codigo,int Duracao,string Unidade);

public sealed class Traducao() : Etapa(16, "31", "30")
{
    public static Conta Adaptar(Recibo r, bool truncar = false)
    {
        if (r.Unidade != "s" || r.Duracao is < 0 or > 86400)
            throw new ArgumentException("recibo inválido");
        return new Conta(r.Codigo,(r.Duracao+(truncar ? 0 : 59))/60);
    }

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var msg = new Recibo("L16",1801,"s");
        var conta = Adaptar(msg,risco);
        return Task.FromResult(conta.Minutos.ToString());
    }
}
