using Execucao;
using Orcamentos;

namespace Aplicacao;

public sealed record Parecer(string? Referencia, int Edicao, string? Codigo);
public sealed class MensagemInvalida : ArgumentException;

public static class Fronteira
{
    public static Confirmacao Traduzir(ClienteAceitou fato) =>
        new(fato.PropostaId, fato.Versao, Origem.Cliente);

    public static Confirmacao? Traduzir(Parecer externo, Guid ordemId, int versao)
    {
        if (!Guid.TryParseExact(externo.Referencia, "D", out var id) ||
            id == Guid.Empty || externo.Edicao <= 0)
            throw new MensagemInvalida();
        if (id != ordemId || externo.Edicao != versao)
            throw new ReferenciaIncompativel();

        return externo.Codigo switch
        {
            "AUT" => new Confirmacao(id, externo.Edicao, Origem.Garantia),
            "PEN" or "NEG" => null,
            _ => throw new MensagemInvalida()
        };
    }
}
