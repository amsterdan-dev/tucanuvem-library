namespace Orcamentos;

public sealed record ClienteAceitou(Guid PropostaId, int Versao);
public sealed record PropostaRevisada(Guid PropostaId, int Versao);
public sealed class VersaoDivergente : InvalidOperationException;

public sealed class Proposta
{
    public Guid Id { get; }
    public int Versao { get; private set; } = 1;
    public Escopo Escopo { get; private set; }
    public bool Aceita { get; private set; }

    public Proposta(Guid id, Escopo escopo)
    {
        if (id == Guid.Empty) throw new ArgumentException("Falta a identidade.", nameof(id));
        ArgumentNullException.ThrowIfNull(escopo);
        Id = id;
        Escopo = escopo;
    }

    public static Proposta Retomar(Guid id, int versao, Escopo escopo, bool aceita)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(versao);
        return new Proposta(id, escopo) { Versao = versao, Aceita = aceita };
    }

    public ClienteAceitou? Aceitar(int versaoLida)
    {
        Conferir(versaoLida);
        if (Aceita) return null;
        Aceita = true;
        return new ClienteAceitou(Id, Versao);
    }

    public PropostaRevisada? Revisar(int versaoLida, Escopo novo)
    {
        Conferir(versaoLida);
        ArgumentNullException.ThrowIfNull(novo);
        if (novo == Escopo) return null;
        Versao = checked(Versao + 1);
        Escopo = novo;
        Aceita = false;
        return new PropostaRevisada(Id, Versao);
    }

    private void Conferir(int versaoLida)
    {
        if (versaoLida != Versao) throw new VersaoDivergente();
    }
}
