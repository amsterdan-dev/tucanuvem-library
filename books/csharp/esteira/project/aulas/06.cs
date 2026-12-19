static partial class Esteira
{
    static async IAsyncEnumerable<Oferta> Fluxo(TextReader entrada,
        [EnumeratorCancellation] CancellationToken parar = default)
    {
        while (true)
        {
            parar.ThrowIfCancellationRequested();
            string? linha = await entrada.ReadLineAsync(parar);
            if (linha is null) yield break;
            yield return Ler(linha);
        }
    }

    public static async Task Aula06(bool erro, string[] args)
    {
        using var arquivo = new StringReader(string.Join('\n', Gerar(10)));
        using var copia = erro ? new StringReader(await arquivo.ReadToEndAsync()) : null;
        int vistas = 0;
        await foreach (var oferta in Fluxo(copia ?? arquivo))
            if (++vistas == 3) break;
        var proxima = arquivo.ReadLine();
        Console.WriteLine($"consumidas={vistas} próxima={proxima ?? "fim"}");
        Exigir(proxima == "4;104;4", "leitura adiantada");
    }
}
