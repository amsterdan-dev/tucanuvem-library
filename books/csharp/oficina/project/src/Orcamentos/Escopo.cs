namespace Orcamentos;

public sealed record Escopo
{
    public string Servico { get; }
    public int Centavos { get; }

    public Escopo(string servico, int centavos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(servico);
        if (servico.Contains('\0'))
            throw new ArgumentException("A descrição contém um caractere nulo.", nameof(servico));
        if (servico.Trim().Length > 120) throw new ArgumentOutOfRangeException(nameof(servico));
        if (centavos is < 1 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(centavos));

        Servico = servico.Trim();
        Centavos = centavos;
    }
}
