public record Observacao(int Loja, int Status, bool Correta, int Ms)
{
    public bool Boa => Status == 200 && Correta && Ms < 250;
}

public record Resumo(int Total, int Ruins, int Saldo, double Media, int P95)
{
    public static Resumo Calcular(IEnumerable<Observacao> eventos)
    {
        var alvo = eventos.Where(x => x.Loja is 1 or 2).OrderBy(x => x.Ms).ToArray();
        int n = alvo.Length;
        if (n == 0) throw new InvalidOperationException("Sem amostras.");
        int ruins = alvo.Count(x => !x.Boa);
        int posicao = (int)Math.Ceiling(n * 0.95);
        return new(n, ruins, n / 100 - ruins, alvo.Average(x => x.Ms), alvo[posicao - 1].Ms);
    }
}
