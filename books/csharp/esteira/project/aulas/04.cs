static partial class Esteira
{
    static async Task<int> Total(Task<int> preco, int saldo, bool errado)
    {
        if (errado && !preco.IsCompleted) return 0;
        int confirmado = await preco;
        return confirmado * saldo;
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        var pronto = Total(Task.FromResult(790), 6, erro);
        if (!pronto.IsCompletedSuccessfully || await pronto != 4740)
            throw new Exception("caso imediato");

        var resposta = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var venda = Total(resposta.Task, 6, erro);
        bool pendente = !venda.IsCompleted;
        resposta.SetResult(790);
        int centavos = await venda;
        Console.WriteLine($"pendente={pendente} centavos={centavos}");
        Exigir(pendente && centavos == 4740, "confirmação antecipada");
    }
}
