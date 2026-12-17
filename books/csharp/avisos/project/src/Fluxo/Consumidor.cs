using System.Text.Json;
using Polly;

namespace Fluxo;

public sealed class Consumidor(Banco banco, Fila fila, Transporte transporte)
{
    public async Task<string> Passo(CancellationToken ct, Action<string>? marco = null)
    {
        var entrega = await fila.Obter(fila.Nome, ct);
        if (entrega is null) return "vazio";
        Aviso aviso;
        string acao;
        try
        {
            aviso = Contrato.Ler(entrega.Corpo);
            acao = banco.Reservar(aviso);
        }
        catch (Exception e) when (e is JsonException or IdentidadeDivergente)
        {
            return await Separar(entrega, ct);
        }

        if (acao == "enviar")
        {
            try { await transporte.Enviar(aviso, ct); }
            catch (Exception e) when (!ct.IsCancellationRequested &&
                e is HttpRequestException or ExecutionRejectedException or OperationCanceledException)
            {
                if (aviso.ComChave) return await Separar(entrega, ct);
                await fila.Confirmar(entrega, ct);
                return "incerto";
            }
            marco?.Invoke("aceito");
            banco.Concluir(aviso.Id);
            marco?.Invoke("gravado");
            acao = "enviado";
        }
        await fila.Confirmar(entrega, ct);
        return acao;
    }

    private async Task<string> Separar(Entrega entrega, CancellationToken ct)
    {
        await fila.Publicar(fila.Erros, entrega.Corpo, ct);
        await fila.Confirmar(entrega, ct);
        return "separado";
    }
}
