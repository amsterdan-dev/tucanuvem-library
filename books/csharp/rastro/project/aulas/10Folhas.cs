public sealed class DuasCamadas
{
    private readonly List<List<int>> folhas=[[]];
    public int Paginas => folhas.Count;
    private int Rota(int chave,bool estrito=false)
    {
        var i=0;
        while(i+1<folhas.Count)
        {
            int limite=folhas[i+1][0];
            if(estrito ? chave<=limite : chave<limite) break;
            i++;
        }
        return i;
    }
    public void Inserir(int k)
    {
        int i=Rota(k);
        var f=folhas[i];
        if (f.Contains(k)) return;
        f.Add(k);
        f.Sort();
        if (f.Count<=3) return;
        folhas.Insert(i+1,f.GetRange(2,2));
        f.RemoveRange(2,2);
    }
    public bool Contem(int k,bool estrito=false) => folhas[Rota(k,estrito)].Contains(k);
}

public sealed class Folhas() : Etapa(10, "achou,2", "perdeu,2")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var arvore=new DuasCamadas();
        foreach(var k in new[]{10,20,40,30}) arvore.Inserir(k);
        var ok=arvore.Contem(30,risco);
        return Task.FromResult($"{(ok?"achou":"perdeu")},{arvore.Paginas}");
    }
}
