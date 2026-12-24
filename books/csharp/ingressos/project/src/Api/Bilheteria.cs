public record Pedido(Guid Operacao, int Lugar, int Esperada, Guid? Cancelar = null)
{
    public bool Valido => Operacao != Guid.Empty && Lugar is >= 1 and <= 4 && Esperada >= 0
        && Cancelar != Guid.Empty && Cancelar != Operacao;
}
public record Recibo(Guid Operacao, int Versao);
public record Mapa(int Versao, int[] Livres);

public sealed class Bilheteria(Banco banco)
{
    public async Task<Mapa> Ver(Guid id, CancellationToken ct)
    {
        var fatos = await banco.Listar(id, ct);
        Escrita.Repor(fatos);
        return Consulta.Montar(fatos);
    }

    public async Task<Recibo?> Executar(Guid id, Pedido pedido, CancellationToken ct)
    {
        var fatos = await banco.Listar(id, ct);
        var anterior = fatos.SingleOrDefault(f => f.Operacao == pedido.Operacao);
        if (anterior is not null)
        {
            Escrita.Repor(fatos.TakeWhile(f => f.Versao <= anterior.Versao));
            return Confirmar(anterior, pedido);
        }

        var fato = Escrita.Repor(fatos).Decidir(pedido);
        if (fato is null) return null;
        if (await banco.Adicionar(id, fato, ct)) return fato.Recibo;

        var atual = await banco.Listar(id, ct);
        var vencedor = atual.SingleOrDefault(f => f.Operacao == pedido.Operacao);
        if (vencedor is null) return null;
        Escrita.Repor(atual.TakeWhile(f => f.Versao <= vencedor.Versao));
        return Confirmar(vencedor, pedido);
    }

    private static Recibo? Confirmar(Fato? f, Pedido p)
    {
        if (f is null) return null;
        var original = new Pedido(f.Operacao, f.Lugar, f.Versao - 1, f.Cancelada);
        return original == p ? f.Recibo : null;
    }
}
