static partial class Acervo
{
    public static async Task Aula11(bool erro, string[] args)
    {
        (string termo, string alvo)[] juizos = [("pracas", "F-01"), ("mercado", "F-02"), ("ponte", "M-03")];
        async Task<int[]> Avaliar(string nome, bool atual)
        {
            await Semear(nome, atual);
            var posicoes = new List<int>();
            foreach (var (termo, alvo) in juizos)
            {
                var lista = await Buscar(nome, new { query = Publicas(Pedido(termo, atual)),
                    size = 3, sort = new[] { "_score", "codigo" } });
                posicoes.Add(lista.Select(Id).ToList().IndexOf(alvo) + 1);
            }
            var media = posicoes.Average(i => i == 0 ? 0 : 1.0 / i);
            Console.WriteLine($"{nome}: {string.Join(",", posicoes)} MRR@3={media:F3}");
            return posicoes.ToArray();
        }
        var antes = await Avaliar("controle", false);
        var depois = await Avaliar("candidato", !erro);
        Exigir(antes[0] == 0 && depois.SequenceEqual([1,1,1]), "melhorar sem perder a ponte");
    }
}
