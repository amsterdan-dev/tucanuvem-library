# 2. A primeira migration e o código repetido

O fornecedor usa o código ANEL-42. Um atendente o cadastra, outro procura o código antes de receber a atualização e também o cadastra. De qual saldo a expedição deve retirar?

**Preveja antes de escrever.** Se os dois pedirem ao banco “já existe?” e ambos ouvirem “ainda não”, qual dos dois está autorizado a inserir? A pergunta é útil para orientar a tela. Ainda falta uma decisão no instante da gravação.

## Dê à peça duas identidades

Vamos usar um inteiro gerado pelo banco como chave primária. As referências entre tabelas poderão conservar esse inteiro mesmo se um dia precisarmos corrigir a grafia do código. O código comercial também precisa ser único. Nas próximas operações, “uma peça” significa um item do catálogo e `Balance` é o número de unidades disponíveis desse item.

Pare a API. Mantenha os serviços ativos com `./m up`. Substitua o contexto pelo arquivo completo.

**Arquivo `src/Estoque/Inventory.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

sealed class Part
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public int Balance { get; set; }
}

sealed class Inventory(DbContextOptions<Inventory> options) : DbContext(options)
{
    public DbSet<Part> Parts => Set<Part>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var part = model.Entity<Part>();
        part.ToTable("parts", t => t.HasCheckConstraint("ck_balance", "balance >= 0"));
        part.HasKey(p => p.Id);
        part.Property(p => p.Id).HasColumnName("id");
        part.Property(p => p.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
        part.HasIndex(p => p.Code).IsUnique().HasDatabaseName("ux_parts_code");
        part.Property(p => p.Balance).HasColumnName("balance");
    }
}
```

| Escolha no modelo | Consequência a procurar no banco |
| --- | --- |
| `HasKey` e ID inteiro | Identidade numérica gerada e chave primária |
| `IsRequired` e `HasMaxLength(40)` | Texto obrigatório com limite de tamanho |
| `IsUnique` | O segundo cadastro do mesmo código não pode ser confirmado |
| `HasCheckConstraint` | Nem uma escrita direta pode deixar o saldo negativo |

`required` pede inicialização no C#. `IsRequired` descreve a coluna para o EF. Um texto vazio ainda seria um texto não nulo. Na entrada da API vamos aparar espaços e recusar o vazio. No banco de exercício, letras maiúsculas e minúsculas distinguem códigos. Se `anel-42` e `ANEL-42` forem o mesmo produto para a organização, precisamos definir uma forma canônica e proteger essa equivalência na base.

