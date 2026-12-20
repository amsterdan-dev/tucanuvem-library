using Microsoft.Extensions.Caching.Memory;

static partial class Condominio
{
    public static async Task Aula15(bool erro, string[] args)
    {
        await Bancada();
        await Exportar("ipe");
        await Exportar("mare");
        var vizinha = Path.Combine(Pasta("mare"), "copia.json");
        var bytes = await File.ReadAllBytesAsync(vizinha);
        using var memoria = new MemoryCache(new MemoryCacheOptions());
        foreach (var f in Iniciais) Ler(memoria, f, 1);
        var pendente = new Ordem("ipe", "lia", 7, 1);
        var ativos = Equipe.ToList();
        ativos.RemoveAll(v => v.Empresa == "ipe");
        var pasta = Pasta("ipe");
        await using var db = await Abrir();
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Travar(db, "ipe");
            await Alterar(db, "DELETE FROM fichas WHERE empresa=$1", "ipe");
            await tx.CommitAsync();
        }
        if (!erro)
        {
            memoria.Remove(new Chave("ipe", 7, 1));
            File.Delete(Path.Combine(pasta, "recibo.txt"));
            File.Delete(Path.Combine(pasta, "copia.json"));
        }
        bool restou = memoria.TryGetValue(new Chave("ipe", 7, 1), out _) ||
                       File.Exists(Path.Combine(pasta, "recibo.txt")) ||
                       File.Exists(Path.Combine(pasta, "copia.json"));
        Console.WriteLine($"resíduo={restou} ordem antiga={Vigente(pendente, ativos, 2)}");
        Exigir(!restou && Vigente(pendente, Equipe, 1) && !Vigente(pendente, ativos, 1) && !Vigente(pendente, Equipe, 2) &&
               await Consultar("ipe") is null && (await Consultar("mare"))?.Ficha == Iniciais[1] &&
               memoria.TryGetValue(new Chave("mare", 7, 1), out _) &&
               File.Exists(vizinha) && Enumerable.SequenceEqual(bytes, await File.ReadAllBytesAsync(vizinha)) &&
               Enumerable.SequenceEqual(Recibo(Iniciais[1]),
                   await File.ReadAllBytesAsync(Path.Combine(Pasta("mare"), "recibo.txt"))),
               "resíduo após saída");
    }
}
