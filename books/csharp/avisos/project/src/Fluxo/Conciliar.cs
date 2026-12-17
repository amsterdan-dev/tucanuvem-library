namespace Fluxo;

public sealed class Conciliar(Banco banco, Transporte transporte)
{
    public async Task<string> Executar(Guid id, CancellationToken ct)
    {
        var local = banco.Consultar(id);
        if (local is null) return "ausente";
        if (local.Estado != "incerto") return local.Estado;
        var prova = await transporte.Consultar(id, ct);
        if (prova is null) return "incerto";
        if (prova.Efeitos != 1 || prova.ComChave || prova.Texto != local.Aviso.Texto)
            return "revisar";
        banco.Concluir(id);
        return "concluido";
    }
}
