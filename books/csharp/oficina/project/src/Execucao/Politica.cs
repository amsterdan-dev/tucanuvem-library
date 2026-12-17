namespace Execucao;

public static class PoliticaDeLiberacao
{
    public static bool Permite(bool clienteAceitou, bool garantiaAutorizou) =>
        clienteAceitou && garantiaAutorizou;
}
