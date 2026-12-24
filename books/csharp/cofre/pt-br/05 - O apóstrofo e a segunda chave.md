# 5. O apóstrofo e a segunda chave

O recibo traz o título D'Ávila. Uma primeira sugestão é proibir apóstrofos. Outra é remover letras especiais e guardar só o restante. Antes de decidir, escreva num papel o que Ana espera encontrar quando vier buscar o recibo. A ortografia faz parte do dado.

Agora acrescente um detalhe. A cooperativa numera documentos e informa esse número a quem os entrega. Bia conhece o número de Ana. Conseguir armazenar o título literalmente resolve a segunda questão?

**Se estiver montando à mão**, salve agora os arquivos de “Arquivos da etapa”, no fim da página, em `aulas/05/`. Mantenha as etapas anteriores.

## Uma frase com lugares reservados

Abra `aulas/05/Banco.cs`. A classe usa Npgsql, o provedor de PostgreSQL. `NpgsqlDataSource` mantém a configuração e o conjunto de conexões disponíveis. Cada prova cria um esquema com nome interno aleatório. Isso evita que outro ensaio complete uma contagem por acidente. A senha local vem do volume criado por `preparar`. O laboratório reúne criação e descarte do esquema numa conta administrativa. Em produção separe o papel de migração e conceda à aplicação apenas operações necessárias nas tabelas.

Em `Registrar`, observe como a frase SQL fica completa antes de o título chegar ao banco.

```csharp
await using var cmd = new NpgsqlCommand(
    "INSERT INTO documentos(id,dona,titulo) VALUES ($1,$2,$3)", c);
cmd.Parameters.AddWithValue(id);
cmd.Parameters.AddWithValue(dona);
cmd.Parameters.AddWithValue(titulo);
await cmd.ExecuteNonQueryAsync();
```

