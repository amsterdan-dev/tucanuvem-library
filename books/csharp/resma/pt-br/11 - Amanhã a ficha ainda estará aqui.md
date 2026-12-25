# 11. Amanhã a ficha ainda estará aqui?

Clara fechou o navegador. A escola voltou na manhã seguinte. Qual evidência você aceitaria de que a ficha 7 sobreviveu? Reabrir a mesma aba pode trazer um formulário em cache. Ler o mesmo objeto do C# é ainda mais fraco. Queremos outro cliente, outra conexão e finalmente outro processo.

## Três identidades para tarefas distintas

O administrador prepara papéis. Um migrador cria tabelas. A aplicação usa os dados. As senhas a seguir são convenções públicas de um banco de estudo sem porta publicada. Não as aproveite na entrega. A imagem executa os arquivos de inicialização somente no primeiro uso do volume vazio.

**Arquivo `dev/papeis.sql`**

```sql
CREATE ROLE migrador LOGIN PASSWORD 'estudo-migracao';
CREATE ROLE mesa LOGIN PASSWORD 'estudo-mesa';
GRANT CREATE, USAGE ON SCHEMA public TO migrador;
ALTER DEFAULT PRIVILEGES FOR ROLE migrador IN SCHEMA public
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO mesa;
ALTER DEFAULT PRIVILEGES FOR ROLE migrador IN SCHEMA public
    GRANT USAGE, SELECT ON SEQUENCES TO mesa;
```

**Em `compose.yaml`, substitua**

```yaml
volumes:
  pesos:
```

**Por**

```yaml
  db:
    image: pgvector/pgvector:1.0.0-pg18
    environment:
      POSTGRES_DB: resma
      POSTGRES_PASSWORD: local-estudo
    volumes:
      - dados:/var/lib/postgresql
      - ./dev/papeis.sql:/docker-entrypoint-initdb.d/01.sql:ro
    healthcheck:
      test: ["CMD", "pg_isready", "-h", "127.0.0.1", "-U", "postgres", "-d", "resma"]
      interval: 2s
      retries: 40
volumes:
  pesos:
  dados:
```

A montagem cobre o diretório de dados da série 18. O servidor responde por `db`. O primeiro comando abaixo cria o volume. O segundo cria um manifesto na pasta da solução. Guarde `dotnet-tools.json`. Rode os comandos na raiz da solução, ao lado de `m`. Nos próximos contêineres, o SDK encontrará o manifesto nessa pasta.

```bash
docker compose up -d --wait db
./m dotnet new tool-manifest
./m dotnet tool install dotnet-ef --version 10.0.16
./m dotnet tool restore
```

**Em `src/Resma.Web/Resma.Web.csproj`, substitua**

```xml
  </ItemGroup>
```

**Por**

```xml
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.16" PrivateAssets="all" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Relational" Version="10.0.16" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.0.4" />
  </ItemGroup>
```

## Um número só faz sentido na empresa

Comece pela frase “a ficha 7 da Aurora”. A chave tem duas partes. Guarde juntas as mensagens e as linhas pequenas que Clara edita de uma vez. A coluna JSON permite crescer esse rascunho sem criar uma tabela para cada mudança da tela. O custo é perder restrições relacionais dentro do documento. Valide-o no servidor. Uma consulta frequente por produto justificaria separar as linhas.

**Arquivo `src/Resma.Web/Dados/ResmaDb.cs`**

```csharp
global using Microsoft.EntityFrameworkCore;
using System.Text.Json;

public record Item(int Numero, string Codigo, int Quantidade);
public record Pedido(string Comprador, string[] Mensagens, Item[] Itens,
    string? Bairro = null, bool Completo = false);

public class Ficha
{
    public required string Empresa { get; set; }
    public int Id { get; set; }
    public int Revisao { get; set; } = 1;
    public DateTimeOffset Alterada { get; set; } = DateTimeOffset.UtcNow;
    public required string Dados { get; set; }
    public Pedido Ler() => JsonSerializer.Deserialize<Pedido>(Dados)!;
    public static Ficha Nova(string empresa, int id, Pedido p) =>
        new() { Empresa = empresa, Id = id, Dados = JsonSerializer.Serialize(p) };
}

public class ResmaDb(DbContextOptions<ResmaDb> opcoes) : DbContext(opcoes)
{
    public DbSet<Ficha> Fichas => Set<Ficha>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Ficha>().HasKey(f => new { f.Empresa, f.Id });
        b.Entity<Ficha>().Property(f => f.Dados).HasColumnType("jsonb");
    }
}
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
var app = builder.Build();
```

**Por**

```csharp
var conexao = builder.Configuration.GetConnectionString("Banco") ??
    "Host=db;Database=resma;Username=mesa;Password=estudo-mesa";
builder.Services.AddDbContext<ResmaDb>(o => o.UseNpgsql(conexao));
var app = builder.Build();
```

