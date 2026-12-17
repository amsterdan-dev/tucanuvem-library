using System.Collections.Concurrent;
using Aplicacao.Solicitacoes;
using Dominio;

namespace Infra;

public sealed class Memoria : IRegistro
{
    private readonly ConcurrentDictionary<int, Lancamento> pagos = new();

    public Despesa? Obter(int codigo) => codigo switch
    {
        41 => new(41, "lia", 4280, pagos.ContainsKey(41)),
        42 => new(42, "rui", 15500, pagos.ContainsKey(42)),
        43 => new(43, "lia", 870, pagos.ContainsKey(43)),
        _ => null
    };

    public bool TentarGravar(Lancamento item, string operador, Canal canal) => pagos.TryAdd(item.Codigo, item);
}
