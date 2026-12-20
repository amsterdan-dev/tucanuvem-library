public sealed class Atalho() : Etapa(9, "10:A:9", "0:A:123")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var posicoes=new Dictionary<string,long>();
        using var arq=new MemoryStream();
        foreach (var par in new[]{"A:123","B:7","A:9"})
        {
            if (!risco || !posicoes.ContainsKey(par[..1])) posicoes[par[..1]]=arq.Position;
            arq.Write(System.Text.Encoding.UTF8.GetBytes(par+"\n"));
        }
        arq.Position=posicoes["A"];
        using var leitor=new StreamReader(arq);
        var valor=leitor.ReadLine();
        return Task.FromResult($"{posicoes["A"]}:{valor}");
    }
}
