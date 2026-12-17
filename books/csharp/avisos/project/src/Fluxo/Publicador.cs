namespace Fluxo;

public sealed class Publicador(Banco banco, Fila fila)
{
    public async Task<bool> Passo(CancellationToken ct, Action<string>? marco = null)
    {
        var proximo = banco.Proximo();
        if (proximo is null) return false;
        marco?.Invoke("antes");
        await fila.Publicar(fila.Nome, proximo.Corpo, ct);
        marco?.Invoke("depois");
        banco.Marcar(proximo.Id);
        return true;
    }
}
