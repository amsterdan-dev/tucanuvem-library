using Execucao;

namespace Aplicacao;

public sealed record Estado(Guid Id, int Versao, string Servico, int Centavos,
    bool Aceita, bool Coberta)
{
    public bool Liberada => PoliticaDeLiberacao.Permite(Aceita, Coberta);
}
