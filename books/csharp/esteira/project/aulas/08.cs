static partial class Esteira
{
    public static async Task Aula08(bool erro, string[] args)
    {
        using var pedido = new CancellationTokenSource();
        using var arquivo = new StringReader(string.Join('\n', Gerar(10)));
        int lidas = 0;
        bool interrompeu = false;
        try
        {
            var token = erro ? CancellationToken.None : pedido.Token;
            await foreach (var item in Fluxo(arquivo).WithCancellation(token))
            {
                if (++lidas == 3) pedido.Cancel();
            }
        }
        catch (OperationCanceledException e) when (e.CancellationToken == pedido.Token)
        {
            interrompeu = true;
        }
        Console.WriteLine($"cancelado={interrompeu} lidas={lidas}");
        Exigir(interrompeu && lidas == 3, "cancelamento ignorado");
    }
}
