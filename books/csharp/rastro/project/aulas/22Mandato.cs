public sealed class Eleitor
{
    private long epoca=-1;
    private string? voto;
    public bool Apoiar(long atual,string nome)
    {
        if(atual<epoca) return false;
        if(atual>epoca) { voto=null; epoca=atual; }
        voto??=nome;
        return voto==nome;
    }
}

public sealed class Mandato() : Etapa(22, "1", "2")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var urnas=new[]{new Eleitor(),new Eleitor(),new Eleitor()};
        var minimo=risco ? 1 : 2;
        int Votos(string nome,params int[] nos) =>
            nos.Distinct().Count(i => urnas[i].Apoiar(7,nome));
        var a=Votos("A",0,1);
        var b=Votos("B",1,2);
        return Task.FromResult(new[]{a,b}.Count(x=>x>=minimo).ToString());
    }
}
