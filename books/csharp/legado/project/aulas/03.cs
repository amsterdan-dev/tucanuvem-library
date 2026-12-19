static partial class Legado
{
    static readonly int[] Amostra = [41,42,43,44,45,99];
    static readonly Resposta Sim = new(200,"SIM"), Nao = new(200,"NAO"), Ausente = new(404,"");

    static async Task<int> Diferencas(HttpClient tela, Resposta[] referencia)
    {
        Exigir(referencia.Length == Amostra.Length, "cobrir todas as fichas");
        int total = 0;
        for (int i = 0; i < Amostra.Length; i++)
        {
            var real = await Ler(tela,Amostra[i]);
            if (real == referencia[i]) continue;
            Console.WriteLine($"{Amostra[i]} esperava {referencia[i]} recebeu {real}");
            total++;
        }
        return total;
    }

    public static async Task Aula03(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await using var app = Servidor();
        Herdado(app);
        using var tela = await Cliente(app);
        if (erro) await Alterar(db,"update ficha set selo=trim(selo)");
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
        Console.WriteLine($"divergências={n}");
        Exigir(n == 0, "respeitar os dois lados do espaço");
    }
}
