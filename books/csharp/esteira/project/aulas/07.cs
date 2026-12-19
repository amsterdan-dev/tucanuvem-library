static partial class Esteira
{
    static ValueTask<int> Consultar(int produto, Dictionary<int, int> tabela,
                                   Func<int, Task<int>> buscar)
    {
        if (tabela.TryGetValue(produto, out int preco)) return new(preco);
        return new(buscar(produto));
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        var tabela = new Dictionary<int, int> { [1] = 790 };
        var resposta = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        int viagens = 0;
        Task<int> Buscar(int produto)
        {
            viagens++;
            return produto == 2 ? resposta.Task : Task.FromResult(790);
        }
        int cafe = await Consultar(1, tabela, Buscar);
        var arroz = Consultar(2, tabela, Buscar);
        bool aguardou = !arroz.IsCompleted;
        resposta.SetResult(930);
        int valor = await arroz;
        if (!erro) tabela[2] = valor;
        int repetido = await Consultar(2, tabela, Buscar);
        Console.WriteLine($"viagens={viagens} arroz={repetido}");
        if (cafe != 790 || !aguardou || repetido != 930) throw new Exception("preços");
        Exigir(viagens == 1, "consulta repetida");
    }
}
