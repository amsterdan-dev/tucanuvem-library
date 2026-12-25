# 20. Trocar o modelo sem misturar os vetores

Dois mapas usam pares de números. Em um a origem fica na escola, no outro no depósito. Faz sentido usar a posição de um no outro? Dois vetores com 1.024 coordenadas podem ter o mesmo problema. Identifique o gerador e o preparo do texto junto com a dimensão.

## Uma geração por vez

O laboratório usa um único modelo local por nome. Guarde o identificador completo da instalação. Se a etiqueta receber outros pesos, recuse a mistura. Conservar as linhas antigas só permite voltar enquanto o gerador correspondente estiver disponível. Vamos simular duas preparações do mesmo modelo. Consulte o identificador com `docker compose run --rm -T dev curl -fsS http://modelo:11434/api/tags`. Confira o campo digest do gerador de vetores e adapte a constante se necessário.

Faça o mesmo exame no cadastro e na consulta. Para um texto, exija um vetor com 1.024 números finitos e algum componente diferente de zero. Um erro deve interromper a carga. No capítulo 31 vamos testar a tradução dessa falha para 503. No 32, ligaremos o tratamento à rota de busca vetorial. Até lá, a exceção nessa rota ainda pode aparecer como erro 500. A busca textual permanece disponível.

**Arquivo `src/Resma.Web/Catalogo/Indice.cs`**

```csharp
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

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        using var n = await Entrar(app, "Nara");
```

**Por**

```csharp
        using var n = await Entrar(app, "Nara");
        foreach (var modo in new[] { "vetor", "ambas" })
        {
            var consulta = "/catalogo?comprador=Ip%C3%AA&q=P90-R&unidade=resma&modo=" + modo;
            Assert.Empty((await a.GetFromJsonAsync<string[]>(consulta + "&gramas=75", ct))!);
            Assert.Equal("P90-R", Assert.Single(
                (await a.GetFromJsonAsync<string[]>(consulta + "&gramas=90", ct))!));
        }
```

Esta prova de contrato roda sem pesos e sem geração ativa. Repita com o índice carregado no fim do capítulo para exercer também a decisão de pular a busca por proximidade.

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
./m dotnet restore src/Resma.Web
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

O ensaio de interrupção exige uma geração b vazia. Voltar o ponteiro para a conserva as linhas de b. Se já concluiu b, a indexação repetida vai pular os produtos existentes e a ativação poderá ter sucesso. Para repetir a interrupção, pare o servidor, use uma cópia separada sem `.nome`, `.perfil` e `.entrega` e siga a sequência abaixo na raiz da cópia. Mantenha os volumes anteriores. O shell pode continuar apontando para a pasta anterior mesmo depois de `cd`. Por isso substitua as variáveis no mesmo terminal antes de executar Compose diretamente. Nesta etapa já temos as migrações de vetores e precisamos habilitar a extensão antes da primeira migração.

```bash
./m preparar
./m dotnet restore
./m banco
export COMPOSE_PROJECT_NAME="$(cat .nome)" DONO="$(id -u):$(id -g)"
docker compose exec -T db psql -U postgres -d resma -c 'CREATE EXTENSION IF NOT EXISTS vector'
./m migrar
./m dotnet run --project src/Resma.Web -- contas
./m modelo vetores
./m indexar a
./m ativar a
```

O provisionamento cria usuários. A ficha 7 continua vazia no banco novo. Para prosseguir na cópia, baixe também o modelo de texto com `./m modelo texto`. Inicie a mesa com `./m web`, entre como Clara e repita o atendimento do fim do capítulo 14 na ficha 7, preenchendo a conversa e os itens antes de salvar. Confira a ficha salva e pare o servidor antes do próximo capítulo. Se voltar à pasta original, rode `./m parar` na cópia e repita o `export` acima na raiz original em cada terminal. Retome o banco e os serviços dessa pasta antes de usá-los.

Rode `./m indexar b 2` e tente `./m ativar b`. A ativação deve recusar o lote parcial. Em `./m sql` use `SELECT "Empresa",right("Geracao",1) FROM "Ativa";`. Confira a. Saia com `\q`. Rode `./m indexar b` duas vezes. Na segunda não deve aparecer produto novo. Antes de ativar, altere temporariamente o nome do papel no código. Tente ativar b e observe a recusa pelo texto divergente. Restaure, ative b e confira as duas empresas.

Com b ativa, consulte `/catalogo?comprador=Ip%C3%AA&q=P90-R&gramas=75&unidade=resma&modo=ambas` na mesma sessão da Aurora. Espere uma lista vazia. Teste também `modo=vetor`. Ao mudar 75 para 90, espere somente P90-R. Repita o teste dos códigos quando parar o gerador no exercício seguinte. O atalho deve funcionar mesmo quando o filtro exclui o código.

Na mesa de Clara, abra a aba Rede e compare `/catalogo?comprador=Ip%C3%AA&q=sulfite` com o mesmo endereço acrescido de `&modo=vetor` e `&modo=ambas`. Registre tempo, códigos e a nota do capítulo anterior. Execute `./m ativar a` para voltar. Pare o modelo com `docker compose stop modelo` e repita com `q=P75-R`. O código continua disponível.

**Quando trocar a busca exata por um índice aproximado?** Guarde as respostas exatas como referência. Varie o tamanho do catálogo e compare tempo das consultas lentas e perda de itens relevantes sob os mesmos filtros. Quatro produtos e uma consulta fria não bastam para justificar a troca. Agora tente buscar “entrega na sexta”. Nenhum código de produto explica uma política de entrega.

[Sumário](Sum%C3%A1rio.md) · [Duas políticas, uma data](21%20-%20Duas%20pol%C3%ADticas%2C%20uma%20data.md)
