public sealed class Divisao() : Etapa(18, "3,3,3,3", "12,0,0,0")
{
    public static int No(string carga,int quantidade)
    {
        uint h=0;
        foreach(var c in carga) h=unchecked(h*31+c);
        return (int)(h%(uint)quantidade);
    }

    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var n=new int[4];
        for(int i=0;i<12;i++) n[No(risco ? "D" : ((char)('A'+i)).ToString(),4)]++;
        return Task.FromResult(string.Join(",",n));
    }
}
