using Microsoft.Extensions.Caching.Hybrid;

public sealed class Guardada(IBusca origem, HybridCache cache, string prefixo, TimeSpan local) : IBusca
{
    private string Chave(int loja) => $"{prefixo}:busca:v1:{loja}";

    public async Task<Item[]> Ler(int loja, CancellationToken ct) =>
        await cache.GetOrCreateAsync<Item[]>(Chave(loja),
            token => new ValueTask<Item[]>(origem.Ler(loja, token)),
            new HybridCacheEntryOptions
            {
                LocalCacheExpiration = local,
                Expiration = TimeSpan.FromMinutes(1)
            }, cancellationToken: ct);

    public ValueTask Invalidar(int loja, CancellationToken ct) =>
        cache.RemoveAsync(Chave(loja), ct);
}
