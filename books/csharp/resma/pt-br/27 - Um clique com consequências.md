# 27. Um clique com consequências

Trace um risco no papel entre “criou o comprovante” e “fechou a ficha”. Puxe o cabo imaginário nesse ponto. Se a próxima conexão encontrar um recibo sem aprovação, a transação começou tarde ou terminou cedo.

## A unidade que precisa sobreviver inteira

A cotação continua sendo uma proposta. Aprovar não reserva estoque nem cria venda. Vamos gravar o documento aprovado, um comprovante e o acontecimento correspondente com a mesma decisão. A aprovação termina a edição daquela ficha.

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
    public int Revisao { get; set; } = 1;
```

**Por**

```csharp
    public int Revisao { get; set; } = 1;
    public bool Aprovada { get; set; }
```

**Em `src/Resma.Web/Comercial/Edicao.cs`, substitua**

```csharp
            if (versao == null) return 409;
```

**Por**

```csharp
            if (versao == null || f.Aprovada) return 409;
```

A outra aba ainda pode estar aberta depois da aprovação. Bloqueie consultas assistidas da ficha encerrada antes de chamar o modelo. A partir do capítulo 30 o navegador vai enviar a revisão com `If-Match`. Se ela chegar, compare-a com a salva antes de gastar uma chamada. Sem esse cabeçalho o cliente pede a versão atual de uma ficha ainda aberta. Nos dois casos a conferência depois da espera continua necessária.

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
    public static void Mapear(WebApplication app)
```

**Por**

```csharp
    static bool Desatualizada(Ficha f, HttpRequest pedido) =>
        f.Aprovada || pedido.Headers.ContainsKey("If-Match") &&
            pedido.Headers.IfMatch.ToString() != $"\"{f.Revisao}\"";

    public static void Mapear(WebApplication app)
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
        app.MapPost("/orcamentos/{id:int}/respostas", async (int id, ResmaDb db, Sessao s,
```

**Por**

```csharp
        app.MapPost("/orcamentos/{id:int}/respostas", async (int id, ResmaDb db, HttpRequest pedido, Sessao s,
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
        app.MapPost("/orcamentos/{id:int}/sugestoes", async (int id, ResmaDb db,
```

**Por**

```csharp
        app.MapPost("/orcamentos/{id:int}/sugestoes", async (int id, ResmaDb db, HttpRequest pedido,
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            if (f == null) return Results.NotFound();
            async Task<IResult> Resposta(CancellationToken token)
```

**Por**

```csharp
            if (f == null) return Results.NotFound();
            if (Desatualizada(f, pedido)) return Results.StatusCode(412);
            async Task<IResult> Resposta(CancellationToken token)
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
            if (f == null) return Results.NotFound();
            var resultado = await leitor.Ler(f.Ler().Mensagens, ct);
```

**Por**

```csharp
            if (f == null) return Results.NotFound();
            if (Desatualizada(f, pedido)) return Results.StatusCode(412);
            var resultado = await leitor.Ler(f.Ler().Mensagens, ct);
```

**Em `src/Resma.Web/Comercial/Revisar.cs`, substitua**

```csharp
        if (f.Revisao != revisao) return Results.StatusCode(412);
```

**Por**

```csharp
        if (f.Aprovada) return Results.Conflict();
        if (f.Revisao != revisao) return Results.StatusCode(412);
```

**Arquivo `src/Resma.Web/Comercial/Aprovar.cs`**

```csharp
using System.Text.Json;

public record Aceite(Guid Documento, Guid Chave);
public record Recibo(Guid Id, string Empresa, int Ficha, int Revisao, Guid Documento,
    Guid Chave, string Autor, DateTimeOffset Em, int Total);
public record Evento(Guid Id, string Empresa, int Ficha, int Revisao,
    string Autor, DateTimeOffset Em, string Acao);

public static class Aprovar
{
    public static async Task<IResult> Decidir(int id, Aceite aceite, ResmaDb db, Sessao s,
        Relogio tempo, Action? depoisDeGravar = null)
    {
        if (aceite.Chave == Guid.Empty) return Results.BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync();
        var autor = s.Pessoa.Id;
        var pessoas = await db.Users.FromSqlInterpolated(
            $"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {autor} FOR UPDATE")
            .AsNoTracking().ToListAsync();
        if (!pessoas.Any(u => u.Empresa == s.Empresa && u.Vende)) return Results.StatusCode(403);
        var linhas = await db.Fichas.FromSqlInterpolated(
            $"SELECT * FROM \"Fichas\" WHERE \"Empresa\" = {s.Empresa} AND \"Id\" = {id} FOR UPDATE")
            .ToListAsync();
        var f = linhas.SingleOrDefault();
        if (f == null) return Results.NotFound();
        if (f.Aprovada) return Results.Conflict();
        var doc = await db.Set<Documento>().SingleOrDefaultAsync(d => d.Empresa == s.Empresa &&
            d.Ficha == id && d.Id == aceite.Documento);
        if (doc == null) return Results.NotFound();
        var agora = tempo.Agora;
        var foto = Revisar.Montar(f, agora);
        if (foto == null) return Results.UnprocessableEntity();
        if (doc.Revisao != f.Revisao || doc.Corpo != JsonSerializer.Serialize(foto))
            return Results.Conflict(new { aviso = "Refaça a revisão.", atual = foto.Conta.Total });
        var recibo = new Recibo(Guid.NewGuid(), s.Empresa, id, f.Revisao, doc.Id,
            aceite.Chave, autor, agora.ToUniversalTime(), foto.Conta.Total);
        db.Add(recibo);
        await db.SaveChangesAsync();
        depoisDeGravar?.Invoke();
        db.Add(new Evento(Guid.NewGuid(), s.Empresa, id, f.Revisao, autor, recibo.Em, "Aprovação"));
        f.Aprovada = true;
        f.Revisao++;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Created($"/orcamentos/{id}/historico", recibo);
    }
}
```

