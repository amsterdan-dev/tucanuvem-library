public static class Pendencias
{
    public static string Perguntar(Entrada e) => e switch
    {
        { Quantidade: < 1 or > 999 } => "Quantas embalagens ao todo?",
        { Unidade: not ("caixa" or "resma") } => "São caixas ou resmas avulsas?",
        { Gramatura: null } => "Qual a gramatura?",
        _ => "Confira se temos essa apresentação."
    };
}
