public record Fato(int Versao, Guid Operacao, int Lugar, Guid? Cancelada)
{
    public Recibo Recibo => new(Operacao, Versao);
}

public sealed class Escrita
{
    private readonly Dictionary<int, Guid> ativas = [];
    private readonly HashSet<Guid> operacoes = [];
    public int Versao { get; private set; }
    private Escrita() { }

    public static Escrita Repor(IEnumerable<Fato> fatos)
    {
        var estado = new Escrita();
        foreach (var f in fatos) estado.Aplicar(f);
        return estado;
    }

    private void Aplicar(Fato f)
    {
        if (f.Versao != Versao + 1 || !operacoes.Add(f.Operacao)
            || f.Lugar is < 1 or > 4 || f.Operacao == Guid.Empty)
            throw new InvalidDataException("Sequência inválida");

        if (f.Cancelada is Guid alvo)
        {
            if (!ativas.TryGetValue(f.Lugar, out var dona) || dona != alvo)
                throw new InvalidDataException("Cancelamento órfão");
            ativas.Remove(f.Lugar);
        }
        else if (!ativas.TryAdd(f.Lugar, f.Operacao))
            throw new InvalidDataException("Reserva em duplicidade");
        Versao = f.Versao;
    }

    public Fato? Decidir(Pedido p)
    {
        if (!p.Valido || p.Esperada != Versao || operacoes.Contains(p.Operacao)) return null;
        var ocupada = ativas.TryGetValue(p.Lugar, out var dona);
        if (p.Cancelar is Guid alvo ? !ocupada || dona != alvo : ocupada) return null;
        return new(Versao + 1, p.Operacao, p.Lugar, p.Cancelar);
    }
}
