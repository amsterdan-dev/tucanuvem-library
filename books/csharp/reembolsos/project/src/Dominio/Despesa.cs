namespace Dominio;

public sealed record Lancamento(int Codigo, int Centavos);

public sealed class Despesa
{
    public int Codigo { get; }
    public string Titular { get; }
    public int Centavos { get; }
    public bool Reembolsada { get; private set; }

    public Despesa(int codigo, string titular, int centavos, bool reembolsada = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(codigo);
        ArgumentException.ThrowIfNullOrWhiteSpace(titular);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(centavos);
        Codigo = codigo;
        Titular = titular;
        Centavos = centavos;
        Reembolsada = reembolsada;
    }

    public Lancamento? Reembolsar()
    {
        if (Reembolsada) return null;
        Reembolsada = true;
        return new Lancamento(Codigo, Centavos);
    }
}
