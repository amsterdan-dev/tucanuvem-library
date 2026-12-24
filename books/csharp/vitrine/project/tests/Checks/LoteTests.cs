using System.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class LoteTests
{
    private sealed class Interrupcao(CancellationTokenSource fim, bool cancelar) : IEstoque
    {
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            if (cancelar) fim.Cancel();
            throw new OperationCanceledException(ct);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LocalizaFalha(bool cancelar)
    {
        using var sinais = new Sinais(NullLogger<Sinais>.Instance);
        var etapas = new List<Activity>();
        using var ouvinte = new ActivityListener
        {
            ShouldListenTo = fonte => fonte == sinais.Fonte,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = etapas.Add
        };
        ActivitySource.AddActivityListener(ouvinte);
        using var fim = new CancellationTokenSource();
        var oferta = new Oferta(new Amostra(), new Interrupcao(fim, cancelar), true, sinais);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sinais.Medir(oferta, 2, fim.Token));

        Assert.Equal(new[] { "estoque.consultar", "catalogo.buscar" }, etapas.Select(e => e.DisplayName));
        foreach (var etapa in etapas)
        {
            Assert.Equal(cancelar ? ActivityStatusCode.Unset : ActivityStatusCode.Error, etapa.Status);
            Assert.Equal(cancelar ? null : typeof(OperationCanceledException).FullName,
                etapa.GetTagItem("error.type"));
        }
    }

    private sealed class Espiao : IEstoque
    {
        public int Chamadas { get; private set; }
        public List<Posicao> Recebidas { get; } = [];
        public Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
        {
            Chamadas++;
            Recebidas.AddRange(pedido);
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
        var ct = TestContext.Current.CancellationToken;
        var primeira = await sinais.Medir(oferta, 1, ct);
        Assert.Equal(await new Amostra().Ler(1, ct), primeira);
        Assert.Equal(0, estoque.Chamadas);
        Assert.DoesNotContain("estoque.consultar", etapas);
        etapas.Clear();

        var itens = await sinais.Medir(oferta, 2, ct);
        Assert.Equal(new[] { 1, 2, 3, 5 }, itens.Select(i => i.Codigo));
        Assert.Equal(new[] { 2001, 2002, 2003, 2005 }, itens.Select(i => i.Centavos));
        Assert.Equal(viagens, estoque.Chamadas);
        var esperadas = Enumerable.Range(1, 5)
            .SelectMany(i => new[] { new Posicao(i, 1), new Posicao(i, 2) });
        Assert.Equal(esperadas, estoque.Recebidas.OrderBy(p => p.Codigo).ThenBy(p => p.Deposito));
        Assert.Equal("banco.abrir", etapas[0]);
        Assert.Equal("banco.ler", etapas[1]);
        Assert.Equal(viagens, etapas.Count(n => n == "estoque.consultar"));
        Assert.Equal("catalogo.buscar", etapas.Last());
    }
}
