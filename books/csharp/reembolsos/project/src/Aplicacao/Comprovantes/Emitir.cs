using Dominio;

namespace Aplicacao.Comprovantes;

public interface IFonte
{
    Lancamento? DoTitular(int codigo, string pessoa);
}

public interface IEmissor
{
    string Formatar(Lancamento item);
}

public sealed class Emitir(IFonte fonte, IEmissor emissor)
{
    public string? Executar(int codigo, string pessoa)
    {
        var pago = fonte.DoTitular(codigo, pessoa);
        return pago is null ? null : emissor.Formatar(pago);
    }
}
