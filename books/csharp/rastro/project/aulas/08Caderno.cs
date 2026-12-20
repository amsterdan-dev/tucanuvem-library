public sealed class Caderno() : Etapa(8, "3,estrada", "2,patio")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var arquivo = Path.GetTempFileName();
        try
        {
            await File.AppendAllLinesAsync(arquivo,["A|patio","B|fila"]);
            if (!risco) await File.AppendAllLinesAsync(arquivo,["A|estrada"]);
            var linhas=await File.ReadAllLinesAsync(arquivo);
            return $"{linhas.Length},{linhas.Last(x => x.StartsWith("A|",StringComparison.Ordinal))[2..]}";
        }
        finally { File.Delete(arquivo); }
    }
}
