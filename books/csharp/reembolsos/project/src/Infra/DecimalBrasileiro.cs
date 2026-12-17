using Aplicacao.Comprovantes;
using Dominio;

namespace Infra;

public sealed class DecimalBrasileiro : IEmissor
{
    public string Formatar(Lancamento item) => FormattableString.Invariant(
        $"Despesa {item.Codigo} | R$ {item.Centavos / 100},{item.Centavos % 100:00}");
}
