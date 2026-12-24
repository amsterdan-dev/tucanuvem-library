public record Sugestao(Leitura? Valor, string Estado)
{
    public static Sugestao Conferir(Leitura? v) => v switch
    {
        null => new(null, "ilegível"),
        { Quantidade: < 1 or > 999 } or
        { Unidade: not ("caixa" or "resma" or "incerta") } or
        { Gramatura: not (null or 75 or 90) } => new(v, "fora do domínio"),
        _ => new(v, "conferir")
    };
}
