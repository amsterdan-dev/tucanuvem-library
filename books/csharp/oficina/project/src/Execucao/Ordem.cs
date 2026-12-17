namespace Execucao;

public enum Origem { Cliente, Garantia }
public sealed record Confirmacao(Guid OrdemId, int Versao, Origem Origem);
public sealed record ReparoLiberado(Guid OrdemId, int Versao);
public sealed class ReferenciaIncompativel : InvalidOperationException;

public sealed class ReparoJaLiberado : InvalidOperationException;

public sealed class Ordem
{
    public Guid Id { get; }
    public int Versao { get; private set; } = 1;
    public bool TemAceite { get; private set; }
    public bool TemCobertura { get; private set; }
    public bool Liberada => PoliticaDeLiberacao.Permite(TemAceite, TemCobertura);

    public Ordem(Guid id)
    {
        if (id == Guid.Empty) throw new ArgumentException("Ordem sem número.", nameof(id));
        Id = id;
    }

    public static Ordem Retomar(Guid id, int versao, bool aceite, bool cobertura)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(versao);
        return new Ordem(id) { Versao = versao, TemAceite = aceite, TemCobertura = cobertura };
    }

    public void Acompanhar(int proximaVersao)
    {
        if (Liberada) throw new ReparoJaLiberado();
        if (proximaVersao != checked(Versao + 1)) throw new ReferenciaIncompativel();
        Versao = proximaVersao;
        TemAceite = false;
        TemCobertura = false;
    }

    public ReparoLiberado? Registrar(Confirmacao fato)
    {
        if (fato.OrdemId != Id || fato.Versao != Versao)
            throw new ReferenciaIncompativel();

        var antes = Liberada;
        switch (fato.Origem)
        {
            case Origem.Cliente: TemAceite = true; break;
            case Origem.Garantia: TemCobertura = true; break;
            default: throw new ArgumentOutOfRangeException(nameof(fato));
        }
        return !antes && Liberada ? new ReparoLiberado(Id, Versao) : null;
    }
}
