# 18. A vaga roubada na lista de três

Desenhe a chegada de uma corrida. A sequência foi Maré, Aurora, Aurora, Aurora. Separe três medalhas da Aurora. Se você recortar a foto depois do terceiro atleta e só então verificar as camisas, quantas consegue entregar?

## A coluna que faltava

Habilite a extensão com a conta de preparação, depois volte ao usuário da aplicação. O migrador registra a dependência. A imagem do banco já contém os arquivos da extensão.

```bash
./m banco
export COMPOSE_PROJECT_NAME="$(cat .nome)" DONO="$(id -u):$(id -g)"
docker compose exec -T db psql -U postgres -d resma -c 'CREATE EXTENSION IF NOT EXISTS vector'
```

**Em `src/Resma.Web/Resma.Web.csproj`, substitua**

```xml
  </ItemGroup>
```

**Por**

```xml
    <PackageReference Include="Pgvector.EntityFrameworkCore" Version="0.3.0" />
  </ItemGroup>
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
builder.Services.AddDbContext<ResmaDb>(o => o.UseNpgsql(conexao));
```

**Por**

```csharp
builder.Services.AddDbContext<ResmaDb>(o => o.UseNpgsql(conexao, pg => pg.UseVector()));
```

**Arquivo `src/Resma.Web/Catalogo/Vizinhos.cs`**

```csharp
global using Pgvector.EntityFrameworkCore;
using Pgvector;

public record Amostra(string Empresa, string Geracao, string Codigo, string Texto, Vector Vetor);
public static class Vizinhos
{
    public static IQueryable<string> Consulta(ResmaDb db, string empresa, string geracao,
        string[] permitidos, Vector pergunta) => db.Set<Amostra>().AsNoTracking()
        .Where(a => a.Empresa == empresa && a.Geracao == geracao && permitidos.Contains(a.Codigo))
        .OrderBy(a => a.Vetor.CosineDistance(pergunta)).ThenBy(a => a.Codigo)
        .Select(a => a.Codigo).Take(3);
}
```

**Em `src/Resma.Web/Dados/ResmaDb.cs`, substitua**

```csharp
        base.OnModelCreating(b);
```

**Por**

```csharp
        base.OnModelCreating(b);
        b.HasPostgresExtension("vector");
        b.Entity<Amostra>().HasKey(a => new { a.Empresa, a.Geracao, a.Codigo });
        b.Entity<Amostra>().Property(a => a.Vetor).HasColumnType("vector(1024)");
```

```bash
./m dotnet restore src/Resma.Web
./m dotnet ef migrations add Vetores --project src/Resma.Web
./m dotnet ef migrations script Concorrencia Vetores --project src/Resma.Web
./m migrar
```

O método devolve uma consulta ainda por executar. A ordem do código ajuda a ler o SQL. Observe WHERE, a distância por cosseno, o desempate e LIMIT. O banco escolhe o plano físico. O resultado precisa respeitar a seleção lógica, mesmo se o otimizador reorganizar operações.

## Uma consulta sem modelo para descobrir o defeito

Use os dois eixos conhecidos e preencha as outras posições com zero. A empresa vizinha terá o único vetor idêntico. Este controle sem filtro existe só no banco descartável de testes.

**Arquivo `tests/Resma.Tests/Vagas.cs`**

```csharp
using Pgvector;
using Pgvector.EntityFrameworkCore;

public partial class Fluxo
{
    static async Task Vagas(ResmaDb db)
    {
        static Vector V(int y)
        {
            var valores = new float[1024];
            valores[0] = 1;
            valores[1] = y;
            return new(valores);
        }
        var q = V(0);
        for (int i = 0; i <= 3; i++)
            db.Add(new Amostra(i == 0 ? "Maré" : "Aurora", "teste", $"P{i}", "teste", V(i)));
        await db.SaveChangesAsync();
        var tarde = await db.Set<Amostra>().OrderBy(x => x.Vetor.CosineDistance(q))
            .Take(3).ToListAsync();
        Assert.Equal(2, tarde.Count(x => x.Empresa == "Aurora"));
        db.Add(new Amostra("Maré", "teste", "P3", "outra empresa", q));
        db.Add(new Amostra("Aurora", "anterior", "P3", "outra geração", q));
        db.Add(new Amostra("Aurora", "teste", "P4", "fora da oferta", q));
        await db.SaveChangesAsync();
        var certa = Vizinhos.Consulta(db, "Aurora", "teste", ["P1","P2","P3"], q);
        Assert.Contains("WHERE", certa.ToQueryString());
        Assert.Equal(new[] { "P1", "P2", "P3" }, await certa.ToArrayAsync());
        var duas = Vizinhos.Consulta(db, "Aurora", "teste", ["P1","P3"], q);
        Assert.Equal(new[] { "P1", "P3" }, await duas.ToArrayAsync());
    }
}
```

**Em `tests/Resma.Tests/Fluxo.cs`, substitua**

```csharp
        await db.Database.MigrateAsync(ct);
```

**Por**

```csharp
        await db.Database.MigrateAsync(ct);
        await Vagas(db);
```

Rode `./m integrar`. Se o banco recém-criado ainda não reconhecer o tipo, confira a instalação da extensão antes de abrir as conexões de consulta. Na bancada de estudo, use `./m sql` para examinar o plano mesmo com a tabela vazia.

```sql
EXPLAIN SELECT "Codigo" FROM "Amostra"
WHERE "Empresa"='Aurora' AND "Geracao"='teste'
ORDER BY "Vetor" <=> array_fill(1::real, ARRAY[1024])::vector, "Codigo" LIMIT 3;
```

Saia com `\q`. Em uma tabela diminuta, percorrer todas as linhas elegíveis pode ser suficiente. Repita após a carga do capítulo 20 com a geração ativa.

**Agora a camisa tem duas cores.** A segunda consulta retira P2 dos permitidos. As três amostras extras ficam mais perto que P1. Cada uma viola uma única condição. Em uma cópia, retire um filtro por vez de `Vizinhos.Consulta` e repita `./m integrar`. Veja um código proibido ou uma ordem errada e restaure o filtro antes da próxima tentativa. Quantas medalhas entregar? Duas. Não compense uma exclusão legítima trazendo outra empresa ou embalagem. Restaure o teste. A mesma restrição precisa ocorrer antes de combinar a lista com uma busca por palavras.

[Sumário](Sum%C3%A1rio.md) · [Vale somar as duas buscas?](19%20-%20Vale%20somar%20as%20duas%20buscas.md)
