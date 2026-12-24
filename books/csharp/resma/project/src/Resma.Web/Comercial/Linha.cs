public record Linha(int Quantidade, int Conteudo, int Centavos)
{
    public int Pecas => checked(Quantidade * Conteudo);
    public int Total => checked(Quantidade * Centavos);
}

public record Entrada(int Quantidade, string? Unidade, int? Gramatura)
{
    public Linha? Calcular() => (Quantidade, Unidade, Gramatura) switch
    {
        (>= 1 and <= 999, "resma", 75) => new(Quantidade, 1, 3000),
        (>= 1 and <= 999, "caixa", 75) => new(Quantidade, 10, 30000),
        _ => null
    };
}
