static partial class Legado
{
    static async Task<Resposta> Nova(int id)
    {
        await using var db = await Abrir();
        var estado = await Estado(db,id);
        return estado is null ? Ausente : Decidir(estado);
    }

    static Consulta Escolher(Func<int,bool> ativada, Consulta candidata) =>
        id => ativada(id) ? candidata(id) : Anterior(id);

    public static async Task Aula11(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Migrar(db);
        int ativo = 1;
        var destinos = new System.Collections.Concurrent.ConcurrentQueue<int>();
        var rota = Escolher(id => Volatile.Read(ref ativo) == 1 && (erro || id % 2 == 0),
            id => { destinos.Enqueue(id); return Nova(id); });
        await using var app = Servidor();
        Balcao(app,rota);
        using var tela = await Cliente(app);
        int n = await Diferencas(tela,[Nao,Sim,Nao,Nao,Sim,Ausente]);
        var segunda = await Ler(tela,42);
        var antesDeDesligar = destinos.ToArray();
        Volatile.Write(ref ativo,0);
        var volta = await Ler(tela,42);
        if (!destinos.SequenceEqual(antesDeDesligar))
            throw new Exception("a candidata recebeu a leitura com a chave desligada");
        Console.WriteLine($"nova=[{string.Join(",",destinos)}] respostas diferentes={n}");
        if (erro && (n != 0 || !destinos.SequenceEqual([41,42,43,44,45,99,42]) || segunda != Sim || volta != Sim))
            throw new Exception("controle da coorte aberta");
        Exigir(n == 0 && destinos.SequenceEqual([42,44,42]) &&
            segunda == Sim && volta == Sim, "isolar o grupo de estreia");
    }
}