As posições importam. A terceira recebe uma cadeia. O provedor envia o valor separado da instrução. O apóstrofo pertence ao dado. Aplicar a mesma lógica a um identificador de tabela não funciona. O banco precisa conhecer aquela parte da estrutura ao interpretar a instrução. Por isso o nome do esquema nasce de um prefixo fixo e de um GUID interno em formato hexadecimal, sem escolha do cliente. Para ordenar por colunas selecionáveis, mapeie opções conhecidas para identificadores definidos no código. Consulte o [guia de parâmetros do Npgsql](https://www.npgsql.org/doc/basic-usage.html).

## O instante em que a outra conexão enxerga

Localize `BeginTransactionAsync` no programa desta etapa. A transação agrupa mudanças que serão confirmadas juntas. Uma conexão grava. Antes de confirmar, outra, obtida pela fonte de dados, tenta ler com as credenciais lógicas de Ana. Faça uma linha do tempo.

| Instante | Aula na conexão de escrita | Leitura por outra conexão |
| --- | --- | --- |
| 1 | Inicia e insere a linha | Nada confirmado |
| 2 | Mantém a transação aberta | A busca da dona não encontra |
| 3 | Confirma | Nova busca da dona encontra D'Ávila |
| 4 | Não altera mais nada | A busca de Bia continua vazia |

Se o teste lesse usando a conexão da própria escrita, poderia enxergar sua mudança pendente. O controle depende de duas conexões físicas disponíveis. Com um conjunto limitado a uma conexão, investigue a espera por conexão antes de diagnosticar um problema de isolamento.

## Por que o segundo predicado importa

Em `Titulo`, a consulta é `SELECT titulo FROM documentos WHERE id=$1 AND dona=$2`. Um parâmetro escolhe o objeto e outro restringe a pessoa. O código de produção dessa decisão precisa tirar a dona da identidade confiável. Hoje o ensaio fornece os nomes explicitamente para testar a consulta. No capítulo 7, a rota fará a ligação.

Poderíamos trazer a linha e compará-la depois na memória. Isso expõe o título a mais pontos do código antes da decisão e exige lembrar da comparação em todos eles. Filtrar na consulta concentra a decisão neste acesso. Se vários serviços independentes usarem a tabela, considere políticas de segurança por linha no PostgreSQL, com cuidado para transportar a identidade por conexões reaproveitadas.

```bash
docker compose run --rm -T dev bash montar 05 aula
```

Pelo atalho, `./m aula 05` executa a mesma prova. Procure `OK 05 · transação, título literal e escopo SQL` e saída zero.

`./m erro 05` muda o argumento da leitura que deveria representar Bia. O teste agora pede a linha como Ana e encontra o título. Procure `regra escopo SQL`. Volte a `./m aula 05`. A prova evidencia que o predicado depende de uma origem confiável para o segundo valor. O cadastro usa parâmetros corretos em ambos os casos.

## Oficina de persistência

Refaça a leitura bem-sucedida de Ana depois da confirmação. Mantenha Ana como dona e troque apenas o identificador por outro, recém-criado. O que deveria voltar no lugar do título? Em `Program.cs`, coloque esta asserção logo após “uma linha”. Ela complementa a leitura de Bia.

```csharp
Exigir(await banco.Titulo(Guid.NewGuid(), "ana") == null, "outro numero");
```

Um erro que consultasse só a primeira linha da dona passaria pelo teste de Bia. O novo número torna esse erro visível. O cliente do banco desta bancada usa senha e dispensa a negociação de Kerberos, ausente nas imagens, com [GSS Encryption Mode](https://www.npgsql.org/doc/connection-string-parameters.html) definido em `Disable`. A rede privada do laboratório não oferece uma prova de TLS entre API e banco. Para um destino externo valide transporte e identidade do servidor separadamente.

## Mude o balcão

Uma supervisora precisa atender ausências. Você incluiria um campo `supervisora` no JSON do pedido? Dê uma alternativa que expire automaticamente e escolha uma prova para o dia seguinte.

**Comentário.** Registre uma delegação com pessoa, escopo, período e responsável pela concessão. Compare a leitura dentro do período com a leitura do mesmo objeto depois do fim. Preserve o histórico da delegação. Quem envia o pedido não deveria poder criar a própria permissão. Ainda falta uma parte do recibo. Gravamos o título no banco, mas o texto vai para outro serviço.

## Arquivos da etapa

Localize a consulta que representa Bia e a que representa Ana. Se o teste usar a dona certa nas duas, onde ficou a evidência de que a outra pessoa não vê o título?

Guarde estes arquivos em `aulas/05/`. O arquivo `defeito` é entrada de `montar`. Não o execute contra os originais.

### Arquivo `aulas/05/Banco.cs`

```csharp
using Npgsql;

public sealed class Banco : IAsyncDisposable
{
    public readonly NpgsqlDataSource Fonte;
    readonly string esquema = "ensaio_" + Guid.NewGuid().ToString("N");

    public Banco()
    {
        var opcoes = new NpgsqlConnectionStringBuilder {
            Host = "db", GssEncryptionMode = GssEncryptionMode.Disable, Database = "postgres", Username = "postgres",
            Password = File.ReadAllText("/acesso/banco").Trim(), SearchPath = esquema
        };
        Fonte = NpgsqlDataSource.Create(opcoes.ConnectionString);
    }

    public async Task Abrir()
    {
        await using var cmd = Fonte.CreateCommand($"""
            CREATE SCHEMA {esquema};
            CREATE TABLE documentos(id uuid PRIMARY KEY, dona text NOT NULL, titulo text NOT NULL);
            CREATE TABLE trilha(id uuid PRIMARY KEY REFERENCES documentos, pessoa text NOT NULL, acao text NOT NULL);
            """);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task Registrar(NpgsqlConnection c, Guid id, string dona, string titulo)
    {
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO documentos(id,dona,titulo) VALUES ($1,$2,$3)", c);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(dona);
        cmd.Parameters.AddWithValue(titulo);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string?> Titulo(Guid id, string dona)
    {
        await using var cmd = Fonte.CreateCommand(
            "SELECT titulo FROM documentos WHERE id=$1 AND dona=$2");
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(dona);
        return await cmd.ExecuteScalarAsync() as string;
    }

    public async Task<(long, long)> Contar()
    {
        await using var cmd = Fonte.CreateCommand(
            "SELECT (SELECT count(*) FROM documentos), (SELECT count(*) FROM trilha)");
        await using var r = await cmd.ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetInt64(0), r.GetInt64(1));
    }

    public async ValueTask DisposeAsync()
    {
        await using (var cmd = Fonte.CreateCommand($"DROP SCHEMA IF EXISTS {esquema} CASCADE"))
            await cmd.ExecuteNonQueryAsync();
        await Fonte.DisposeAsync();
    }
}
```

### Arquivo `aulas/05/Program.cs`

```csharp
using static Checar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;

using var lab = new Laboratorio();
var builder = lab.Config;
var identidade = new Identidade();
identidade.Configurar(builder);
var senhaAna = identidade.Cadastrar("ana");
var senhaBia = identidade.Cadastrar("bia");
builder.Services.AddCors(o => o.AddPolicy("painel", p => p
    .WithOrigins("https://painel.exemplo.test").WithMethods("GET").AllowCredentials()));
await using var banco = new Banco();
await banco.Abrir();
await using var app = builder.Build();
app.UseCors("painel");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/pronto", () => Results.NoContent());
app.MapGet("/ficha", (HttpContext c, IAntiforgery a) => Results.Text(a.GetAndStoreTokens(c).RequestToken!));
var entrar = app.MapPost("/entrar", identidade.Entrar).AddEndpointFilter(Identidade.Origem);
app.MapGet("/quem", (HttpContext c) => Results.Text(c.User.Identity!.Name!)).RequireAuthorization();
app.MapPost("/confirmar", () => Results.NoContent())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
app.MapPost("/validar", (Recibo r) => r.Aceitavel() ? Results.NoContent() : Results.UnprocessableEntity())
    .RequireAuthorization().AddEndpointFilter(Identidade.Origem);
await app.StartAsync();
try
{
    using var ana = lab.Cliente();
    using var bia = lab.Cliente();
    await Http(ana, "GET", "/pronto", 204, "pulso");
    await Http(bia, "GET", "/quem", 401, "anonima");
    var inicial = await Http(bia, "GET", "/ficha", 200, "antes");
    await Http(bia, "POST", "/entrar", 401, "credencial", """{"nome":"bia","senha":"outra"}""", inicial);
    var ta = await Identidade.Login(ana, "ana", senhaAna);
    var tb = await Identidade.Login(bia, "bia", senhaBia);
    Exigir(await Http(ana, "GET", "/quem", 200, "ana") == "ana", "sessao");
    Exigir(await Http(bia, "GET", "/quem", 200, "bia") == "bia", "sessao bia");
    await Http(ana, "POST", "/confirmar", 400, "sem ficha");
    await Http(ana, "POST", "/confirmar", 400, "ficha trocada", token: tb);
    await Http(ana, "POST", "/confirmar", 204, "confirmacao", token: ta);
    foreach (var origem in new[] { "https://painel.exemplo.test", "https://outro.exemplo.test" })
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/quem");
        req.Headers.Add("Origin", origem);
        using var r = await ana.SendAsync(req);
        Exigir(r.IsSuccessStatusCode, "cliente direto");
        var permitido = origem == "https://painel.exemplo.test";
        var presente = r.Headers.TryGetValues("Access-Control-Allow-Origin", out var lista);
        Exigir(permitido ? presente && lista!.Single() == origem : !presente, "origem");
    }
    var bom = """{"titulo":"D'Ávila","texto":"lote 31 recebido"}""";
    var extra = """{"titulo":"via","texto":"copia","dona":"bia"}""";
    var remoto = """{"titulo":"via","texto":"copia","url":"https://exemplo.test"}""";
    string Corpo(int n) => System.Text.Json.JsonSerializer.Serialize(new Recibo("via", new string('á', n)));
    await Http(ana, "POST", "/validar", 204, "exato", Corpo(512), ta);
    await Http(ana, "POST", "/validar", 422, "bytes", Corpo(513), ta);
    var umAMais = System.Text.Json.JsonSerializer.Serialize(new Recibo("via", new string('á', 512) + "a"));
    await Http(ana, "POST", "/validar", 422, "byte excedente", umAMais, ta);
    await Http(ana, "POST", "/validar", 400, "campo", extra, ta);
    var duplo = """{"titulo":"via","texto":"lote 31","texto":"lote 32"}""";
    await Http(ana, "POST", "/validar", 400, "texto duplo", duplo, ta);
    await Http(ana, "POST", "/validar", 400, "url", remoto, ta);
    await Http(ana, "POST", "/validar", 413, "transporte", Corpo(17000), ta);
    await Http(ana, "POST", "/validar", 204, "titulo literal", bom, ta);
    var id = Guid.NewGuid();
    await using (var conexao = await banco.Fonte.OpenConnectionAsync())
    await using (var tx = await conexao.BeginTransactionAsync())
    {
        await Banco.Registrar(conexao, id, "ana", "D'Ávila");
        Exigir(await banco.Titulo(id, "ana") == null, "ainda privado");
        await tx.CommitAsync();
    }
    Exigir(await banco.Titulo(id, "ana") == "D'Ávila", "titulo");
    Exigir(await banco.Titulo(id, "bia") == null, "escopo SQL");
    Exigir(await banco.Contar() == (1L, 0L), "uma linha");
    Console.WriteLine("OK 05 · transação, título literal e escopo SQL");
}
catch (InvalidOperationException e) when (e.Message.StartsWith("regra "))
{
    Console.Error.WriteLine(e.Message);
    return 42;
}
finally { await app.StopAsync(); }
return 0;
```

### Arquivo `aulas/05/defeito`

```bash
sed -i 's/banco.Titulo(id, "bia")/banco.Titulo(id, "ana")/' "$1/Program.cs"
```

---

[Um recibo de mil e vinte e quatro bytes](04%20-%20Um%20recibo%20de%20mil%20e%20vinte%20e%20quatro%20bytes.md) · [Sumário](Sum%C3%A1rio.md) · [A caixa longe do banco](06%20-%20A%20caixa%20longe%20do%20banco.md)
