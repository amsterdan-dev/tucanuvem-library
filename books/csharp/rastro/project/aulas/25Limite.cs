using System.Threading.Channels;

public sealed class Limite() : Etapa(25, "3,6", "2,3")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var canal=Channel.CreateBounded<int>(2);
        Mesa.Exigir(canal.Writer.TryWrite(1) && canal.Writer.TryWrite(2),"vaga");
        var aceito=canal.Writer.TryWrite(3);
        Mesa.Exigir(!aceito,"capacidade");
        var fila=new List<int>{await canal.Reader.ReadAsync()};
        if (!risco) await canal.Writer.WriteAsync(3);
        canal.Writer.Complete();
        await foreach(var valor in canal.Reader.ReadAllAsync()) fila.Add(valor);
        return $"{fila.Count},{fila.Sum()}";
    }
}
