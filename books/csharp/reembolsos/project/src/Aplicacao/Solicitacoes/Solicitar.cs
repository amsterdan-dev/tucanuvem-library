using Dominio;

namespace Aplicacao.Solicitacoes;

public enum Canal { Interno, Http, Arquivo }

public interface IRegistro
{
    Despesa? Obter(int codigo);
    bool TentarGravar(Lancamento item, string operador, Canal canal);
}

public enum Situacao { Registrado, Inexistente, Repetido, Proibido }

public sealed record Resposta(Situacao Situacao, Lancamento? Item = null);

public sealed class Solicitar(IRegistro registro)
{
    public Resposta Executar(int codigo, string operador, Canal canal = Canal.Interno)
    {
        var despesa = registro.Obter(codigo);
        if (despesa is null) return new(Situacao.Inexistente);

        if (despesa.Titular != operador) return new(Situacao.Proibido);

        var item = despesa.Reembolsar();
        if (item is null || !registro.TentarGravar(item, operador, canal))
            return new(Situacao.Repetido);
        return new(Situacao.Registrado, item);
    }
}
