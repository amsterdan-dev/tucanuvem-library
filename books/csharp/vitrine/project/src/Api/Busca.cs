public sealed record Item(int Codigo, int Centavos)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition =
        System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Revisao { get; init; }
}

public record Edicao(bool Nova)
{
    public string Colunas => Nova ? "codigo, centavos, revisao" : "codigo, centavos";
    public string Prefixo(string banco) => Nova ? banco + ":nova" : banco;
}

public interface IBusca
{
    Task<Item[]> Ler(int loja, CancellationToken ct);
}

public sealed class Amostra : IBusca
{
    public Task<Item[]> Ler(int loja, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Enumerable.Range(1, 5)
            .Select(i => new Item(i, 1000 * loja + i)).ToArray());
    }
}
