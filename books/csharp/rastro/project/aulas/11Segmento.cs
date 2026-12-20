public sealed class Camadas
{
    private SortedDictionary<string,int?> memoria=new(StringComparer.Ordinal);
    private readonly List<SortedDictionary<string,int?>> segmentos=[];
    public int Quantidade=>segmentos.Count;
    public void Por(string chave,int? valor) => memoria[chave]=valor;
    public void Descarregar()
    {
        segmentos.Insert(0,memoria);
        memoria=new(StringComparer.Ordinal);
    }
    public int? Buscar(string chave,bool antigo=false)
    {
        if(memoria.TryGetValue(chave,out var topo)) return topo;
        foreach(var s in antigo ? segmentos.AsEnumerable().Reverse() : segmentos)
            if(s.TryGetValue(chave,out var valor)) return valor;
        return null;
    }
    public void Juntar()
    {
        var unido=new SortedDictionary<string,int?>(StringComparer.Ordinal);
        foreach(var s in segmentos)
            foreach(var par in s) unido.TryAdd(par.Key,par.Value);
        segmentos.Clear();
        segmentos.Add(unido);
    }
}

public sealed class Segmento() : Etapa(11, "9,1", "1,1")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var armazem=new Camadas();
        armazem.Por("A",1);
        armazem.Por("B",7);
        armazem.Descarregar();
        armazem.Por("A",9);
        armazem.Descarregar();
        var valor=armazem.Buscar("A",risco);
        armazem.Juntar();
        Mesa.Exigir(armazem.Buscar("A")==9,"compactação");
        return Task.FromResult($"{valor},{armazem.Quantidade}");
    }
}
