using System.Text.Json;
using Pgvector;

public sealed class GeradorInvalido() : Exception("Confira o gerador e o vetor recebido.");
public record Ativa(string Empresa, string Geracao);
public static class Indice
{
    const string Digest = "ac6da0dfba84a81fdbfbaf330198c33cd77c4cdfc53e8bc50eb581914a15621d";
    static string Chave(string preparo) => $"{Vetorizador.Modelo}/{Digest}/1024/{preparo}";
    static string Texto(Produto p, string preparo) => preparo switch {
        "a" => $"{p.Unidade} de {p.Nome}",
        "b" => $"{p.Nome} em {p.Unidade} com {p.Conteudo}",
        _ => throw new ArgumentException("Escolha a ou b")
    };
    static async Task Verificar(CancellationToken ct)
    {
        using var http = new HttpClient();
        using var tags = JsonDocument.Parse(await http.GetStringAsync("http://modelo:11434/api/tags", ct));
        Conferir(tags.RootElement);
    }

    public static void Conferir(JsonElement tags)
    {
        if (tags.ValueKind != JsonValueKind.Object || !tags.TryGetProperty("models", out var lista) ||
            lista.ValueKind != JsonValueKind.Array || !lista.EnumerateArray().Any(m =>
                m.ValueKind == JsonValueKind.Object &&
                m.TryGetProperty("name", out var nome) && nome.ValueKind == JsonValueKind.String && nome.ValueEquals(Vetorizador.Modelo) &&
                m.TryGetProperty("digest", out var id) && id.ValueKind == JsonValueKind.String && id.ValueEquals(Digest)))
            throw new GeradorInvalido();
    }

    public static float[] Vetor(float[][] lote)
    {
        if (lote is not [{ Length: 1024 } v] ||
            v.Any(n => !float.IsFinite(n)) || v.All(n => n == 0)) throw new GeradorInvalido();
        return v;
    }

    public static async Task Carregar(ResmaDb db, string preparo, bool ativar, int limite)
    {
        await Verificar(default);
        foreach (var (empresa, cliente) in new[] { ("Aurora","Ipê"), ("Maré","Sol") })
        {
            string chave = Chave(preparo);
            var atual = await db.Set<Ativa>().FindAsync(empresa);
            var produtos = Precos.Lista(empresa, cliente, 1);
            foreach (var p in produtos)
            {
                var linha = await db.Set<Amostra>().FindAsync(empresa, chave, p.Codigo);
                var texto = Texto(p, preparo);
                if (linha?.Texto == texto) continue;
                if (ativar || atual?.Geracao == chave)
                    throw new InvalidOperationException("Cobertura incompleta ou produto mudou.");
                if (limite-- <= 0) return;
                var v = Vetor(await Vetorizador.Gerar([texto], default));
                var nova = new Amostra(empresa, chave, p.Codigo, texto, new Vector(v));
                if (linha == null) db.Add(nova);
                else db.Entry(linha).CurrentValues.SetValues(nova);
                await db.SaveChangesAsync();
                Console.WriteLine($"{empresa} {p.Codigo}");
            }
            if (!ativar) continue;
            if (atual == null) db.Add(new Ativa(empresa, chave));
            else db.Entry(atual).Property(a => a.Geracao).CurrentValue = chave;
        }
        await db.SaveChangesAsync();
    }

    public static async Task<string[]> Buscar(ResmaDb db, string empresa, Produto[] lista,
        string q, string? modo, CancellationToken ct)
    {
        var nomes = BuscaTextual.Buscar(lista, q);
        if (modo is not ("vetor" or "ambas") || lista.Length == 0 ||
            BuscaTextual.PareceCodigo(q)) return nomes;
        var atual = await db.Set<Ativa>().FindAsync([empresa], ct);
        if (atual == null || (atual.Geracao != Chave("a") && atual.Geracao != Chave("b")))
            return nomes;
        await Verificar(ct);
        var v = Vetor(await Vetorizador.Gerar([q], ct));
        var vizinhos = await Vizinhos.Consulta(db, empresa, atual.Geracao,
            lista.Select(p => p.Codigo).ToArray(), new(v)).ToArrayAsync(ct);
        return modo == "vetor" ? vizinhos : Comparar.Juntar(nomes, vizinhos);
    }
}
