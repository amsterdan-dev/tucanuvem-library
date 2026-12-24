using System.Threading.Channels;

static partial class Condominio
{
    record Ordem(string Empresa, string Pessoa, int Numero, int Geracao);
    static bool Vigente(Ordem o, IEnumerable<Vinculo> ativos, int geracao) =>
        o.Geracao == geracao && ativos.Any(v => v.Pessoa == o.Pessoa &&
                                               v.Empresa == o.Empresa && PodeEditar(v));

    public static async Task Aula10(bool erro, string[] args)
    {
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var fila = Channel.CreateBounded<Ordem>(2);
        var equipe = Equipe.ToList();
        foreach (var v in equipe.Where(x => x.Gerente))
            await fila.Writer.WriteAsync(new(v.Empresa, v.Pessoa, 7, 1), prazo.Token);
        fila.Writer.Complete();
        equipe.RemoveAll(v => v.Empresa == "ipe");
        var saidas = new List<Ficha>();
        async Task Consumir()
        {
            await foreach (var o in fila.Reader.ReadAllAsync(prazo.Token))
            {
                if (!erro && !Vigente(o, equipe, 1)) continue;
                saidas.Add(Iniciais.Single(f => f.Empresa == o.Empresa && f.Numero == o.Numero));
            }
        }
        await Task.Run(Consumir, prazo.Token);
        Console.WriteLine("executadas=" + string.Join(",", saidas.Select(f => f.Empresa)));
        if (erro && !saidas.SequenceEqual(Iniciais))
            throw new Exception("controle do trabalho revogado");
        Exigir(saidas.SequenceEqual([Iniciais[1]]), "trabalho revogado");
    }
}
