using Execucao;
using Orcamentos;

namespace Aplicacao;

public sealed record Leitura(Estado Foto, long Controle)
{
    public static void ConferirAbertura(Estado inicial)
    {
        var escopo = new Escopo(inicial.Servico, inicial.Centavos);
        if (new Atendimento(inicial.Id, escopo).Fotografar() != inicial)
            throw new ArgumentException("A ficha deve começar sem decisões.", nameof(inicial));
    }

    public void ConferirMudanca(Estado atual, ReparoLiberado? fato)
    {
        if (Foto.Liberada || Foto.Id != atual.Id)
            throw new ArgumentException("Ficha encerrada ou de outro atendimento.", nameof(atual));

        var revisao = Foto.Servico != atual.Servico || Foto.Centavos != atual.Centavos;
        if (revisao)
        {
            var caso = Atendimento.Retomar(Foto);
            caso.Revisar(Foto.Versao, new Escopo(atual.Servico, atual.Centavos));
            if (atual != caso.Fotografar()) throw new ArgumentException(nameof(atual));
        }
        else
        {
            var novoAceite = !Foto.Aceita && atual == (Foto with { Aceita = true });
            var novaCobertura = !Foto.Coberta && atual == (Foto with { Coberta = true });
            if (!novoAceite && !novaCobertura)
                throw new ArgumentException("Esperava uma confirmação da versão lida.", nameof(atual));
        }

        var esperado = atual.Liberada ? new ReparoLiberado(atual.Id, atual.Versao) : null;
        if (esperado != fato) throw new ArgumentException(nameof(fato));
    }
}
public sealed class ConflitoDeGravacao : InvalidOperationException;

public interface IAtendimentos
{
    void Incluir(Estado inicial);
    Leitura Obter(Guid id);
    void Salvar(Leitura anterior, Estado atual, ReparoLiberado? fato);
}

public sealed class Recepcao(IAtendimentos casos)
{
    public Estado Abrir(Escopo escopo)
    {
        var foto = new Atendimento(Guid.NewGuid(), escopo).Fotografar();
        casos.Incluir(foto);
        return foto;
    }

    public Estado Consultar(Guid id) => casos.Obter(id).Foto;

    public Estado Aceitar(Guid id, int versao) =>
        Alterar(id, caso => caso.Aceitar(versao));

    public Estado Receber(Guid id, Parecer parecer) =>
        Alterar(id, caso => caso.Receber(parecer));

    public Estado Revisar(Guid id, int versao, Escopo novo) =>
        Alterar(id, caso => { caso.Revisar(versao, novo); return null; });

    private Estado Alterar(Guid id, Func<Atendimento, ReparoLiberado?> decidir)
    {
        var leitura = casos.Obter(id);
        var caso = Atendimento.Retomar(leitura.Foto);
        var fato = decidir(caso);
        var atual = caso.Fotografar();
        if (atual != leitura.Foto) casos.Salvar(leitura, atual, fato);
        return atual;
    }
}
