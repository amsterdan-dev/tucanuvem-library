static partial class Central
{
    sealed class Tela(string sala)
    {
        readonly SortedDictionary<long, Mensagem> espera = new();
        public readonly List<Mensagem> Visiveis = [];
        public long Ate => Visiveis.LastOrDefault()?.Posicao ?? 0;

        public void Receber(Mensagem m, bool erro = false)
        {
            if (m.Sala != sala || m.Posicao <= Ate) return;
            if (erro) { Visiveis.Add(m); return; }
            espera[m.Posicao] = m;
            while (espera.Remove(Ate + 1, out var proxima)) Visiveis.Add(proxima);
        }
    }

    public static Task Aula10(bool erro, string[] args)
    {
        var tela = new Tela("azul");
        foreach (var n in new[] { 0, 2, 3 }) tela.Receber(Historico[n], erro);
        tela.Receber(Historico[3] with { Posicao = 2 }, erro);
        var parcial = tela.Ate;
        tela.Receber(Historico[1], erro);
        var antesDaRepeticao = tela.Ate;
        tela.Receber(Historico[2], erro);
        Console.WriteLine($"antes={parcial} depois={tela.Ate} total={tela.Visiveis.Count}");
        Exigir(parcial == 1 && antesDaRepeticao == 3 && tela.Visiveis.SequenceEqual(Historico.Take(3)), "lacuna aceita");
        return Task.CompletedTask;
    }
}
