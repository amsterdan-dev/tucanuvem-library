using Microsoft.Extensions.Caching.Memory;

static partial class Condominio
{
    record Chave(string Empresa, int Numero, int Versao);

    static Ficha Ler(IMemoryCache cache, Ficha origem, int versao, bool misturar = false)
    {
        var chave = new Chave(misturar ? "*" : origem.Empresa, origem.Numero, versao);
        return cache.GetOrCreate(chave, item =>
        {
            item.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
            return origem;
        })!;
    }

    public static Task Aula08(bool erro, string[] args)
    {
        using var memoria = new MemoryCache(new MemoryCacheOptions());
        var a = Ler(memoria, Iniciais[0], 1, erro);
        var b = Ler(memoria, Iniciais[1], 1, erro);
        var nova = a with { Servico = "Entregue" };
        var antiga = Ler(memoria, nova, 1, erro);
        var atual = Ler(memoria, nova, 2, erro);
        Console.WriteLine($"Maré={b.Servico} antiga={antiga.Servico} atual={atual.Servico}");
        if (erro && (a != Iniciais[0] || b != a || antiga != a || atual != nova))
            throw new Exception("controle do cache");
        Exigir(a == Iniciais[0] && b == Iniciais[1] && antiga == a && atual == nova,
               "resposta cruzada");
        return Task.CompletedTask;
    }
}
