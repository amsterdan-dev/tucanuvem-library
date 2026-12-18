static class Pausa
{
    static async Task<int> Descontar(Task<int> preco, List<string> trilha)
    {
        trilha.Add("entrei");
        int recebido = await preco;
        trilha.Add("retomei");
        return recebido - 100;
    }

    public static async Task<int> Observar(bool pronta)
    {
        var trilha = new List<string> { "chamei" };
        var origem = new TaskCompletionSource<int>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        if (pronta) origem.SetResult(4000);

        Task<int> desconto = Descontar(origem.Task, trilha);
        trilha.Add("voltei");
        bool terminouNaChamada = desconto.IsCompleted;
        if (!pronta)
        {
            trilha.Add("vou liberar");
            origem.SetResult(4000);
        }
        int valor = await desconto;
        trilha.Add("usei");

        string observado = string.Join(" > ", trilha);
        Console.WriteLine(observado);
        Console.WriteLine($"pronta ao voltar={terminouNaChamada} total={valor}");
        string esperado = pronta
            ? "chamei > entrei > retomei > voltei > usei"
            : "chamei > entrei > voltei > vou liberar > retomei > usei";
        return observado == esperado && terminouNaChamada == pronta && valor == 3900 ? 0 : 16;
    }
}
