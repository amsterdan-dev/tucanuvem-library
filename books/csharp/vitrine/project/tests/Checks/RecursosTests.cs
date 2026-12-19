using System.Text.Json;
using Xunit;

public class RecursosTests
{
    [Fact]
    public async Task DevolveAVaga()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Catalogo.Abrir("provas", 1);
        var catalogo = new Catalogo(fonte);
        Task<Item[]> espera;
        await using (var ocupada = await fonte.OpenConnectionAsync(ct))
        {
            espera = catalogo.Ler(1, ct);
            Assert.False(espera.IsCompleted);
        }
        Assert.Equal(await new Amostra().Ler(1, ct), await espera);
    }

    [Fact]
    public async Task DesisteNaFila()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var fonte = Catalogo.Abrir("provas", 1);
        var catalogo = new Catalogo(fonte);
        Task<Item[]> vizinha;
        await using (var ocupada = await fonte.OpenConnectionAsync(ct))
        {
            using var fim = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var espera = catalogo.Ler(1, fim.Token);
            Assert.False(espera.IsCompleted);
            vizinha = catalogo.Ler(2, ct);
            Assert.False(vizinha.IsCompleted);
            fim.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => espera);
            Assert.False(vizinha.IsCompleted);
        }
        Assert.Equal(await new Amostra().Ler(2, ct), await vizinha);
        Assert.Equal(await new Amostra().Ler(1, ct), await catalogo.Ler(1, ct));
    }

    private static (Item[] Itens, long Bytes) Medir(Item[] dados, bool copiar)
    {
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        var itens = copiar ? JsonSerializer.Deserialize<Item[]>(
            JsonSerializer.SerializeToUtf8Bytes(dados))! : dados;
        return (itens, GC.GetAllocatedBytesForCurrentThread() - inicio);
    }

    [Fact]
    public void CopiaPorJson()
    {
        var dados = Enumerable.Range(1, 5000).Select(i => new Item(i, i)).ToArray();
        Medir(dados, true);
        Medir(dados, false);
        var copia = Medir(dados, true);
        var direto = Medir(dados, false);
        Assert.Equal(copia.Itens, direto.Itens);
        Assert.True(copia.Bytes > direto.Bytes);
        TestContext.Current.TestOutputHelper!.WriteLine($"JSON={copia.Bytes} direto={direto.Bytes}");
    }
}