`FOR UPDATE` faz duas decisões incompatíveis aguardarem na mesma ordem, primeiro a pessoa e depois a ficha. A releitura captura a hora **após** a espera. O EF envia parâmetros para os valores interpolados. No retorno sem commit, descartar a transação desfaz a gravação. A função opcional de teste nunca vem da requisição.

A tabela e a política são constantes nesta versão e a vigência vem do relógio. Se passarem a ser editáveis, crie uma linha de controle por tabela e tranque-a também, sempre na mesma ordem no cadastro e na aprovação. Bloquear apenas o preço antigo não impede alguém de inserir um novo. Esta demonstração cobre uma versão da aplicação por vez.

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
        b.Entity<Documento>().HasKey(d => d.Id);
```

**Por**

```csharp
        b.Entity<Recibo>().HasKey(r => r.Id);
        b.Entity<Recibo>().HasIndex(r => new { r.Empresa, r.Ficha }).IsUnique();
        b.Entity<Recibo>().HasIndex(r => new { r.Empresa, r.Autor, r.Chave }).IsUnique();
        b.Entity<Recibo>().HasOne<Documento>().WithMany().HasForeignKey(r => r.Documento);
        b.Entity<Evento>().HasKey(e => e.Id);
        b.Entity<Documento>().HasKey(d => d.Id);
```

**Em `src/Resma.Web/Dados/Api.cs`, substitua**

```csharp
        app.MapPost("/orcamentos/{id:int}/revisoes", Revisar.Criar);
```

**Por**

```csharp
        app.MapPost("/orcamentos/{id:int}/revisoes", Revisar.Criar);
        app.MapPost("/orcamentos/{id:int}/aprovacoes", (int id, Aceite aceite, ResmaDb db,
            Sessao s, Relogio tempo) => Aprovar.Decidir(id, aceite, db, s, tempo));
```

## Derrubar no lugar certo

Acrescente o experimento ao fim da jornada de integração. O relógio de teste é compartilhado apenas pelo servidor daquela prova. O primeiro documento nasce às 11h49. Depois trocamos a hora e exigimos outra revisão. A conexão que comprova o recuo usa outro contexto.

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        Assert.Equal(2, (await db.Fichas.AsNoTracking().SingleAsync(ct)).Revisao);
```

**Por**

```csharp
        Assert.Equal(2, (await db.Fichas.AsNoTracking().SingleAsync(ct)).Revisao);
        Assert.Equal(HttpStatusCode.PreconditionFailed,
            (await a.PostAsync(url + "/sugestoes", null, ct)).StatusCode);
        a.DefaultRequestHeaders.IfMatch.Clear();
        var tempo = escopo.ServiceProvider.GetRequiredService<Relogio>();
        var revisar = url + "/revisoes?revisao=2";
        var aprovar = url + "/aprovacoes";
        async Task<Guid> DocumentoAtual()
        {
            var r = await a.PostAsync(revisar, null, ct);
            r.EnsureSuccessStatusCode();
            return (await r.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetGuid();
        }
        var velho = new Aceite(await DocumentoAtual(), Guid.NewGuid());
        tempo.Estudo = Precos.Troca.AddMinutes(2);
        Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(aprovar, velho, ct)).StatusCode);
        var novo = new Aceite(await DocumentoAtual(), Guid.NewGuid());
        var s = new Sessao { Pessoa = await db.Users.SingleAsync(u => u.UserName == "Clara", ct) };
        await Assert.ThrowsAsync<IOException>(() => Aprovar.Decidir(7, novo, db, s, tempo,
            () => throw new IOException("interrupção")));
        using var outro = app.Services.CreateScope();
        var conferir = outro.ServiceProvider.GetRequiredService<ResmaDb>();
        Assert.Empty(await conferir.Set<Recibo>().ToArrayAsync(ct));
        Assert.False((await conferir.Fichas.AsNoTracking().SingleAsync(ct)).Aprovada);
        Assert.Equal(HttpStatusCode.Created, (await a.PostAsJsonAsync(aprovar, novo, ct)).StatusCode);
        Assert.Equal(14100, (await conferir.Set<Recibo>().SingleAsync(ct)).Total);
```

O cabeçalho `Location` aponta para o histórico que vamos construir no capítulo 29. Até lá, confira o recibo no corpo da resposta. A rota anunciada ainda não pode ser aberta.

Use `./m dotnet restore src/Resma.Web` antes de `./m dotnet ef migrations add Decisao --project src/Resma.Web`, confira `./m dotnet ef migrations script Retratos Decisao --project src/Resma.Web`, rode `./m migrar` e `./m integrar`. Remova temporariamente o início da transação e o commit **só no teste descartável**, sem iniciar a aplicação de estudo. O recibo sobrevive à interrupção e a asserção de vazio falha. Restaure os dois pontos e repita.

**O que ainda falta para vender?** Uma reserva teria de disputar saldo com outras vendas e definir prazo de expiração. Nosso recibo só declara qual proposta foi aprovada. Agora imagine uma interrupção um pouco mais tarde, depois que o banco confirmou tudo.

[Sumário](Sum%C3%A1rio.md) · [Clara clicou duas vezes](28%20-%20Clara%20clicou%20duas%20vezes.md)