**Em `src/Resma.Web/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
app.MapPost("/orcamentos", async (ResmaDb db, Pedido p) =>
{
    if (await db.Fichas.FindAsync("Aurora", 7) != null) return Results.Conflict();
    var f = Ficha.Nova("Aurora", 7, p);
    db.Add(f);
    await db.SaveChangesAsync();
    return Results.Created("/orcamentos/7", f);
});
app.MapGet("/orcamentos/{id:int}", async (int id, ResmaDb db) =>
    await db.Fichas.FindAsync("Aurora", id));
app.Run();
```

O contexto vive por requisição. `Add` acompanha a entidade e `SaveChangesAsync` envia o INSERT. Fixamos empresa e número por uma etapa para repetir a mesma história. Esses endereços de estudo ainda não têm login. Mantenha-os locais.

## O que muda em cada lado

O contexto do Entity Framework Core liga os objetos da aplicação a uma conexão. Npgsql traduz as operações para o PostgreSQL. A migração é um programa de mudança do esquema, com uma direção de avanço e outra de retorno. Gerar a migração cria arquivos na sua pasta. Gerar o script deixa você inspecionar a mudança. Só aplicar a migração transforma o banco. Compare as tabelas antes e depois de `database update`. A primeira consulta roda diretamente no terminal e a segunda dentro de `psql`.

## A primeira migração

```bash
./m dotnet restore src/Resma.Web
./m dotnet ef migrations add Inicial --project src/Resma.Web
./m dotnet ef migrations script --project src/Resma.Web
docker compose exec -T db psql -U mesa -d resma -c '\dt'
docker compose run --rm -T -e 'ConnectionStrings__Banco=Host=db;Database=resma;Username=migrador;Password=estudo-migracao' dev dotnet ef database update --project src/Resma.Web
docker compose exec db psql -U mesa -d resma
```

A restauração da ferramenta disponibiliza `dotnet ef`. A do projeto gera `obj/project.assets.json`, que o EF consulta para descobrir as dependências. Se receber NETSDK1004 em uma pasta recém-copiada, restaure o projeto e só então peça a migração. Leia o SQL antes da atualização. Em um banco vazio, vimos o EF tentar ler `__EFMigrationsHistory` antes de a tabela existir. Aguarde o fim do comando. A combinação de código de saída zero e tabelas criadas distingue essa primeira consulta da interrupção da migração. Em uma cópia limpa que ainda não foi compilada, use `./m dotnet restore` e `./m dotnet tool restore` antes de chamar o EF. Se aparecer NETSDK1004, confira a criação de `obj/project.assets.json` no projeto web.

Volte ao script. Procure a chave primária de duas colunas e o tipo jsonb. Guarde a pasta `Migrations` gerada, inclusive o retrato usado na próxima comparação. Dentro do `psql`, rode `\dt` e saia com `\q`. A configuração com dois sublinhados sobrescreve a conexão apenas no processo migrador.

**Em `m`, substitua**

```bash
  preparar) dc build dev ;;
```

**Por**

```bash
  preparar) dc build dev ;;
  banco) dc up -d --wait db ;;
  migrar)
    dc up -d --wait db
    dev dotnet tool restore
    dc run --rm -T -e 'ConnectionStrings__Banco=Host=db;Database=resma;Username=migrador;Password=estudo-migracao' dev dotnet ef database update --project src/Resma.Web ;;
  sql) dc exec db psql -U mesa -d resma ;;
```

Com `./m web` em A, rode em B uma única vez.

```bash
docker compose run --rm -T dev curl -i http://web:8080/orcamentos \
 -H 'Content-Type: application/json' \
 -d '{"comprador":"Ipê","mensagens":["2 de A4"],"itens":[]}'
./m sql
```

Confira 201. Dentro do `psql`, execute `SELECT "Empresa","Id","Revisao","Dados" FROM "Fichas";` e saia. Pare A, use `./m parar`, `./m banco`, `./m web`. Em B consulte `docker compose run --rm -T dev curl -i http://web:8080/orcamentos/7`. O dado sobrevive. Reenviar a criação deve devolver 409.

**Se aparecer uma tabela vazia**, confira o nome em `.nome` e `docker volume ls`. Outro nome de projeto cria outro volume. Voltar ao nome correto recupera a leitura sem restaurar dados. Não apague volumes para corrigir uma conexão.

**Explique a um colega.** Por que não bastava chamar `FindAsync` logo depois do INSERT? O contexto pode responder com a entidade já acompanhada. A leitura independente elimina essa explicação. No próximo capítulo vamos criar outra ficha 7 sem dar à outra distribuidora uma janela para esta.

[Sumário](Sum%C3%A1rio.md) · [Duas distribuidoras têm a ficha 7](12%20-%20Duas%20distribuidoras%20t%C3%AAm%20a%20ficha%207.md)
