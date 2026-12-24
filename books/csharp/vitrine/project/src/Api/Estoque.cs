public record Posicao(int Codigo, int Deposito);

public interface IEstoque
{
    Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct);
}

public class Simulador : IEstoque
{
    public async Task<Posicao[]> Disponiveis(Posicao[] pedido, CancellationToken ct)
    {
        await Task.Delay(120, ct);
        return pedido;
    }
}

public sealed class Oferta(IBusca origem, IEstoque estoque, bool lote = false, Sinais? sinais = null) : IBusca
{
    public async Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        var itens = await origem.Ler(loja, ct);
        if (loja == 1) return itens;
        var pedido = itens.SelectMany(i => new[] {
            new Posicao(i.Codigo, 1), new Posicao(i.Codigo, 2)
        }).ToArray();
        var disponiveis = new HashSet<Posicao>();
        async Task Consultar(Posicao[] grupo)
        {
            var resposta = await Sinais.Etapa(sinais, "estoque.consultar", ct,
                () => estoque.Disponiveis(grupo, ct), grupo.Length);
            disponiveis.UnionWith(resposta);
        }
        if (lote) await Consultar(pedido);
        else foreach (var p in pedido) await Consultar([p]);
        return itens.Where(i => disponiveis.Contains(new(i.Codigo, 1)) ||
            disponiveis.Contains(new(i.Codigo, 2))).ToArray();
    }
}