O texto em `HasCheckConstraint` usa o nome físico `balance`. O EF recebe SQL nesse argumento. Se renomearmos a coluna, precisamos revisar também a expressão. Consulte as [restrições no PostgreSQL](https://www.postgresql.org/docs/18/ddl-constraints.html).

## Registre a ferramenta junto do projeto

**Arquivo `.config/dotnet-tools.json`**

```json
{
  "version": 1,
  "isRoot": true,
  "tools": {
    "dotnet-ef": {
      "version": "10.0.16",
      "commands": ["dotnet-ef"]
    }
  }
}
```

```bash
# Máquina
docker compose exec dev dotnet tool restore
docker compose exec dev dotnet restore src/Estoque
docker compose exec dev dotnet ef --version
```

O primeiro comando lê o manifesto da pasta `.config` e disponibiliza `dotnet-ef`. O segundo resolve os pacotes da aplicação e cria os arquivos de que a ferramenta precisa para ler o projeto. Em uma árvore nova, pular o segundo passo pode produzir `NETSDK1004` por falta de `project.assets.json`. Espere a versão 10.0.16 da ferramenta mesmo se aparecer um aviso de versão mais recente.

## Veja a mudança antes de aplicá-la

```bash
# Máquina
docker compose exec dev dotnet ef migrations add Inicial --project src/Estoque
docker compose exec dev dotnet ef migrations script 0 Inicial --project src/Estoque --output /tmp/inicial.sql
docker compose exec dev cat /tmp/inicial.sql
docker compose exec db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque -c '\dt'
```

`migrations add` compara o modelo atual com o último retrato conhecido pelo EF, chamado *snapshot*. Nesta primeira mudança, partimos de um modelo vazio. A ferramenta escreve em `src/Estoque/Migrations` uma classe com `Up` e `Down`, os metadados da migration e o snapshot. O prefixo de data e hora varia. Mantenha esses arquivos junto dos fontes.

`migrations script 0 Inicial` gera o SQL da origem vazia até a migration nomeada. `--output` guarda apenas o script. Redirecionar toda a saída pode incluir mensagens da compilação no arquivo. Procure `CREATE TABLE parts`, `CHECK (balance >= 0)` e `CREATE UNIQUE INDEX ux_parts_code`. Agora compare com `\dt`. A tabela ainda não existe. Escrever uma receita e aplicá-la são ações diferentes.

```bash
# Máquina
docker compose exec dev dotnet ef database update --project src/Estoque
echo $?
./m sql -c '\d parts'
./m sql -c 'SELECT * FROM "__EFMigrationsHistory";'
```

Na primeira execução em banco vazio, vimos uma linha `fail` ao consultar `__EFMigrationsHistory`. A tabela ainda não existia. O mesmo comando criou o histórico, aplicou `Inicial` e terminou com `Done.`. Para distinguir essa situação de uma falha que interrompeu o processo, leia o resultado inteiro. `echo $?` deve mostrar `0` logo após a atualização. Se o valor for outro, pare e investigue a última mensagem de erro antes de prosseguir.

Com a atualização concluída, confira a estrutura de `parts` e a linha de `Inicial` no histórico. Repita apenas `database update`. Uma base atualizada não exige outra criação. O histórico informa o que o EF aplicou e não detecta toda alteração manual na estrutura.

O atalho seguinte anexa o caminho do projeto aos comandos de migração. Para comandos gerais da ferramenta, como `--version`, mantenha `./m dotnet ef --version`.

**Em `m`, substitua**

```sh
    run) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --urls http://0.0.0.0:5096 ;;
    help|-h|--help)
```

**Por**

```sh
    run) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --urls http://0.0.0.0:5096 ;;
    ef) compose_exec dev dotnet ef "$@" --project src/Estoque ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  run                 Executar na porta interna 5096
HELP
```

**Por**

```sh
  run                 Executar na porta interna 5096
  ef [comando]        Executar dotnet ef no projeto Estoque
HELP
```

```bash
# Máquina
./m help
./m ef migrations list
./m ef migrations has-pending-model-changes
```

Espere `Inicial` e nenhuma diferença entre o modelo e o snapshot. Nunca repita `migrations add` apenas para experimentar o atalho. Você estaria tentando gerar outro arquivo. Leia sobre [gerenciar migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing) e [revisar scripts antes de aplicá-los](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying).

## Exponha o cadastro

**Arquivo `src/Estoque/Catalog.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Npgsql;

record NewPart(string? Code, int? Balance);
record PartView(int Id, string Code, int Balance);

static class Catalog
{
    public static void MapCatalog(this WebApplication app)
    {
        app.MapPost("/pecas", Create);
        app.MapGet("/pecas/{id:int}", Read);
    }

    private static async Task<IResult> Create(NewPart input, Inventory db, CancellationToken ct)
    {
        var code = input.Code?.Trim();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40 || code.Contains('\0') ||
            input.Balance is null or < 0)
            return Results.BadRequest();

        var part = new Part { Code = code, Balance = input.Balance.Value };
        db.Parts.Add(part);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_parts_code" })
        {
            return Results.Conflict(new { erro = "codigo_duplicado" });
        }
        return Results.Created($"/pecas/{part.Id}", new PartView(part.Id, part.Code, part.Balance));
    }

    private static async Task<IResult> Read(int id, Inventory db, CancellationToken ct)
    {
        var row = await db.Parts.Where(p => p.Id == id)
            .Select(p => new PartView(p.Id, p.Code, p.Balance))
            .SingleOrDefaultAsync(ct);
        return row is null ? Results.NotFound() : Results.Ok(row);
    }
}
```

`NewPart` aceita `int?` para distinguir saldo omitido de zero informado. `db.Parts.Add` registra a intenção. `SaveChangesAsync` envia o INSERT e recebe a identidade gerada. Só depois podemos construir `Location`. Se o banco rejeitar a escrita, o atendente não deve receber um endereço como se tivesse dado certo.

Recebemos o código de outra planilha. Entre o A e o B veio um caractere invisível, representado no JSON por `\u0000`. O leitor de JSON o entende e produz uma string com três unidades de código. A [coluna de texto do PostgreSQL](https://www.postgresql.org/docs/18/datatype-character.html) não armazena o caractere de código zero. `Contains('\0')` permite pedir a correção antes de tentar gravar. Removê-lo em silêncio faria esse código coincidir com `AB`. Alguém pode ter cadastrado uma peça diferente com esse nome.

O filtro de exceção identifica a violação de unicidade e o índice pelo nome. Tratar qualquer erro de banco como código repetido esconderia falhas de acesso e defeitos de programação. O GET projeta as colunas em `PartView`. Para esta consulta, falar diretamente com o contexto deixa o formato da leitura à vista.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
app.MapCatalog();
app.Run();
```

Execute `./m build` e `./m run` em A. Em B, ainda na máquina, procure a peça.

```bash
# Máquina B
./m sql -c "SELECT id,code,balance FROM parts WHERE code='ANEL-42';"
./m shell
```

Se a consulta trouxe uma linha, anote seu ID. Prepare os dois valores a seguir em qualquer caso.

```bash
# dev B
base=http://127.0.0.1:5096
p='{"code":"ANEL-42","balance":1}'
```

**Sem a peça**, cadastre uma vez e leia o ID da resposta.

```bash
# dev B
curl -fsS -D /tmp/cab -o /tmp/peca "$base/pecas" --json "$p"
cat /tmp/cab
id=$(jq -er .id /tmp/peca)
```

**Com a peça já cadastrada**, pule o cadastro e informe o número anotado. Uma tentativa repetida dará conflito e um arquivo antigo em `/tmp` pode pertencer a outra resposta.

```bash
# dev B
read -r -p 'ID de ANEL-42: ' id
```

Agora os dois caminhos se encontram. Confira o ID, o código e o saldo da leitura antes de provocar os erros.

```bash
# dev B
curl -i "$base/pecas/$id"
curl -i "$base/pecas" --json "$p"
curl -i "$base/pecas" --json '{"code":"OUTRA","balance":-1}'
curl -i "$base/pecas" --json '{"code":"A\u0000B","balance":1}'
```

`--json` envia o documento com o tipo correto e escolhe POST quando o método não foi especificado. `-D` e `-o` separam cabeçalhos e corpo. O primeiro cadastro recebe `201`, a consulta `200`, a repetição `409` e as duas últimas tentativas `400`. O saldo negativo e o código com NUL devem ser recusados antes do primeiro `INSERT` dessas tentativas. O ID do cadastro seguinte pode pular um número depois de uma falha. Uma sequência gera identificadores, não um contador de transações confirmadas.

## Exercício · Quem impede a escrita direta?

Volte de `dev` para a máquina com `exit` em B. Execute cada tentativa separadamente nesse terminal. Ambas devem falhar. Pense em qual regra falta se uma delas passar.

```bash
# Máquina
./m sql -c "INSERT INTO parts(code,balance) VALUES ('ANEL-42',2);"
./m sql -c "INSERT INTO parts(code,balance) VALUES ('TESTE',-1);"
./m sql -c "SELECT id,code,balance FROM parts WHERE code='ANEL-42';"
```

**Resposta comentada.** O primeiro erro identifica `ux_parts_code` e o segundo `ck_balance`. O primeiro saldo continua em um. Uma regra só na API não protegeria os dois caminhos. No próximo capítulo os dois atendentes vão conseguir respeitar todas as restrições desta tabela e ainda assim entregar uma peça a mais.

## O que vai impedir duas fichas?

Duas pessoas procuram o mesmo código antes de cadastrar. As duas buscas voltam vazias. Em que momento você já pode entregar o número da ficha nova?

**Resposta comentada.** A busca só descreve o instante em que foi feita. Outra sessão ainda pode cadastrar a peça. Aguarde a confirmação da inclusão. A restrição única decide a disputa mesmo entre programas diferentes. Ao tratar o conflito, confira qual restrição foi violada para não atribuir qualquer erro ao código repetido.

**A seguir** · [Duas saídas para a última peça](03%20-%20Duas%20sa%C3%ADdas%20para%20a%20%C3%BAltima%20pe%C3%A7a.md)
