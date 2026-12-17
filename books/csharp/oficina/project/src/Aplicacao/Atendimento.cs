using Execucao;
using Orcamentos;

namespace Aplicacao;

public sealed class Atendimento
{
    private readonly Proposta proposta;
    private readonly Ordem ordem;

    public Guid Id => proposta.Id;
    public int Versao => proposta.Versao;
    public Escopo Escopo => proposta.Escopo;
    public bool Aceita => proposta.Aceita;
    public bool Coberta => ordem.TemCobertura;
    public bool Liberada => ordem.Liberada;

    public Atendimento(Guid id, Escopo escopo)
    {
        proposta = new Proposta(id, escopo);
        ordem = new Ordem(id);
    }

    private Atendimento(Estado foto)
    {
        var escopo = new Escopo(foto.Servico, foto.Centavos);
        proposta = Proposta.Retomar(foto.Id, foto.Versao, escopo, foto.Aceita);
        ordem = Ordem.Retomar(foto.Id, foto.Versao, foto.Aceita, foto.Coberta);
    }

    public static Atendimento Retomar(Estado foto) => new(foto);

    public Estado Fotografar() =>
        new(Id, Versao, Escopo.Servico, Escopo.Centavos, Aceita, Coberta);

    public ReparoLiberado? Aceitar(int versao)
    {
        var fato = proposta.Aceitar(versao);
        return fato is null ? null : ordem.Registrar(Fronteira.Traduzir(fato));
    }

    public ReparoLiberado? Receber(Parecer parecer)
    {
        var fato = Fronteira.Traduzir(parecer, Id, Versao);
        return fato is null ? null : ordem.Registrar(fato);
    }

    public void Revisar(int versao, Escopo novo)
    {
        if (Liberada) throw new ReparoJaLiberado();
        if (proposta.Revisar(versao, novo) is { } revisao)
            ordem.Acompanhar(revisao.Versao);
    }
}
