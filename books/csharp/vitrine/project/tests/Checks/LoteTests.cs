using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class LoteTests
{
    private sealed class Espiao : IEstoque
    {
        public HashSet<Posicao> Recebidas { get; } = [];
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Recebidas.UnionWith(pedido);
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
    [InlineData(false, 10)]
    [InlineData(true, 1)]
    public async Task MesmosItens(bool lote, int viagens)
    {
        using var sinais = new Sinais(NullLogger<Sinais>.Instance);
        var etapas = new List<string>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = a => etapas.Add(a.DisplayName)
        };
        ActivitySource.AddActivityListener(ouvinte);
        await using var banco = Catalogo.Abrir("provas");
        var estoque = new Espiao();
        var oferta = new Oferta(new Catalogo(banco, sinais), estoque, lote, sinais);
        var itens = await sinais.Medir(oferta, 2, TestContext.Current.CancellationToken);
        Assert.Equal(new[] { 1, 2, 3, 5 }, itens.Select(i => i.Codigo));
        Assert.Equal(new[] { 2001, 2002, 2003, 2005 }, itens.Select(i => i.Centavos));
        Assert.Equal(10, estoque.Recebidas.Count);
        Assert.Equal("banco.abrir", etapas[0]);
        Assert.Equal("banco.ler", etapas[1]);
        Assert.Equal(viagens, etapas.Count(n => n == "estoque.consultar"));
        Assert.Equal("catalogo.buscar", etapas.Last());
    }
}
