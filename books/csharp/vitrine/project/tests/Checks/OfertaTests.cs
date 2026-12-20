using Xunit;

public class OfertaTests
{
    private sealed class Depositos : IEstoque
    {
        public int Chamadas { get; private set; }
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Chamadas++;
            return Task.FromResult(pedido.Where(p => p.Codigo switch
            {
                1 => p.Deposito == 1,
                2 => p.Deposito == 2,
                3 => true,
                4 => false,
                _ => p.Deposito == 1
            }).ToArray());
        }
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 10)]
    public async Task ContaViagens(int loja, int esperado)
    {
        var estoque = new Depositos();
        var oferta = new Oferta(new Amostra(), estoque);
        var itens = await oferta.Ler(loja, TestContext.Current.CancellationToken);
        Assert.Equal(esperado, estoque.Chamadas);
        Assert.Equal(loja == 1 ? new[] { 1, 2, 3, 4, 5 } : new[] { 1, 2, 3, 5 },
            itens.Select(i => i.Codigo));
    }

    [Fact]
    public async Task EsperaCancelavel()
    {
        using var fim = new CancellationTokenSource();
        fim.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new Simulador().Disponiveis([new(1, 1)], fim.Token));
    }
}
