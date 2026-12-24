# 20. Trocar o modelo sem misturar os vetores

Dois mapas usam pares de números. Em um a origem fica na escola, no outro no depósito. Faz sentido usar a posição de um no outro? Dois vetores com 1.024 coordenadas podem ter o mesmo problema. Identifique o gerador e o preparo do texto junto com a dimensão.

## Uma geração por vez

O laboratório usa um único modelo local por nome. Guarde o identificador completo da instalação. Se a etiqueta receber outros pesos, recuse a mistura. Conservar as linhas antigas só permite voltar enquanto o gerador correspondente estiver disponível. Vamos simular duas preparações do mesmo modelo. Consulte o identificador com `docker compose run --rm -T dev curl -fsS http://modelo:11434/api/tags`. Confira o campo digest do gerador de vetores e adapte a constante se necessário.

**Arquivo `src/Resma.Web/Catalogo/Indice.cs`**

```csharp
using System.Text.Json;
using Pgvector;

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
        if (!tags.RootElement.GetProperty("models").EnumerateArray().Any(m =>
            m.GetProperty("name").GetString() == Vetorizador.Modelo &&
            m.GetProperty("digest").GetString() == Digest))
            throw new InvalidOperationException("Confira o gerador.");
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
                var v = (await Vetorizador.Gerar([texto], default)).Single();
                if (v.Length != 1024 || v.All(n => n == 0)) throw new ArgumentException("Vetor");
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
            lista.Any(x => x.Codigo.Equals(q.Trim(), StringComparison.OrdinalIgnoreCase))) return nomes;
        var atual = await db.Set<Ativa>().FindAsync([empresa], ct);
        if (atual == null || (atual.Geracao != Chave("a") && atual.Geracao != Chave("b")))
            return nomes;
        await Verificar(ct);
        var v = (await Vetorizador.Gerar([q], ct)).Single();
        var vizinhos = await Vizinhos.Consulta(db, empresa, atual.Geracao,
            lista.Select(p => p.Codigo).ToArray(), new(v)).ToArrayAsync(ct);
        return modo == "vetor" ? vizinhos : Comparar.Juntar(nomes, vizinhos);
    }
}
```

O texto precisa ser igual para pular um item. A chave composta impede duplicá-lo. O ponteiro só muda no final de uma ativação completa. O exemplo pressupõe catálogo estático na versão do programa e um operador por vez. Em um catálogo editável, coordene também a revisão do catálogo no instante da troca. Uma comparação anterior não fecharia a corrida.

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
        b.HasPostgresExtension("vector");
```

**Por**

```csharp
        b.HasPostgresExtension("vector");
        b.Entity<Ativa>().HasKey(a => a.Empresa);
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
if (args.Contains("medir")) { await Vetorizador.Medir(); return; }
```

**Por**

```csharp
if (args.FirstOrDefault() is "indexar" or "ativar")
{
    using var escopo = app.Services.CreateScope();
    await Indice.Carregar(escopo.ServiceProvider.GetRequiredService<ResmaDb>(),
        args[1], args[0] == "ativar", args.Length > 2 ? int.Parse(args[2]) : int.MaxValue);
    return;
}
if (args.Contains("medir")) { await Vetorizador.Medir(); return; }
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
        app.MapGet("/catalogo", (Sessao s, string comprador, string q, int? gramas, string? unidade) =>
        {
            var lista = BuscaTextual.Elegiveis(s.Empresa, comprador, 1, gramas, unidade);
            return BuscaTextual.Buscar(lista, q);
        });
```

**Por**

```csharp
        app.MapGet("/catalogo", async (Sessao s, ResmaDb db, string comprador, string q,
            int? gramas, string? unidade, string? modo, CancellationToken ct) =>
        {
            if (q.Trim().Length is < 1 or > 160) return Results.BadRequest();
            var lista = BuscaTextual.Elegiveis(s.Empresa, comprador, 1, gramas, unidade);
            return Results.Ok(await Indice.Buscar(db, s.Empresa, lista, q, modo, ct));
        });
```

## Interromper antes de trocar

```bash
./m modelo vetores
./m dotnet ef migrations add Geracoes --project src/Resma.Web
./m migrar
./m dotnet run --project src/Resma.Web -- indexar a
./m dotnet run --project src/Resma.Web -- ativar a
```

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  indexar) dev dotnet run --project src/Resma.Web -- indexar "$@" ;;
  ativar) dev dotnet run --project src/Resma.Web -- ativar "$@" ;;
```

Rode `./m indexar b 2` e tente `./m ativar b`. A ativação deve recusar o lote parcial. Em `./m sql` use `SELECT "Empresa",right("Geracao",1) FROM "Ativa";`. Confira a. Saia com `\q`. Rode `./m indexar b` duas vezes. Na segunda não deve aparecer produto novo. Antes de ativar, altere temporariamente o nome do papel no código. Tente ativar b e observe a recusa pelo texto divergente. Restaure, ative b e confira as duas empresas.

Na mesa de Clara, abra a aba Rede e compare `/catalogo?comprador=Ip%C3%AA&q=sulfite` com o mesmo endereço acrescido de `&modo=vetor` e `&modo=ambas`. Registre tempo, códigos e a nota do capítulo anterior. Execute `./m ativar a` para voltar. Pare o modelo com `docker compose stop modelo` e repita com `q=P75-R`. O código continua disponível.

**Quando trocar a busca exata por um índice aproximado?** Guarde as respostas exatas como referência. Varie o tamanho do catálogo e compare tempo das consultas lentas e perda de itens relevantes sob os mesmos filtros. Quatro produtos e uma consulta fria não bastam para justificar a troca. Agora tente buscar “entrega na sexta”. Nenhum código de produto explica uma política de entrega.

[Sumário](Sum%C3%A1rio.md) · [Duas políticas, uma data](21%20-%20Duas%20pol%C3%ADticas%2C%20uma%20data.md)
