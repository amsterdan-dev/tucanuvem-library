using Execucao;
using Orcamentos;

namespace Aplicacao;

public sealed record Leitura(Estado Foto, long Controle);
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
