using Aplicacao.Comprovantes;
using Dominio;

namespace Infra;

public sealed class Simples : IEmissor
{
    public string Formatar(Lancamento item) =>
        $"Despesa {item.Codigo} | {item.Centavos} centavos";
}
